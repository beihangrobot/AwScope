using AwScope.Core;

namespace AwScope.Core.Tests;

public class CsvExporterTests
{
    static CaptureRecord MakeRecord(int count = 16, int triggerIndex = 4)
    {
        var ch1 = TestSignals.Clean(WaveformKind.Sine);
        var ch2 = TestSignals.Clean(WaveformKind.Square, frequency: 500, amplitude: 1.5);
        var arr1 = TestSignals.Frame(ch1, count);
        var arr2 = TestSignals.Frame(ch2, count);
        return new CaptureRecord
        {
            Name = "A,\"B\"",
            CreatedAt = new DateTimeOffset(2026, 12, 23, 10, 20, 30, TimeSpan.FromHours(8)),
            SampleRateHz = TestSignals.Fs,
            Channel1 = ch1,
            Channel2 = ch2,
            Ch1 = arr1,
            Ch2 = arr2,
            TriggerIndex = triggerIndex,
            Note = "line1\nline2",
            Analysis = SignalAnalyzer.Analyze(arr1, arr2, TestSignals.Fs),
            Source = CaptureSource.Trigger,
        };
    }

    [Fact]
    public void Escape_QuotesSpecialCharacters()
    {
        Assert.Equal("plain", CsvExporter.Escape("plain"));
        Assert.Equal("\"a,b\"", CsvExporter.Escape("a,b"));
        Assert.Equal("\"a\"\"b\"", CsvExporter.Escape("a\"b"));
        Assert.Equal("\"a\nb\"", CsvExporter.Escape("a\nb"));
        Assert.Equal("", CsvExporter.Escape(null));
    }

    [Fact]
    public void SamplesCsv_HasOneRowPerSample_AndMarksTrigger()
    {
        var record = MakeRecord(16, triggerIndex: 4);
        var csv = CsvExporter.BuildSamplesCsv(record);
        var lines = csv.TrimEnd('\n').Split('\n');

        Assert.Equal(17, lines.Length);
        Assert.Equal(CsvExporter.SamplesHeader, lines[0]);
        Assert.StartsWith("0,0.0000,", lines[1]);
        Assert.StartsWith("4,0.0400,", lines[5]);
        Assert.EndsWith(",触发", lines[5]);
        Assert.DoesNotContain("触发", lines[1]);
        Assert.Equal(4, lines[5].Count(c => c == ','));
    }

    [Fact]
    public void HistoryCsv_QuotesNameAndNote_AndHasHeaderPlusRows()
    {
        var record = MakeRecord();
        record.Note = "note, with comma";
        var csv = CsvExporter.BuildHistoryCsv([record]);
        var lines = csv.TrimEnd('\n').Split('\n');

        Assert.Equal(2, lines.Length);
        Assert.Equal(CsvExporter.HistoryHeader, lines[0]);
        Assert.Contains("\"A,\"\"B\"\"\"", lines[1]);
        Assert.Contains("\"note, with comma\"", lines[1]);
        Assert.Equal(18, CsvExporter.HistoryHeader.Count(c => c == ','));
        Assert.Contains("单次触发", lines[1]);
        Assert.Contains("正弦波", lines[1]);
    }

    [Fact]
    public void HistoryCsv_EmptyList_IsHeaderOnly()
    {
        var csv = CsvExporter.BuildHistoryCsv([]);
        Assert.Equal(CsvExporter.HistoryHeader + "\n", csv);
    }

    [Fact]
    public void HistoryCsv_BlankForNaN_AndRespectsPrimaryChannel()
    {
        var record = MakeRecord();
        record.Channel1.Enabled = false;
        record.Channel2.Enabled = true;
        var csv = CsvExporter.BuildHistoryCsv([record]);
        var line = csv.Split('\n')[1];

        Assert.Contains("方波", line); // primary = CH2
        Assert.Contains("500", line);
        // White-noise-like record: NaN frequency fields become blank.
        var noise = new ChannelSettings { Waveform = WaveformKind.Noise, AmplitudeVp = 1, NoiseVrms = 0 };
        var x = SignalGenerator.GenerateFrame(noise, TestSignals.Fs, 2048);
        var noiseRecord = new CaptureRecord
        {
            Name = "noise", CreatedAt = DateTimeOffset.Now, SampleRateHz = TestSignals.Fs,
            Channel1 = noise, Channel2 = new ChannelSettings { Enabled = false },
            Ch1 = x, Ch2 = new double[2048], Analysis = SignalAnalyzer.Analyze(x, new double[2048], TestSignals.Fs),
        };
        var noiseCsv = CsvExporter.BuildHistoryCsv([noiseRecord]).Split('\n')[1];
        Assert.Contains("白噪声", noiseCsv);
        var fields = noiseCsv.Split(',');
        Assert.Equal(19, fields.Length);
        Assert.Equal("白噪声", fields[3]);
        Assert.Equal("", fields[10]); // measured frequency
        Assert.Equal("", fields[14]); // THD
        Assert.Equal("", fields[15]); // SNR
    }
}
