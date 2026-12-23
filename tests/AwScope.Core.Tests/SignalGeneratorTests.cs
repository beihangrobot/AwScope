using AwScope.Core;

namespace AwScope.Core.Tests;

public class SignalGeneratorTests
{
    const double Fs = TestSignals.Fs;

    [Fact]
    public void Sine_BlockStatistics_MatchTheory()
    {
        var settings = TestSignals.Clean(WaveformKind.Sine);
        settings.OffsetV = 0.5;
        var y = TestSignals.Frame(settings);

        double avg = y.Average();
        double rms = Math.Sqrt(y.Average(v => v * v));

        // 2048 samples are 20.48 cycles of 1 kHz at 100 kSps: the partial cycle
        // leaves a small mean residual on top of the 0.5 V offset.
        Assert.InRange(avg, 0.46, 0.54);
        Assert.InRange(rms, 1.47, 1.53); // sqrt(0.25 + 2.0)
        Assert.InRange(y.Max() - y.Min(), 3.85, 4.1);
        Assert.InRange(TestSignals.Analyze(y).FrequencyHz, 985, 1015);
    }

    [Fact]
    public void Square_WithDutyCycle_HasExpectedMeanAndExtremes()
    {
        var settings = TestSignals.Clean(WaveformKind.Square);
        settings.DutyPercent = 25;
        var y = TestSignals.Frame(settings);

        // +1 for 25% of each period, -1 otherwise => mean = -0.5 => -1.0 V at amplitude 2.
        Assert.InRange(y.Average(), -1.08, -0.92);
        Assert.InRange(y.Max(), 1.99, 2.0001);
        Assert.InRange(y.Min(), -2.0001, -1.99);
    }

    [Fact]
    public void Triangle_And_Sawtooth_HaveTheoryRms()
    {
        foreach (var kind in new[] { WaveformKind.Triangle, WaveformKind.Sawtooth })
        {
            var settings = TestSignals.Clean(kind, frequency: 2000, amplitude: 1.5);
            var y = TestSignals.Frame(settings);
            double rms = Math.Sqrt(y.Average(v => v * v));

            Assert.InRange(rms, 1.5 / Math.Sqrt(3) - 0.03, 1.5 / Math.Sqrt(3) + 0.03);
            Assert.InRange(TestSignals.Analyze(y).FrequencyHz, 1970, 2030);
        }
    }

    [Fact]
    public void Pulse_IsUnipolar_AndMeanFollowsDuty()
    {
        var settings = TestSignals.Clean(WaveformKind.Pulse, frequency: 2000, amplitude: 1.5);
        settings.DutyPercent = 20;
        var y = TestSignals.Frame(settings);

        Assert.InRange(y.Average(), 0.27, 0.33); // 1.5 * 0.20
        Assert.InRange(y.Min(), -1e-9, 1e-9);
        Assert.InRange(y.Max(), 1.49, 1.51);

        var metrics = TestSignals.Analyze(y);
        Assert.InRange(metrics.FrequencyHz, 1970, 2030);
        Assert.InRange(metrics.DutyPercent, 16, 24);
    }

    [Fact]
    public void WhiteNoise_IsReproducible_AndHasUnitScale()
    {
        var settings = TestSignals.Clean(WaveformKind.Noise, amplitude: 1.0);
        var a = SignalGenerator.GenerateFrame(settings, Fs, 16384, seed: 42);
        var b = SignalGenerator.GenerateFrame(settings, Fs, 16384, seed: 42);
        var c = SignalGenerator.GenerateFrame(settings, Fs, 16384, seed: 43);

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        double mean = a.Average();
        double std = Math.Sqrt(a.Average(v => (v - mean) * (v - mean)));
        Assert.InRange(mean, -0.05, 0.05);
        Assert.InRange(std, 0.94, 1.06);
    }

    [Fact]
    public void AdditiveNoise_ChangesSamples_ButNotTheCarrier()
    {
        var clean = TestSignals.Clean(WaveformKind.Sine);
        var noisy = TestSignals.Clean(WaveformKind.Sine);
        noisy.NoiseVrms = 0.2;
        var a = TestSignals.Frame(clean, count: 4096);
        var b = TestSignals.Frame(noisy, count: 4096);

        Assert.NotEqual(a, b);
        Assert.InRange(TestSignals.Analyze(b).FrequencyHz, 985, 1015);
    }

    [Fact]
    public void PhaseAccumulator_ContinuesAcrossFrequencyChange()
    {
        const double fs = 100_000;
        var generator = new SignalGenerator(7);
        var settings = TestSignals.Clean(WaveformKind.Sine, frequency: 500, amplitude: 1);
        var first = new double[100];
        generator.Fill(0, settings, fs, first);

        settings.FrequencyHz = 5000;
        var second = new double[100];
        generator.Fill(0, settings, fs, second);

        double thetaAfterFirst = 100 * 2 * Math.PI * 500 / fs;
        double expected0 = Math.Sin(thetaAfterFirst);
        double expected1 = Math.Sin(thetaAfterFirst + 2 * Math.PI * 5000 / fs);
        Assert.Equal(expected0, second[0], 9);
        Assert.Equal(expected1, second[1], 9);
    }

    [Fact]
    public void PhaseOffset_ShiftsWaveform()
    {
        var s0 = TestSignals.Clean(WaveformKind.Sine, amplitude: 1);
        s0.FrequencyHz = 100; // very slow so adjacent samples are nearly equal
        var s90 = TestSignals.Clean(WaveformKind.Sine, amplitude: 1);
        s90.FrequencyHz = 100;
        s90.PhaseDeg = 90;
        s90.OffsetV = 0;
        var a = TestSignals.Frame(s0, count: 16);
        var b = TestSignals.Frame(s90, count: 16);
        Assert.InRange(b[0], 0.99, 1.0); // sin(90 deg) = 1
        Assert.InRange(a[0], -0.001, 0.001);
    }
}
