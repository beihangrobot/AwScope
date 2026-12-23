namespace AwScope.Core;

/// <summary>Available simulated waveforms.</summary>
public enum WaveformKind
{
    Sine = 0,
    Square = 1,
    Triangle = 2,
    Sawtooth = 3,
    Pulse = 4,
    Noise = 5,
}

/// <summary>Display names and small helpers for <see cref="WaveformKind"/>.</summary>
public static class WaveformCatalog
{
    public static readonly string[] Names = ["正弦波", "方波", "三角波", "锯齿波", "脉冲波", "白噪声"];
    public static readonly string[] ShortNames = ["正弦", "方波", "三角", "锯齿", "脉冲", "噪声"];

    public static string NameOf(WaveformKind kind) => Names[(int)kind];
    public static string ShortNameOf(WaveformKind kind) => ShortNames[(int)kind];
    public static int IndexOf(WaveformKind kind) => (int)kind;

    public static WaveformKind FromIndex(int index) =>
        (WaveformKind)Math.Clamp(index, 0, Names.Length - 1);

    /// <summary>Duty cycle only affects the square and pulse waveforms.</summary>
    public static bool UsesDuty(WaveformKind kind) =>
        kind is WaveformKind.Square or WaveformKind.Pulse;

    /// <summary>Frequency / phase are not meaningful for white noise.</summary>
    public static bool UsesFrequency(WaveformKind kind) => kind != WaveformKind.Noise;
}
