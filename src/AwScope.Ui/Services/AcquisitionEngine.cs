using AwAUI;
using AwAUI.Charts;
using AwAUI.Controls;
using AwAUI.UI;
using AwScope.Core;

namespace AwScope.Desktop;

public enum EnginePhase
{
    Paused = 0,
    Running = 1,
    Armed = 2,
    Collecting = 3,
}

/// <summary>
/// Owns the live signal generation loop, the streaming ring buffers, the single-trigger
/// state machine and the live measurement state. Runs its ticks on the UIRoot clock
/// (UI thread). The chart is bound by <see cref="Components.LiveChartHost"/> and is
/// invalidated directly via InvalidateData() — no per-tick state rebuilds.
/// </summary>
public sealed class AcquisitionEngine
{
    readonly ScopeModel _m;
    readonly CaptureStore _store;
    readonly SignalGenerator _generator = new(0x5EED);
    readonly SampleHistory _h1 = new(ScopeOptions.HistoryCapacity);
    readonly SampleHistory _h2 = new(ScopeOptions.HistoryCapacity);
    readonly RingBufferSeries _ring1 = new("CH1", ScopeOptions.RingCapacity, Color.FromRgb(59, 130, 246));
    readonly RingBufferSeries _ring2 = new("CH2", ScopeOptions.RingCapacity, Color.FromRgb(245, 158, 11));
    readonly double[] _buf1 = new double[8192];
    readonly double[] _buf2 = new double[8192];
    readonly double[] _metricBuf = new double[ScopeOptions.CaptureLength];

    readonly State<bool> _isRunning = new(true);
    readonly State<EnginePhase> _phase = new(EnginePhase.Running);
    readonly State<double> _captureProgress = new(0);
    readonly State<int> _liveViewRevision = new(0);
    readonly State<ChannelAnalysis?> _liveAnalysis = new((ChannelAnalysis?)null);
    readonly State<InfoBarSeverity> _bannerSeverity = new(InfoBarSeverity.Informational);
    readonly State<string> _bannerTitle = new("正在运行");
    readonly State<string> _bannerMessage;
    readonly State<string> _cursorReadout = new("将鼠标悬停在波形上以读取数值");

    UIClock? _clock;
    IDisposable? _timer;
    StreamingLineChart? _chart;
    EdgeTriggerDetector? _detector;

    double _timeMs;
    int _lastFs;
    int _tickCount;
    int _seqTrigger;
    int _seqManual;
    long _triggerIndex = -1;
    int _trigSource;
    bool _trigRising;
    double _trigLevel;
    double _trigHyst;
    string? _lastAmbientWarning;
    bool _started;

    public AcquisitionEngine(ScopeModel model, CaptureStore store)
    {
        _m = model;
        _store = store;
        _bannerMessage = new(IdleDetail());
        _lastFs = (int)Math.Round(_m.SampleRateHz);
    }

    public bool IsRunning => _isRunning.Value;
    public EnginePhase Phase => _phase.Value;
    public double CaptureProgress => _captureProgress.Value;
    /// <summary>Incremented on the analysis cadence while FFT / eye views are visible.</summary>
    public int LiveViewRevision => _liveViewRevision.Value;
    public ChannelAnalysis? LiveAnalysis => _liveAnalysis.Value;
    public InfoBarSeverity BannerSeverity => _bannerSeverity.Value;
    public string BannerTitle => _bannerTitle.Value;
    public string BannerMessage => _bannerMessage.Value;
    public string CursorReadout => _cursorReadout.Value;

    /// <summary>Ring buffers for the enabled channels only; read reactively by LiveChartHost.</summary>
    public IReadOnlyList<RingBufferSeries> ActiveSeries
    {
        get
        {
            bool a = _m.Ch1.Enabled;
            bool b = _m.Ch2.Enabled;
            if (a && b) return [_ring1, _ring2];
            if (a) return [_ring1];
            if (b) return [_ring2];
            return [];
        }
    }

