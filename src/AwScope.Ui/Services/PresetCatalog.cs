using AwScope.Core;

namespace AwScope.Desktop;

public sealed class PresetDefinition
{
    public string Name { get; init; } = "";
    public string Hint { get; init; } = "";
    public string ShortNote { get; init; } = "";
    public double SampleRateHz { get; init; } = 100_000;
    public double TimePerDivMs { get; init; } = 1.0;
    public double VoltsPerDiv { get; init; } = 0.5;
    public ChannelSettings Ch1 { get; init; } = new();
    public ChannelSettings Ch2 { get; init; } = new();
}

/// <summary>Six built-in signal presets; also used to create the seeded example captures.</summary>
public static class PresetCatalog
{
    public static readonly PresetDefinition[] All =
    [
        new()
        {
            Name = "双通道正交",
            ShortNote = "示例：双通道正交 → 椭圆",
            Hint = "CH1 正弦 1 kHz / 2.0 Vp；CH2 同频 1.5 Vp、相位 90° → XY 视图呈椭圆",
            SampleRateHz = 100_000, TimePerDivMs = 1.0, VoltsPerDiv = 0.5,
            Ch1 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Sine, FrequencyHz = 1000, AmplitudeVp = 2.0, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.05 },
            Ch2 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Sine, FrequencyHz = 1000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 90, DutyPercent = 50, NoiseVrms = 0.03 },
        },
        new()
        {
            Name = "方波谐波",
            ShortNote = "示例：方波奇次谐波明显",
            Hint = "CH1 方波 1 kHz / 2.0 Vp / 占空比 50%，噪声 0.03 Vrms → 谐波柱状图可见奇次谐波，THD≈48%",
            SampleRateHz = 100_000, TimePerDivMs = 0.5, VoltsPerDiv = 0.5,
            Ch1 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Square, FrequencyHz = 1000, AmplitudeVp = 2.0, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.03 },
            Ch2 = new ChannelSettings { Enabled = false, Waveform = WaveformKind.Sine, FrequencyHz = 1000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.02 },
        },
        new()
        {
            Name = "三角波",
            ShortNote = "示例：谐波按 1/k² 衰减",
            Hint = "CH1 三角波 2 kHz / 1.5 Vp，噪声 0.04 Vrms → 谐波按 1/k² 衰减",
            SampleRateHz = 100_000, TimePerDivMs = 0.2, VoltsPerDiv = 0.5,
            Ch1 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Triangle, FrequencyHz = 2000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.04 },
            Ch2 = new ChannelSettings { Enabled = false, Waveform = WaveformKind.Sine, FrequencyHz = 1000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.02 },
        },
        new()
        {
            Name = "锯齿波",
            ShortNote = "示例：奇偶次谐波都有",
            Hint = "CH1 锯齿波 1 kHz / 2.0 Vp，噪声 0.05 Vrms → 奇次、偶次谐波都可见",
            SampleRateHz = 100_000, TimePerDivMs = 0.5, VoltsPerDiv = 0.5,
            Ch1 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Sawtooth, FrequencyHz = 1000, AmplitudeVp = 2.0, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.05 },
            Ch2 = new ChannelSettings { Enabled = false, Waveform = WaveformKind.Sine, FrequencyHz = 1000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.02 },
        },
        new()
        {
            Name = "脉冲波",
            ShortNote = "示例：脉冲波 占空比 20%",
            Hint = "CH1 脉冲波 2 kHz / 1.5 Vp / 占空比 20%，噪声 0.02 Vrms → 占空比改变频谱包络",
            SampleRateHz = 100_000, TimePerDivMs = 0.2, VoltsPerDiv = 0.5,
            Ch1 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Pulse, FrequencyHz = 2000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 0, DutyPercent = 20, NoiseVrms = 0.02 },
            Ch2 = new ChannelSettings { Enabled = false, Waveform = WaveformKind.Sine, FrequencyHz = 1000, AmplitudeVp = 1.5, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.02 },
        },
        new()
        {
            Name = "噪声与弱信号",
            ShortNote = "示例：基波叠加明显噪声",
            Hint = "CH1 白噪声 1.0 V（幅值=σ），CH2 正弦 500 Hz / 1.2 Vp → 能量饼图出现明显噪声片",
            SampleRateHz = 100_000, TimePerDivMs = 1.0, VoltsPerDiv = 1.0,
            Ch1 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Noise, FrequencyHz = 1000, AmplitudeVp = 1.0, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.05 },
            Ch2 = new ChannelSettings { Enabled = true, Waveform = WaveformKind.Sine, FrequencyHz = 500, AmplitudeVp = 1.2, OffsetV = 0, PhaseDeg = 0, DutyPercent = 50, NoiseVrms = 0.03 },
        },
    ];

    public static readonly string[] Names = All.Select(p => p.Name).ToArray();

    /// <summary>Builds a fully analysed example capture for a preset (offline, deterministic seed).</summary>
    public static CaptureRecord CreateExample(PresetDefinition preset, DateTimeOffset createdAt, int index)
    {
        var ch1 = preset.Ch1.Clone();
        var ch2 = preset.Ch2.Clone();
        int seed = 7001 + index * 17;
        var a1 = SignalGenerator.GenerateFrame(ch1, preset.SampleRateHz, ScopeOptions.CaptureLength, seed);
        var a2 = SignalGenerator.GenerateFrame(ch2, preset.SampleRateHz, ScopeOptions.CaptureLength, seed + 1);
        if (!ch1.Enabled) Array.Clear(a1);
        if (!ch2.Enabled) Array.Clear(a2);

        return new CaptureRecord
        {
            Name = "示例 · " + preset.Name,
            CreatedAt = createdAt,
            Source = CaptureSource.Example,
            IsExample = true,
            SampleRateHz = preset.SampleRateHz,
            Channel1 = ch1,
            Channel2 = ch2,
            Trigger = new TriggerSettings { SourceChannel = ch1.Enabled ? 0 : 1, Edge = TriggerEdge.Rising, LevelV = 0 },
            Ch1 = a1,
            Ch2 = a2,
            TriggerIndex = ScopeOptions.PreTriggerSamples,
            TimePerDivMs = preset.TimePerDivMs,
            VoltsPerDiv = preset.VoltsPerDiv,
            Note = preset.ShortNote,
            Analysis = SignalAnalyzer.Analyze(a1, a2, preset.SampleRateHz),
        };
    }
}
