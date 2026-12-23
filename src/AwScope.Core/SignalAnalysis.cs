namespace AwScope.Core;

/// <summary>Time-domain measurement results for one channel. Unmeasurable values are NaN.</summary>
public sealed class SignalMetrics
{
    public double Vmax { get; init; }
    public double Vmin { get; init; }
    public double Vpp { get; init; }
    public double Vavg { get; init; }
    public double Vrms { get; init; }
    public double FrequencyHz { get; init; } = double.NaN;
    public double PeriodMs { get; init; } = double.NaN;
    public double DutyPercent { get; init; } = double.NaN;
    public double ThdPercent { get; init; } = double.NaN;
    public double SnrDb { get; init; } = double.NaN;

    public static SignalMetrics Empty => new()
    {
        Vmax = double.NaN, Vmin = double.NaN, Vpp = double.NaN, Vavg = double.NaN, Vrms = double.NaN,
    };
}

/// <summary>Power breakdown as percentages of total power (sums to ~100 when total &gt; 0).</summary>
public sealed class EnergyBreakdown
{
    public double DcPercent { get; init; }
    public double FundamentalPercent { get; init; }
    public double HarmonicPercent { get; init; }
    public double NoisePercent { get; init; }
    public bool HasData { get; init; }
}

public sealed class ChannelAnalysis
{
    public const int HarmonicCount = 10;

    public SignalMetrics Metrics { get; init; } = new();

    /// <summary>Peak amplitude of the 1st .. 10th harmonic in volts (index 0 = fundamental).</summary>
    public double[] Harmonics { get; init; } = new double[HarmonicCount];

    public bool HarmonicsValid { get; init; }
    public EnergyBreakdown Energy { get; init; } = new();
}

public sealed class SignalAnalysis
{
    public ChannelAnalysis Ch1 { get; init; } = new();
    public ChannelAnalysis Ch2 { get; init; } = new();
    public double SampleRateHz { get; init; }
    public int SampleCount { get; init; }

    public ChannelAnalysis Channel(int index) => index == 0 ? Ch1 : Ch2;
}
