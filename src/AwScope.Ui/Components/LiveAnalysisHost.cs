using AwAUI;
using AwAUI.Charts;
using AwAUI.UI;
using AwScope.Core;

namespace AwScope.Desktop;

/// <summary>
/// Persistent host for the live FFT and eye-diagram views. The host reads the analysis
/// revision state, so the engine's ~4 Hz snapshot pulse rebuilds only this chart — the rest of
/// the scope page (hold-down inputs, sliders, focus) is untouched.
/// </summary>
public sealed class LiveAnalysisHost : Component
{
    int _generation;

    protected override Node Build()
    {
        var m = AppServices.Scope;
        return m.LiveViewMode switch
        {
            1 => BuildFft(m),
            2 => BuildEye(m),
            _ => Message("选择 FFT 或 眼图 查看实时分析。"),
        };
    }

    Node BuildFft(ScopeModel m)
    {
        var eng = AppServices.Engine;
        _ = eng.LiveViewRevision; // subscribe: one rebuild per live analysis pulse

        int requested = Math.Min(m.WindowSamples, ScopeOptions.MaxFftSamples);
        double fs = m.SampleRateHz;
        var series = new List<ChartSeries>(2);
        for (int ch = 0; ch < 2; ch++)
        {
            var channel = m.Channels[ch];
            if (!channel.Enabled) continue;
            double[] samples = eng.CopyLiveSamples(ch, requested);
            SpectrumSnapshot? spectrum = LiveViewMath.BuildSpectrum(samples, fs, displayBins: 256);
            if (spectrum is null || spectrum.FrequenciesHz.Length == 0) continue;

            var points = new ChartPoint[spectrum.FrequenciesHz.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = new ChartPoint(spectrum.FrequenciesHz[i] / 1000.0, spectrum.MagnitudesV[i]);

            series.Add(new ChartSeries(ch == 0 ? "CH1" : "CH2", points, channel.Color)
            {
                ShowMarkers = false,
                StrokeWidth = 1.8f,
                ShowArea = false,
                IsVisible = true,
            });
        }

        if (series.Count == 0)
            return Message("还没有足够的实时数据做 FFT。请启用一个通道并等待采集几个周期。");

        return new LineChart
        {
            Key = ++_generation,
            Series = series,
            Smooth = false,
            ShowLegend = true,
            ShowGridLines = m.ShowGrid,
            ShowAxes = true,
            ShowCrosshair = true,
            ShowTooltip = true,
            YTickCount = 5,
            Width = 4000f,
            Height = 330f,
            Padding = new ChartPadding(54f, 14f, 18f, 34f),
            BackgroundColor = Color.Transparent,
        };
    }

    Node BuildEye(ScopeModel m)
    {
        var eng = AppServices.Engine;
        _ = eng.LiveViewRevision; // subscribe

        int ch = m.MeasurementChannel;
        var channel = m.Channels[ch];
        string channelName = ch == 0 ? "CH1" : "CH2";
        if (!channel.Enabled)
            return Message($"{channelName} 未启用，无法生成眼图。请启用该通道或切换测量通道。");
        if (!channel.UsesFrequency)
            return Message($"{channelName} 是白噪声，没有稳定符号率，无法折叠眼图。请选择周期信号通道。");

        double fs = m.SampleRateHz;
        double symbolRate = channel.Frequency;
        double[] samples = eng.CopyLiveSamples(ch, m.WindowSamples);
        EyeDiagramSnapshot? eye = LiveViewMath.BuildEyeDiagram(samples, fs, symbolRate, maxTraces: 24, pointsPerUi: 40);
        if (eye is null)
            return Message(
                $"窗口内不足 2 个符号周期（{channelName} · {symbolRate / 1000:0.###} kHz）。请增大窗口点数，或选择更高的信号频率。");

        var series = new List<ChartSeries>(eye.Traces.Length);
        for (int t = 0; t < eye.Traces.Length; t++)
        {
            var points = new ChartPoint[eye.X.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = new ChartPoint(eye.X[i], eye.Traces[t][i]);
            series.Add(new ChartSeries($"轨迹 {t + 1}", points, channel.Color)
            {
                ShowMarkers = false,
                StrokeWidth = 1.2f,
                ShowArea = false,
                IsVisible = true,
            });
        }

        return new LineChart
        {
            Key = ++_generation,
            Series = series,
            Smooth = false,
            ShowLegend = false,
            ShowGridLines = m.ShowGrid,
            ShowAxes = true,
            ShowCrosshair = false,
            ShowTooltip = false,
            YTickCount = 5,
            Width = 4000f,
            Height = 330f,
            Padding = new ChartPadding(54f, 14f, 18f, 34f),
            BackgroundColor = Color.Transparent,
        };
    }

    static Node Message(string text) => new Div
    {
        Class = "live-view-empty",
        Children = [new Text(text)],
    };
}
