using AwScope.Core;

namespace AwScope.Core.Tests;

internal static class TestSignals
{
    public const double Fs = 100_000;
    public const int Count = 2048;

    public static ChannelSettings Clean(WaveformKind kind, double frequency = 1000, double amplitude = 2) => new()
    {
        Enabled = true,
        Waveform = kind,
        FrequencyHz = frequency,
        AmplitudeVp = amplitude,
        OffsetV = 0,
        PhaseDeg = 0,
        DutyPercent = 50,
        NoiseVrms = 0,
    };

    public static double[] Frame(ChannelSettings settings, int count = Count, double fs = Fs, int seed = 1234) =>
        SignalGenerator.GenerateFrame(settings, fs, count, seed);

    public static SignalMetrics Analyze(double[] samples, double fs = Fs) =>
        SignalAnalyzer.AnalyzeChannel(samples, fs).Metrics;
}
