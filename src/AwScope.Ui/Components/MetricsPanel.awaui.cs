using System.Globalization;
using AwAUI.UI;
using AwScope.Core;
using AwScope.Desktop;
using UIText = AwAUI.UI.Text;

namespace AwScope.Desktop.Components;

public sealed class MetricCardModel
{
    public string Label { get; init; } = string.Empty;
    public string Value { get; init; } = "—";
}

public partial class MetricsPanel
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    readonly ScopeModel _m = AppServices.Scope;
    readonly AcquisitionEngine _eng = AppServices.Engine;
    readonly string[] _channelLabels = ["CH1", "CH2"];
    string[] ChannelLabels => _channelLabels;

    string MetricsHelp =>
        "Vpp / Vmax / Vmin / Vrms / Vavg 由时域样本直接计算；频率用施密特迟滞上升过零检测并线性插值；" +
        "占空比 = 一个周期内高于均值的样本占比；THD = √(Σ第2~10次谐波²) ÷ 基波 × 100%；" +
        "SNR(估) = 10·log10(基波+谐波功率 ÷ 其余交流功率)，上限 60 dB。基于最新 2048 点，仅供参考。";

    void OnChannelChanged(int index) => _m.MeasurementChannel = index;

    List<MetricCardModel> Cards
    {
        get
        {
            var analysis = _eng.LiveAnalysis;
            bool usable = analysis is not null && (_m.MeasurementChannel == 0 ? _m.Ch1.Enabled : _m.Ch2.Enabled);
            if (!usable || analysis is null)
            {
                return
                [
                    Card("峰峰值 Vpp"), Card("最大值 Vmax"), Card("最小值 Vmin"), Card("有效值 Vrms"), Card("平均值 Vavg"),
                    Card("频率"), Card("周期"), Card("占空比"), Card("谐波失真 THD"), Card("信噪比 SNR"),
                ];
            }
            var m = analysis.Metrics;
            return
            [
                Card("峰峰值 Vpp", Volts(m.Vpp, "0.000")),
                Card("最大值 Vmax", Volts(m.Vmax, "0.000")),
                Card("最小值 Vmin", Volts(m.Vmin, "0.000")),
                Card("有效值 Vrms", Volts(m.Vrms, "0.000")),
                Card("平均值 Vavg", Volts(m.Vavg, "0.000")),
                Card("频率", Frequency(m.FrequencyHz)),
                Card("周期", Finite(m.PeriodMs) ? m.PeriodMs.ToString("0.000", Inv) + " ms" : "—"),
                Card("占空比", Finite(m.DutyPercent) ? m.DutyPercent.ToString("0.0", Inv) + " %" : "—"),
                Card("谐波失真 THD", Finite(m.ThdPercent) ? m.ThdPercent.ToString("0.00", Inv) + " %" : "—"),
                Card("信噪比 SNR 估", Finite(m.SnrDb) ? m.SnrDb.ToString("0.0", Inv) + " dB" : "—"),
            ];
        }
    }

    static bool Finite(double v) => double.IsFinite(v);

    static MetricCardModel Card(string label, string value = "—") => new() { Label = label, Value = value };

    static string Volts(double value, string format) =>
        Finite(value) ? value.ToString(format, Inv) + " V" : "—";

    static string Frequency(double hz)
    {
        if (!Finite(hz)) return "—";
        return hz >= 1000 ? (hz / 1000).ToString("0.000", Inv) + " kHz" : hz.ToString("0.0", Inv) + " Hz";
    }

    static Node RenderCard(object? item)
    {
        var card = item as MetricCardModel ?? new MetricCardModel();
        return new Div
        {
            Class = "metric-card",
            Children =
            {
                new Div { Class = "metric-label", Children = { new UIText(card.Label) } },
                new Div { Class = "metric-value", Children = { new UIText(card.Value) } },
            },
        };
    }
}