    public void BindChart(StreamingLineChart chart) => _chart = chart;

    public void SetHovered(ChartHitTestResult? hit)
    {
        if (hit is null)
        {
            _cursorReadout.Value = "将鼠标悬停在波形上以读取数值";
            return;
        }
        string x = hit.XValue.HasValue ? $"t = {hit.XValue.Value:0.000} ms · " : "";
        _cursorReadout.Value = $"{x}{hit.SeriesName} = {hit.Value:0.000} V";
    }

    /// <summary>Copies up to <paramref name="maxCount"/> newest samples of one channel (no lock needed: UI thread).</summary>
    public double[] CopyLiveSamples(int channel, int maxCount)
    {
        if (maxCount <= 0) return [];
        var hist = channel == 0 ? _h1 : _h2;
        int count = Math.Min(maxCount, hist.Count);
        if (count <= 0) return [];
        var result = new double[count];
        hist.CopyLastY(count, result);
        return result;
    }

    public void Attach(UIClock? clock)
    {
        _clock = clock;
        if (clock is null) return;
        _started = true;
        if (_isRunning.Value) ScheduleNext();
    }

    /// <summary>Re-sets the idle banner text (e.g. after the example captures were seeded).</summary>
    public void RefreshIdleBanner()
    {
        if (_phase.Value is EnginePhase.Armed or EnginePhase.Collecting) return;
        SetBanner(InfoBarSeverity.Informational,
            _isRunning.Value ? "正在运行" : "已暂停",
            _isRunning.Value ? IdleDetail() : "按「运行」继续实时采集");
    }

    void ScheduleNext()
    {
        _timer?.Dispose();
        if (_clock is null) return;
        int hz = Math.Max(1, _m.RefreshHz);
        _timer = _clock.Schedule(TimeSpan.FromSeconds(1.0 / hz), OnTick);
    }

    void OnTick()
    {
        if (!_isRunning.Value) return;
        try
        {
            Tick();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[AwScope] acquisition tick failed: " + ex);
            _isRunning.Value = false;
            _phase.Value = EnginePhase.Paused;
            _timer?.Dispose();
            _timer = null;
            SetBanner(InfoBarSeverity.Error, "采集出错", ex.Message);
            return;
        }
        if (_isRunning.Value) ScheduleNext();
    }

    void Tick()
    {
        double fs = _m.SampleRateHz;
        int fsInt = (int)Math.Round(fs);
        if (fsInt != _lastFs)
        {
            _lastFs = fsInt;
            ResetHistory();
            if (_phase.Value is EnginePhase.Armed or EnginePhase.Collecting)
            {
                _detector = null;
                _triggerIndex = -1;
                _phase.Value = EnginePhase.Running;
                SetBanner(InfoBarSeverity.Informational, "采样率已更改", "已重新开始采集；单次触发等待已取消");
            }
        }

        int refresh = Math.Max(1, _m.RefreshHz);
        int n = Math.Max(1, Math.Min((int)Math.Round(fs / refresh), _buf1.Length));
        _generator.Fill(0, _m.Ch1.Config, fs, _buf1.AsSpan(0, n));
        _generator.Fill(1, _m.Ch2.Config, fs, _buf2.AsSpan(0, n));

        long start = _h1.Total;
        double stepMs = 1000.0 / fs;
        double x = _timeMs;
        for (int i = 0; i < n; i++)
        {
            _h1.Add(x, _buf1[i]);
            _h2.Add(x, _buf2[i]);
            x += stepMs;
        }
        _timeMs = x;

        if (_phase.Value == EnginePhase.Armed && _detector is not null)
        {
            var source = _trigSource == 0 ? _buf1 : _buf2;
            for (int i = 0; i < n; i++)
            {
                bool crossed = _detector.Feed(source[i]);
                if (crossed && start + i >= ScopeOptions.PreTriggerSamples)
                {
                    _triggerIndex = start + i;
                    _phase.Value = EnginePhase.Collecting;
                    break;
                }
            }
        }

        if (_phase.Value == EnginePhase.Collecting)
        {
            long firstNeeded = _triggerIndex - ScopeOptions.PreTriggerSamples;
            long lastNeeded = firstNeeded + ScopeOptions.CaptureLength - 1;
            long available = _h1.Total - 1;
            if (available >= lastNeeded)
            {
                CompleteTriggeredCapture();
            }
            else
            {
                _captureProgress.Value = Math.Max(0,
                    Math.Min(ScopeOptions.CaptureLength, available - firstNeeded + 1));
            }
        }

        CopyWindowToRings();
        _chart?.InvalidateData();

        _tickCount++;
        int every = Math.Max(1, refresh / 8);
        if (_tickCount % every == 0) UpdateLiveMetrics();
        int viewEvery = Math.Max(1, refresh / 4);
        if (_m.LiveViewMode != 0 && _tickCount % viewEvery == 0)
            _liveViewRevision.Value = _liveViewRevision.Value + 1;
        UpdateAmbientBanner();
    }

