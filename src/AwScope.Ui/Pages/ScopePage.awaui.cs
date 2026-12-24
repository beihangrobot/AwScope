using AwAUI.Controls;
using AwScope.Desktop.Components;

namespace AwScope.Desktop.Pages;

public partial class ScopePage
{
    readonly ScopeModel _m = AppServices.Scope;
    readonly AcquisitionEngine _eng = AppServices.Engine;
    readonly string[] _triggerLabels = ["CH1", "CH2"];

    IReadOnlyList<TabItem> ChannelTabs =>
    [
        new TabItem("CH1", new ChannelEditor { Channel = 0 }),
        new TabItem("CH2", new ChannelEditor { Channel = 1 }),
    ];

    string SingleButtonText => _eng.Phase switch
    {
        EnginePhase.Armed => "取消等待",
        EnginePhase.Collecting => "采集中…",
        _ => "单次触发",
    };

    void OnRunToggled(bool running)
    {
        if (running) _eng.Resume();
        else _eng.Pause();
    }

    void OnSingleClick() => _eng.ArmOrCancel();
    void OnAutoSetup() => _eng.AutoSetup();
    void OnClear() => _eng.Clear();
    void OnSaveFrame() => _eng.SaveCurrentFrame();

    void OnPresetChanged(int index) => _m.PresetIndex = index;

    void OnApplyPreset()
    {
        int index = _m.PresetIndex;
        _m.ApplyPreset(index);
        _eng.AnnouncePreset(PresetCatalog.All[index].Name);
    }

    void OnChannelTabChanged(int index) => _m.SelectedChannelTab = index;

    void OnTriggerSourceChanged(int index) => _m.TriggerSource = index;
    void OnRisingEdge(bool value) { if (value) _m.TriggerEdge = 0; }
    void OnFallingEdge(bool value) { if (value) _m.TriggerEdge = 1; }
    void OnTriggerLevelChanged(double? value) => _m.TriggerLevel = value ?? 0;
    void OnVoltsPerDivChanged(int index) => _m.VoltsPerDivIndex = index;
    void OnSampleRateChanged(int index) => _m.SampleRateIndex = index;
    void OnGridChanged(bool value) => _m.ShowGrid = value;
    void OnCrosshairChanged(bool value) => _m.ShowCrosshair = value;

    void OnWindowSamplesChanged(double? value)
    {
        if (value is { } v) SetWindowSamples((int)Math.Round(v));
    }

    void SetWindowSamples(int samples)
    {
        _m.WindowSamples = samples;
        _eng.RefreshLiveWindow();
    }

    void SetLiveView(int mode)
    {
        _m.LiveViewMode = mode;
        _eng.RefreshLiveWindow();
    }

    string WindowBadgeText => $"{_m.WindowSamples} 点窗口 · {_m.WindowSpanMs:0.##} ms";

    string TimeBaseText => $"{_m.TimePerDivMs:0.###} ms/div · {_m.WindowSpanMs:0.##} ms 窗口";

    string LiveViewTitle => _m.LiveViewMode switch
    {
        1 => "FFT 频谱",
        2 => "眼图分析",
        _ => "实时波形",
    };

    string LiveViewBadge => _m.LiveViewMode switch
    {
        1 => "FFT",
        2 => "EYE",
        _ => "STREAMING",
    };

    string LiveViewDescription => _m.LiveViewMode switch
    {
        1 => $"FFT · Hann 窗 · X = 频率 (kHz) · Y = 幅值 (Vp) · 最近 {Math.Min(_m.WindowSamples, ScopeOptions.MaxFftSamples)} 点",
        2 => $"眼图 · 跟随测量通道 {(_m.MeasurementChannel == 0 ? "CH1" : "CH2")} · X = 时间 (UI) · Y = 电压 (V) · 2 UI 重叠轨迹",
        _ => "StreamingLineChart · 环形缓冲 · X = 时间 (ms) · Y = 电压 (V)",
    };

    string WaveViewClass => _m.LiveViewMode == 0 ? "view-tab is-active" : "view-tab";
    string FftViewClass => _m.LiveViewMode == 1 ? "view-tab is-active" : "view-tab";
    string EyeViewClass => _m.LiveViewMode == 2 ? "view-tab is-active" : "view-tab";

    string WaveHostClass => _m.LiveViewMode == 0 ? "live-chart-wrap" : "live-chart-wrap live-hidden";
    string AnalysisHostClass => _m.LiveViewMode != 0 ? "live-chart-wrap" : "live-chart-wrap live-hidden";
    string WaveReadoutClass => _m.LiveViewMode == 0 ? "live-readout" : "live-readout live-hidden";
    string AnalysisReadoutClass => _m.LiveViewMode != 0 ? "live-readout" : "live-readout live-hidden";

    string AnalysisReadoutText
    {
        get
        {
            if (_m.LiveViewMode == 1)
            {
                double nyquistKhz = _m.SampleRateHz / 2000.0;
                int fftPoints = Math.Min(_m.WindowSamples, ScopeOptions.MaxFftSamples);
                return $"FFT：Hann 窗幅度谱（已启用通道）· 0–{nyquistKhz:0.###} kHz · 取窗口最近 {fftPoints} 点";
            }

            int ch = _m.MeasurementChannel;
            var cfg = ch == 0 ? _m.Ch1 : _m.Ch2;
            string name = ch == 0 ? "CH1" : "CH2";
            if (!cfg.Enabled || !cfg.UsesFrequency)
                return "眼图：请选择已启用的周期信号通道（白噪声没有稳定符号率）";
            return $"眼图：跟随测量通道 {name} · 符号率 {cfg.Frequency / 1000:0.###} kHz · 2 UI = {2000.0 / cfg.Frequency:0.###} ms";
        }
    }
}
