using System.Globalization;
using AwAUI;
using AwAUI.Charts;
using AwAUI.Controls.DataGrid;
using AwAUI.UI;
using AwScope.Core;
using AwScope.Desktop;

namespace AwScope.Desktop.Pages;

public sealed class SampleRow
{
    public int Index { get; init; }
    public double TimeMs { get; init; }
    public double Ch1 { get; init; }
    public double Ch2 { get; init; }
    public string Marker { get; init; } = string.Empty;
}

public partial class AnalysisPage
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly string[] HarmonicsCategories = Enumerable.Range(1, 10).Select(i => $"{i}次").ToArray();
    static readonly string[] _channelLabels = ["CH1", "CH2"];

    readonly CaptureStore _store = AppServices.Store;
    readonly State<bool> _smooth = new(true);
    readonly State<bool> _area = new(false);
    readonly State<bool> _showCh1 = new(true);
    readonly State<bool> _showCh2 = new(true);
    readonly State<bool> _barStacked = new(false);
    readonly State<bool> _showBarLabels = new(true);
    readonly State<bool> _pieDonut = new(true);
    readonly State<int> _pieChannel = new(0);
    readonly State<int> _ohlcChannel = new(0);
    readonly State<string> _sampleSelection = new("点击一行采样点可查看该点的读数");

    readonly List<SampleRow> _sampleRows = new();
    CaptureRecord? _rowsFor;
    List<DataGridColumn>? _columns;

    static readonly ChartPadding LinePadding = new(58f, 16f, 20f, 36f);

    CaptureRecord? Active => _store.ActiveCapture;
    bool HasActive => _store.ActiveCapture is not null;
    bool Ch1On => Active?.Channel1.Enabled == true;
    bool Ch2On => Active?.Channel2.Enabled == true;
    int CaptureCount => _store.Captures.Count;

    string[] CaptureNames => _store.Captures
        .Select(r => $"{r.Name} · {r.CreatedAt.LocalDateTime:MM-dd HH:mm}")
        .ToArray();

    int ActiveIndex
    {
        get
        {
            var active = Active;
            if (active is null) return -1;
            var list = _store.Captures;
            for (int i = 0; i < list.Count; i++)
                if (ReferenceEquals(list[i], active)) return i;
            return -1;
        }
    }

    string ActiveMeta => Active is { } r
        ? $"采样率 {r.SampleRateHz / 1000:0} kSps · {r.SampleCount} 点 · 触发 {r.TriggerSummary} · {r.CreatedAt.LocalDateTime:MM-dd HH:mm:ss}"
        : "";

    void OnTargetChanged(int index)
    {
        var list = _store.Captures;
        if (index >= 0 && index < list.Count)
        {
            _store.SetActive(list[index]);
            _sampleSelection.Value = "点击一行采样点可查看该点的读数";
        }
    }

    void GoScope() => ShellState.Current.Page.Value = 0;

    int EffectiveChannel(int wanted)
    {
        var rec = Active;
        if (rec is null) return 0;
        bool wantedEnabled = wanted == 0 ? rec.Channel1.Enabled : rec.Channel2.Enabled;
        if (wantedEnabled) return wanted;
        if (rec.Channel1.Enabled) return 0;
        if (rec.Channel2.Enabled) return 1;
        return wanted;
    }

    int PieChannel => EffectiveChannel(_pieChannel.Value);
    int OhlcChannel => EffectiveChannel(_ohlcChannel.Value);

    void OnPieChannelChanged(int index)
    {
        if (Active is { } rec && (index == 0 ? rec.Channel1.Enabled : rec.Channel2.Enabled))
            _pieChannel.Value = index;
    }

    void OnOhlcChannelChanged(int index)
    {
        if (Active is { } rec && (index == 0 ? rec.Channel1.Enabled : rec.Channel2.Enabled))
            _ohlcChannel.Value = index;
    }

    // ---------------------------------------------------------------- LineChart

    IReadOnlyList<ChartSeries> LineSeries
    {
        get
        {
            var rec = Active;
            if (rec is null) return [];
            var list = new List<ChartSeries>(2);
            if (rec.Channel1.Enabled && _showCh1.Value)
                list.Add(BuildLine($"CH1 · {WaveformCatalog.ShortNameOf(rec.Channel1.Waveform)}", rec.Ch1, rec.SampleRateHz, Color.FromRgb(59, 130, 246)));
            if (rec.Channel2.Enabled && _showCh2.Value)
                list.Add(BuildLine($"CH2 · {WaveformCatalog.ShortNameOf(rec.Channel2.Waveform)}", rec.Ch2, rec.SampleRateHz, Color.FromRgb(245, 158, 11)));
            return list;
        }
    }

    ChartSeries BuildLine(string name, double[] data, double fs, Color color)
    {
        var points = new ChartPoint[data.Length];
        double scale = fs > 0 ? 1000.0 / fs : 0;
        for (int i = 0; i < data.Length; i++)
            points[i] = new ChartPoint(i * scale, data[i]);
        return new ChartSeries(name, points, color)
        {
            ShowMarkers = false,
            StrokeWidth = 2f,
            ShowArea = _area.Value,
            AreaOpacity = 0.15f,
            IsVisible = true,
        };
    }

    // ---------------------------------------------------------------- BarChart

    IReadOnlyList<ChartSeries> BarSeries
    {
        get
        {
            var rec = Active;
            if (rec is null) return [];
            var list = new List<ChartSeries>(2);
            if (rec.Channel1.Enabled)
                list.Add(new ChartSeries("CH1", CleanHarmonics(rec.Analysis.Ch1.Harmonics), Color.FromRgb(59, 130, 246)));
            if (rec.Channel2.Enabled)
                list.Add(new ChartSeries("CH2", CleanHarmonics(rec.Analysis.Ch2.Harmonics), Color.FromRgb(245, 158, 11)));
            return list;
        }
    }

    static double[] CleanHarmonics(double[] values)
    {
        var result = new double[ChannelAnalysis.HarmonicCount];
        for (int i = 0; i < result.Length; i++)
            result[i] = i < values.Length && double.IsFinite(values[i]) ? values[i] : 0;
        return result;
    }

    // ---------------------------------------------------------------- PieChart

    IReadOnlyList<PieSlice> PieSlices
    {
        get
        {
            var rec = Active;
            if (rec is null) return [];
            var e = rec.Analysis.Channel(PieChannel).Energy;
            if (!e.HasData) return [new PieSlice("无数据", 100, Color.FromRgb(148, 163, 184))];

            var list = new List<PieSlice>(4);
            AddSlice("基波", e.FundamentalPercent, Color.FromRgb(59, 130, 246), list);
            AddSlice("谐波", e.HarmonicPercent, Color.FromRgb(139, 92, 246), list);
            AddSlice("噪声", e.NoisePercent, Color.FromRgb(148, 163, 184), list);
            AddSlice("直流", e.DcPercent, Color.FromRgb(16, 185, 129), list);
            if (list.Count == 0) list.Add(new PieSlice("无数据", 100, Color.FromRgb(148, 163, 184)));
            return list;
        }
    }

    static void AddSlice(string name, double percent, Color color, List<PieSlice> list)
    {
        if (percent > 0.01)
            list.Add(new PieSlice(string.Create(Inv, $"{name} {percent:0.0}%"), percent, color));
    }

    // ---------------------------------------------------------------- ScatterChart

    string ScatterDescription => Active is { } rec
        ? rec.Channel1.Enabled && rec.Channel2.Enabled
            ? "XY 模式（李萨如）：每点取同一采样时刻的 (CH1, CH2) 电压，抽稀到 ≤ 600 点"
            : rec.Channel1.Enabled || rec.Channel2.Enabled
                ? "仅一个通道启用：退化为时间–电压散点 (X = ms，Y = V)"
                : "两个通道都未启用，无散点数据"
        : "";

    string ScatterPointCount => Active is { } rec
        ? (rec.Channel1.Enabled && rec.Channel2.Enabled
            ? WaveformFeatures.BuildXy(rec.Ch1, rec.Ch2).Count
            : rec.Channel1.Enabled ? WaveformFeatures.BuildTimeValue(rec.Ch1, rec.SampleRateHz).Count
            : rec.Channel2.Enabled ? WaveformFeatures.BuildTimeValue(rec.Ch2, rec.SampleRateHz).Count : 0).ToString(Inv)
        : "0";

    IReadOnlyList<ScatterSeries> ScatterSeriesList
    {
        get
        {
            var rec = Active;
            if (rec is null) return [];
            bool c1 = rec.Channel1.Enabled;
            bool c2 = rec.Channel2.Enabled;
            if (c1 && c2)
            {
                var xy = WaveformFeatures.BuildXy(rec.Ch1, rec.Ch2);
                var pts = new ScatterPoint[xy.Count];
                for (int i = 0; i < xy.Count; i++)
                    pts[i] = new ScatterPoint(xy[i].X, xy[i].Y, 3.0f);
                return
                [
                    new ScatterSeries
                    {
                        Name = "CH1 → X · CH2 → Y",
                        Color = Color.FromRgb(99, 102, 241),
                        Points = pts,
                        PointOpacity = 0.55f,
                    },
                ];
            }
            if (c1 || c2)
            {
                bool useCh1 = c1;
                var data = useCh1 ? rec.Ch1 : rec.Ch2;
                var tv = WaveformFeatures.BuildTimeValue(data, rec.SampleRateHz);
                var pts = new ScatterPoint[tv.Count];
                for (int i = 0; i < tv.Count; i++)
                    pts[i] = new ScatterPoint(tv[i].X, tv[i].Y, 3.0f);
                return
                [
                    new ScatterSeries
                    {
                        Name = useCh1 ? "CH1：时间 (ms) → 电压 (V)" : "CH2：时间 (ms) → 电压 (V)",
                        Color = useCh1 ? Color.FromRgb(59, 130, 246) : Color.FromRgb(245, 158, 11),
                        Points = pts,
                        PointOpacity = 0.6f,
                    },
                ];
            }
            return [];
        }
    }

    // ---------------------------------------------------------------- CandlestickChart

    string OhlcSeriesName => OhlcChannel == 0 ? "CH1" : "CH2";

    IReadOnlyList<OhlcCandle> Candles
    {
        get
        {
            var rec = Active;
            if (rec is null) return [];
            int channel = OhlcChannel;
            var data = channel == 0 ? rec.Ch1 : rec.Ch2;
            var segments = WaveformFeatures.BuildOhlc(data, rec.SampleRateHz, WaveformFeatures.DefaultOhlcSegments);
            var list = new List<OhlcCandle>(segments.Count);
            foreach (var s in segments)
                list.Add(new OhlcCandle(s.XMs, s.Open, s.High, s.Low, s.Close, s.Label));
            return list;
        }
    }

    // ---------------------------------------------------------------- Sample DataGrid

    IReadOnlyList<SampleRow> SampleRows
    {
        get
        {
            EnsureRows();
            return _sampleRows;
        }
    }

    void EnsureRows()
    {
        var rec = Active;
        if (ReferenceEquals(rec, _rowsFor)) return;
        _rowsFor = rec;
        _sampleRows.Clear();
        if (rec is null) return;
        int n = rec.SampleCount;
        double fs = rec.SampleRateHz > 0 ? rec.SampleRateHz : 1;
        bool ch2 = rec.Channel2.Enabled;
        for (int i = 0; i < n; i++)
        {
            _sampleRows.Add(new SampleRow
            {
                Index = i,
                TimeMs = i * 1000.0 / fs,
                Ch1 = rec.Ch1[i],
                Ch2 = ch2 ? rec.Ch2[i] : double.NaN,
                Marker = i == rec.TriggerIndex ? "触发" : "",
            });
        }
    }

    IList<DataGridColumn> Columns => _columns ??=
    [
        W(DataGridTextColumn.Create<SampleRow, int>("序号", r => r.Index, formatString: "0"), 70),
        W(DataGridTextColumn.Create<SampleRow, double>("时间 (ms)", r => r.TimeMs, formatString: "0.0000"), 120),
        W(DataGridTextColumn.Create<SampleRow, double>("CH1 (V)", r => r.Ch1, formatString: "0.0000"), 120),
        W(DataGridTextColumn.Create<SampleRow, double>("CH2 (V)", r => r.Ch2,
            formatter: v => double.IsNaN(v) ? "—" : v.ToString("0.0000", Inv)), 120),
        W(DataGridTextColumn.Create<SampleRow, string>("标记", r => r.Marker), 90),
    ];

    static DataGridTextColumn W(DataGridTextColumn column, double width)
    {
        column.Width = width;
        return column;
    }

    void OnSampleSelection(DataGridSelectionChangedEventArgs e)
    {
        var item = e.SelectedItems.Count > 0 ? e.SelectedItems[0] as SampleRow : null;
        if (item is null)
        {
            _sampleSelection.Value = "点击一行采样点可查看该点的读数";
            return;
        }
        string ch2 = double.IsNaN(item.Ch2) ? "CH2 = —" : $"CH2 = {item.Ch2.ToString("0.0000", Inv)} V";
        _sampleSelection.Value = $"已选采样点 #{item.Index} · t = {item.TimeMs.ToString("0.0000", Inv)} ms · CH1 = {item.Ch1.ToString("0.0000", Inv)} V · {ch2}"
            + (item.Marker.Length > 0 ? " · 触发点" : "");
    }
}