    void CopyWindowToRings()
    {
        int window = Math.Clamp(_m.WindowSamples, ScopeOptions.WindowPointsMin, ScopeOptions.RingCapacity);
        _ring1.Color = _m.Ch1.Color;
        _ring2.Color = _m.Ch2.Color;
        if (_m.Ch1.Enabled) _h1.CopyLastTo(_ring1, window); else _ring1.Clear();
        if (_m.Ch2.Enabled) _h2.CopyLastTo(_ring2, window); else _ring2.Clear();
    }

    /// <summary>Re-slices the current window immediately (e.g. after a point-count change while paused).</summary>
    public void RefreshLiveWindow()
    {
        CopyWindowToRings();
        _chart?.InvalidateData();
        if (_m.LiveViewMode != 0) _liveViewRevision.Value = _liveViewRevision.Value + 1;
        UpdateAmbientBanner(force: true);
    }

    void UpdateLiveMetrics()
    {
        var hist = _m.MeasurementChannel == 0 ? _h1 : _h2;
        int count = Math.Min(ScopeOptions.CaptureLength, hist.Count);
        if (count < 32) return;
        hist.CopyLastY(count, _metricBuf);
        _liveAnalysis.Value = SignalAnalyzer.AnalyzeChannel(_metricBuf.AsSpan(0, count), _m.SampleRateHz);
    }

    void UpdateAmbientBanner(bool force = false)
    {
        if (_phase.Value is EnginePhase.Armed or EnginePhase.Collecting) return;
        bool any = _m.AnyChannelEnabled;
        double fmax = 0;
        if (_m.Ch1.Enabled && _m.Ch1.UsesFrequency) fmax = Math.Max(fmax, _m.Ch1.Frequency);
        if (_m.Ch2.Enabled && _m.Ch2.UsesFrequency) fmax = Math.Max(fmax, _m.Ch2.Frequency);
        double fs = _m.SampleRateHz;
        bool lowFs = any && fmax > 0 && fs < 8.0 * fmax;

        string? warning = !any
            ? "请至少启用一个通道"
            : lowFs
                ? $"当前采样率 {fs / 1000:0} kSps 低于建议值 {Math.Ceiling(fmax * 8 / 1000):0} kSps，波形与测量精度可能下降"
                : null;
        if (warning == _lastAmbientWarning && !force) return;
        _lastAmbientWarning = warning;
        if (warning is not null)
        {
            SetBanner(InfoBarSeverity.Warning, !any ? "没有启用通道" : "采样率偏低", warning);
        }
        else if (_phase.Value is EnginePhase.Running or EnginePhase.Paused)
        {
            SetBanner(InfoBarSeverity.Informational,
                _phase.Value == EnginePhase.Running ? "正在运行" : "已暂停",
                _phase.Value == EnginePhase.Running ? IdleDetail() : "按「运行」继续实时采集");
        }
    }

