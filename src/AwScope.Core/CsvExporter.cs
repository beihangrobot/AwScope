using System.Globalization;
using System.Text;

namespace AwScope.Core;

/// <summary>CSV text builders (pure functions, unit-testable; the UI adds a UTF-8 BOM when saving).</summary>
public static class CsvExporter
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public const string HistoryHeader =
        "名称,创建时间,来源,波形,设定频率(Hz),幅值(Vp),偏置(V),相位(°),占空比(%),噪声(Vrms),实测频率(Hz),Vpp(V),Vrms(V),Vavg(V),THD(%),SNR(dB),采样率(Sps),采样点数,备注";

    public const string SamplesHeader = "序号,时间(ms),CH1(V),CH2(V),标记";

    public static string BuildHistoryCsv(IEnumerable<CaptureRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        var sb = new StringBuilder();
        sb.Append(HistoryHeader).Append('\n');
        foreach (var r in records)
        {
            var ch = r.PrimaryChannel;
            var m = r.PrimaryAnalysis.Metrics;
            string[] fields =
            [
                Escape(r.Name),
                Escape(r.CreatedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss", Inv)),
                Escape(r.SourceLabel),
                Escape(WaveformCatalog.NameOf(ch.Waveform)),
                F(ch.FrequencyHz, "0.###"),
                F(ch.AmplitudeVp, "0.###"),
                F(ch.OffsetV, "0.###"),
                F(ch.PhaseDeg, "0.#"),
                F(ch.DutyPercent, "0.#"),
                F(ch.NoiseVrms, "0.###"),
                F(m.FrequencyHz, "0.###"),
                F(m.Vpp, "0.####"),
                F(m.Vrms, "0.####"),
                F(m.Vavg, "0.####"),
                F(m.ThdPercent, "0.###"),
                F(m.SnrDb, "0.#"),
                F(r.SampleRateHz, "0"),
                r.SampleCount.ToString(Inv),
                Escape(r.Note),
            ];
            sb.Append(string.Join(",", fields)).Append('\n');
        }
        return sb.ToString();
    }

    public static string BuildSamplesCsv(CaptureRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var sb = new StringBuilder();
        sb.Append(SamplesHeader).Append('\n');
        int n = Math.Min(record.Ch1.Length, record.Ch2.Length);
        double fs = record.SampleRateHz > 0 ? record.SampleRateHz : 1;
        bool ch2Enabled = record.Channel2.Enabled;
        for (int i = 0; i < n; i++)
        {
            string time = (i * 1000.0 / fs).ToString("0.0000", Inv);
            string c1 = record.Ch1[i].ToString("0.0000", Inv);
            string c2 = ch2Enabled ? record.Ch2[i].ToString("0.0000", Inv) : "";
            string marker = i == record.TriggerIndex ? "触发" : "";
            sb.Append(i.ToString(Inv)).Append(',').Append(time).Append(',').Append(c1).Append(',')
                .Append(c2).Append(',').Append(marker).Append('\n');
        }
        return sb.ToString();
    }

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.IndexOfAny([',', '"', '\n', '\r']) < 0) return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    static string F(double value, string format) =>
        double.IsFinite(value) ? value.ToString(format, Inv) : "";
}
