namespace AwScope.Core;

/// <summary>Mutable per-channel generator settings (a snapshot is stored in every capture).</summary>
public sealed class ChannelSettings
{
    public bool Enabled { get; set; } = true;
    public WaveformKind Waveform { get; set; } = WaveformKind.Sine;
    public double FrequencyHz { get; set; } = 1000;
    public double AmplitudeVp { get; set; } = 2.0;
    public double OffsetV { get; set; }
    public double PhaseDeg { get; set; }
    public double DutyPercent { get; set; } = 50;
    public double NoiseVrms { get; set; } = 0.05;

    public ChannelSettings Clone() => (ChannelSettings)MemberwiseClone();
}