    void ResetHistory()
    {
        _h1.Clear();
        _h2.Clear();
        _ring1.Clear();
        _ring2.Clear();
        _timeMs = 0;
        _tickCount = 0;
        _liveAnalysis.Value = null;
        _liveViewRevision.Value = _liveViewRevision.Value + 1;
        _chart?.InvalidateData();
    }

    void SetBanner(InfoBarSeverity severity, string title, string message)
    {
        _bannerSeverity.Value = severity;
        _bannerTitle.Value = title;
        _bannerMessage.Value = message;
    }

    string IdleDetail() =>
        $"{_m.SampleRateHz / 1000:0} kSps · 实时窗口 {_m.WindowSamples} 点（{_m.WindowSpanMs:0.##} ms，时基 {_m.TimePerDivMs:0.###} ms/div）· 垂直 {_m.VoltsPerDiv:0.##} V/div · 历史 {_store.Captures.Count}/{ScopeOptions.HistoryLimit}";

    // ------------------------------------------------------------------ actions

    public void Pause()
    {
        if (!_isRunning.Value && _phase.Value == EnginePhase.Paused) return;
        bool wasArmed = _phase.Value is EnginePhase.Armed or EnginePhase.Collecting;
        _detector = null;
        _triggerIndex = -1;
        _captureProgress.Value = 0;
        _timer?.Dispose();
        _timer = null;
        _isRunning.Value = false;
        _phase.Value = EnginePhase.Paused;
        SetBanner(InfoBarSeverity.Informational, "已暂停",
            wasArmed ? "单次触发等待已取消；按「运行」继续实时采集" : "按「运行」继续实时采集");
    }

    public void Resume()
    {
        if (_isRunning.Value) return;
        _isRunning.Value = true;
        _phase.Value = EnginePhase.Running;
        _captureProgress.Value = 0;
        SetBanner(InfoBarSeverity.Informational, "正在运行", IdleDetail());
        if (_clock is not null && _started) ScheduleNext();
    }

    public void ArmOrCancel()
    {
        if (_phase.Value == EnginePhase.Collecting) return;
        if (_phase.Value == EnginePhase.Armed)
        {
            CancelArm();
            return;
        }
        if (!_m.AnyChannelEnabled)
        {
            SetBanner(InfoBarSeverity.Warning, "无法触发", "请至少启用一个通道");
            return;
        }

        int source = _m.TriggerSource;
        if (source == 0 && !_m.Ch1.Enabled) { source = 1; _m.TriggerSource = 1; }
        else if (source == 1 && !_m.Ch2.Enabled) { source = 0; _m.TriggerSource = 0; }

        if (!_isRunning.Value) Resume();

        _trigSource = source;
        _trigRising = _m.TriggerEdge == 0;
        _trigLevel = _m.TriggerLevel;
        _trigHyst = Math.Max(0.02, 0.2 * _m.VoltsPerDiv);
        var hist = source == 0 ? _h1 : _h2;
        _detector = new EdgeTriggerDetector(_trigRising, _trigLevel, _trigHyst);
        _detector.ResetWith(hist.Count > 0 ? hist.LastY : 0.0);
        _triggerIndex = -1;
        _captureProgress.Value = 0;
        _phase.Value = EnginePhase.Armed;
        SetBanner(InfoBarSeverity.Warning, "等待触发",
            $"等待 {(source == 0 ? "CH1" : "CH2")} {(_trigRising ? "↑" : "↓")} {_trigLevel:0.00} V 穿越 · 点「取消等待」可取消");
    }

    void CancelArm()
    {
        _detector = null;
        _triggerIndex = -1;
        _captureProgress.Value = 0;
        _phase.Value = EnginePhase.Running;
        SetBanner(InfoBarSeverity.Informational, "已取消等待", "继续实时采集");
    }

