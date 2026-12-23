namespace AwScope.Core;

public enum CaptureSource
{
    Example = 0,
    Trigger = 1,
    Manual = 2,
}

/// <summary>A frozen capture frame plus its configuration snapshot and cached analysis.</summary>
public sealed class CaptureRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public CaptureSource Source { get; set; }
    public bool IsExample { get; set; }

    public double SampleRateHz { get; set; }
    public ChannelSettings Channel1 { get; set; } = new();
    public ChannelSettings Channel2 { get; set; } = new();
    public TriggerSettings Trigger { get; set; } = new();

    public double[] Ch1 { get; set; } = [];
    public double[] Ch2 { get; set; } = [];
    public int TriggerIndex { get; set; } = 512;
    public double TimePerDivMs { get; set; } = 1.0;
    public double VoltsPerDiv { get; set; } = 0.5;

    public string Note { get; set; } = string.Empty;

    public SignalAnalysis Analysis { get; set; } = new();

    public int SampleCount => Ch1.Length;

    public int PrimaryChannelIndex => Channel1.Enabled ? 0 : Channel2.Enabled ? 1 : 0;
    public ChannelSettings PrimaryChannel => PrimaryChannelIndex == 0 ? Channel1 : Channel2;
    public ChannelAnalysis PrimaryAnalysis => Analysis.Channel(PrimaryChannelIndex);
    public string PrimaryWaveformName => WaveformCatalog.NameOf(PrimaryChannel.Waveform);

    public string TriggerSummary =>
        $"{(Trigger.SourceChannel == 0 ? "CH1" : "CH2")} {(Trigger.Edge == TriggerEdge.Rising ? "↑" : "↓")} {Trigger.LevelV:0.00} V";

    public string SourceLabel => Source switch
    {
        CaptureSource.Trigger => "单次触发",
        CaptureSource.Manual => "手动保存",
        _ => "示例",
    };
}
