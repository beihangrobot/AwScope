using AwScope.Core;
using Xunit;

namespace AwScope.Core.Tests;

public sealed class LiveViewMathTests
{
    [Fact]
    public void Spectrum_finds_the_peak_frequency_and_peak_amplitude_of_a_sine()
    {
        // 4096 samples at 100 kSps = a power-of-two FFT with 24.4 Hz bin spacing.
        double[] samples = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine, 1000, 2), 4096);
        var spectrum = LiveViewMath.BuildSpectrum(samples, TestSignals.Fs);

        Assert.NotNull(spectrum);
        Assert.True(spectrum!.SampleCount == 4096);
        Assert.True(spectrum.FrequenciesHz.Length <= 256);
        int peak = 0;
        for (int i = 1; i < spectrum.MagnitudesV.Length; i++)
            if (spectrum.MagnitudesV[i] > spectrum.MagnitudesV[peak]) peak = i;

        Assert.InRange(spectrum.FrequenciesHz[peak], 900, 1100);
        Assert.InRange(spectrum.MagnitudesV[peak], 1.8, 2.2);
        Assert.Equal(4096, spectrum.FftLength);
    }

    [Fact]
    public void Spectrum_returns_null_for_too_few_samples_or_bad_rates()
    {
        Assert.Null(LiveViewMath.BuildSpectrum(new double[7], TestSignals.Fs));
        Assert.Null(LiveViewMath.BuildSpectrum(new double[64], 0));
        Assert.Null(LiveViewMath.BuildSpectrum(new double[64], double.NaN));
    }

    [Fact]
    public void Spectrum_pool_keeps_narrow_peaks_and_never_returns_negative_bins()
    {
        double[] samples = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine, 2500, 1.5), 8192);
        var spectrum = LiveViewMath.BuildSpectrum(samples, TestSignals.Fs, displayBins: 64);

        Assert.NotNull(spectrum);
        Assert.True(spectrum!.FrequenciesHz.Length <= 64);
        Assert.All(spectrum.MagnitudesV, v => Assert.True(v >= 0 && double.IsFinite(v)));
        Assert.Contains(spectrum.MagnitudesV, v => v > 1.3);
        Assert.Contains(spectrum.FrequenciesHz, f => f is > 2400 and < 2600);
    }

    [Fact]
    public void Eye_diagram_folds_a_sine_into_overlapping_two_ui_traces()
    {
        double[] samples = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine, 1000, 2), 4096);
        var eye = LiveViewMath.BuildEyeDiagram(samples, TestSignals.Fs, 1000);

        Assert.NotNull(eye);
        Assert.Equal(1000, eye!.SymbolRateHz, 6);
        Assert.InRange(eye.Traces.Length, 1, 24);
        Assert.NotEmpty(eye.Traces);
        Assert.Equal(81, eye.X.Length);
        Assert.Equal(0, eye.X[0], 9);
        Assert.Equal(2, eye.X[^1], 9);
        foreach (double[] trace in eye.Traces)
        {
            Assert.Equal(81, trace.Length);
            Assert.InRange(trace.Max(), 1.7, 2.2);
            Assert.InRange(trace.Min(), -2.2, -1.7);
        }
        Assert.InRange(eye.UnitIntervalMs, 0.999, 1.001);
    }

    [Fact]
    public void Eye_diagram_returns_null_when_the_window_is_shorter_than_two_unit_intervals()
    {
        double[] samples = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine, 1000, 2), 150);
        Assert.Null(LiveViewMath.BuildEyeDiagram(samples, TestSignals.Fs, 1000));
    }

    [Fact]
    public void Eye_diagram_returns_null_for_a_constant_signal()
    {
        var samples = new double[1024];
        Assert.Null(LiveViewMath.BuildEyeDiagram(samples, TestSignals.Fs, 1000));
    }
}