    /// <summary>Called by the UI after applying a preset to the reactive model.</summary>
    public void AnnouncePreset(string presetName)
    {
        _detector = null;
        _triggerIndex = -1;
        _captureProgress.Value = 0;
        if (_phase.Value is EnginePhase.Armed or EnginePhase.Collecting)
            _phase.Value = _isRunning.Value ? EnginePhase.Running : EnginePhase.Paused;
        SetBanner(InfoBarSeverity.Success, "已应用预设", $"已应用「{presetName}」 · 信号参数 / 时基 / 垂直刻度已更新");
    }

    public void Clear()
    {
        _h1.Clear();
        _h2.Clear();
        _ring1.Clear();
        _ring2.Clear();
        _timeMs = 0;
        _liveAnalysis.Value = null;
        _liveViewRevision.Value = _liveViewRevision.Value + 1;
        _detector = null;
        _triggerIndex = -1;
        _captureProgress.Value = 0;
        _generator.Reset();
        if (_phase.Value is EnginePhase.Armed or EnginePhase.Collecting)
            _phase.Value = _isRunning.Value ? EnginePhase.Running : EnginePhase.Paused;
        _chart?.InvalidateData();
        SetBanner(InfoBarSeverity.Informational, "已清除屏幕", _isRunning.Value ? "采集仍在继续" : "已暂停");
    }

    public void SaveCurrentFrame()
    {
        if (_h1.Total < ScopeOptions.CaptureLength || _h2.Total < ScopeOptions.CaptureLength)
        {
            SetBanner(InfoBarSeverity.Warning, "缓冲数据不足", "再等一小会（需要 2048 个采样点）");
            return;
        }
        long first = _h1.Total - ScopeOptions.CaptureLength;
        var record = BuildRecord(first, $"手动保存 #{++_seqManual}", CaptureSource.Manual, TriggerIndex: -1);
        _store.Add(record);
        SetBanner(InfoBarSeverity.Success, "已保存当前帧", $"{record.Name} 已加入历史并设为分析对象");
    }

    void CompleteTriggeredCapture()
    {
        long first = _triggerIndex - ScopeOptions.PreTriggerSamples;
        var record = BuildRecord(first, $"单次触发 #{++_seqTrigger}", CaptureSource.Trigger,
            TriggerIndex: ScopeOptions.PreTriggerSamples);
        _timer?.Dispose();
        _timer = null;
        _detector = null;
        _isRunning.Value = false;
        _phase.Value = EnginePhase.Paused;
        _captureProgress.Value = ScopeOptions.CaptureLength;
        _store.Add(record);
        SetBanner(InfoBarSeverity.Success, "捕获完成",
            $"{record.Name} 已加入历史并设为分析对象（2048 点 · {record.SampleRateHz / 1000:0} kSps）");
    }

    CaptureRecord BuildRecord(long firstSampleIndex, string name, CaptureSource source, int TriggerIndex)
    {
        int n = ScopeOptions.CaptureLength;
        var a1 = new double[n];
        var a2 = new double[n];
        for (int i = 0; i < n; i++)
        {
            _h1.TryGet(firstSampleIndex + i, out _, out a1[i]);
            _h2.TryGet(firstSampleIndex + i, out _, out a2[i]);
        }
        double fs = _m.SampleRateHz;
        var ch1 = _m.Ch1.Config.Clone();
        var ch2 = _m.Ch2.Config.Clone();
        var trigger = new TriggerSettings
        {
            SourceChannel = _trigSource,
            Edge = _trigRising ? TriggerEdge.Rising : TriggerEdge.Falling,
            LevelV = _trigLevel,
        };
        return new CaptureRecord
        {
            Name = name,
            CreatedAt = DateTimeOffset.Now,
            Source = source,
            SampleRateHz = fs,
            Channel1 = ch1,
            Channel2 = ch2,
            Trigger = trigger,
            Ch1 = a1,
            Ch2 = a2,
            TriggerIndex = TriggerIndex,
            TimePerDivMs = _m.TimePerDivMs,
            VoltsPerDiv = _m.VoltsPerDiv,
            Note = "",
            Analysis = SignalAnalyzer.Analyze(a1, a2, fs),
        };
    }

    public void AutoSetup()
    {
        if (_h1.Count < 32)
        {
            SetBanner(InfoBarSeverity.Warning, "自动设置", "缓冲数据不足，请稍候再试");
            return;
        }
        if (!_m.AnyChannelEnabled)
        {
            SetBanner(InfoBarSeverity.Warning, "自动设置", "请至少启用一个通道");
            return;
        }
        if (_phase.Value is EnginePhase.Armed or EnginePhase.Collecting)
        {
            _detector = null;
            _triggerIndex = -1;
            _phase.Value = EnginePhase.Running;
        }

        int sampleCount = Math.Min(2048, _h1.Count);
        double peak = 0;
        if (_m.Ch1.Enabled) peak = Math.Max(peak, MaxAbsLast(_h1, sampleCount));
        if (_m.Ch2.Enabled) peak = Math.Max(peak, MaxAbsLast(_h2, sampleCount));

        if (peak < 1e-6)
        {
            SetBanner(InfoBarSeverity.Warning, "自动设置", "未检测到明显信号");
            return;
        }

        int vIndex = ScopeOptions.VoltsPerDiv.Length - 1;
        for (int i = 0; i < ScopeOptions.VoltsPerDiv.Length; i++)
        {
            if (peak <= 4.5 * ScopeOptions.VoltsPerDiv[i]) { vIndex = i; break; }
        }

        double? fmin = null;
        if (_m.Ch1.Enabled && _m.Ch1.UsesFrequency && _m.Ch1.Frequency > 0) fmin = _m.Ch1.Frequency;
        if (_m.Ch2.Enabled && _m.Ch2.UsesFrequency && _m.Ch2.Frequency > 0)
            fmin = fmin.HasValue ? Math.Min(fmin.Value, _m.Ch2.Frequency) : _m.Ch2.Frequency;

        _m.VoltsPerDivIndex = vIndex;
        if (fmin.HasValue)
        {
            double desiredWindowMs = 1000.0 / fmin.Value * 4.0;
            _m.WindowSamples = (int)Math.Round(desiredWindowMs * _m.SampleRateHz / 1000.0);
        }

        int source = _m.Ch1.Enabled ? 0 : 1;
        _m.TriggerSource = source;
        _m.TriggerEdge = 0;
        var srcHist = source == 0 ? _h1 : _h2;
        double mean = MeanLast(srcHist, sampleCount);
        _m.TriggerLevel = Math.Round(mean, 2);

        SetBanner(InfoBarSeverity.Success, "自动设置完成",
            $"{ScopeOptions.VoltsPerDiv[vIndex]:0.##} V/div · 窗口 {_m.WindowSamples} 点（{_m.WindowSpanMs:0.##} ms，{_m.TimePerDivMs:0.###} ms/div）· 触发电平 {mean:0.00} V · 触发源 {(source == 0 ? "CH1" : "CH2")}");
    }

    double MaxAbsLast(SampleHistory hist, int count)
    {
        double peak = 0;
        long first = hist.Total - count;
        for (int i = 0; i < count; i++)
        {
            if (hist.TryGet(first + i, out _, out double y)) peak = Math.Max(peak, Math.Abs(y));
        }
        return peak;
    }

    double MeanLast(SampleHistory hist, int count)
    {
        double sum = 0;
        long first = hist.Total - count;
        for (int i = 0; i < count; i++)
        {
            if (hist.TryGet(first + i, out _, out double y)) sum += y;
        }
        return sum / Math.Max(1, count);
    }
}
