using AwScope.Core;

namespace AwScope.Core.Tests;

public class SignalAnalyzerTests
{
    [Fact]
    public void Sine_MeasuresFrequency_WithLowThd_AndFundamentalDominates()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine));
        var analysis = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs);
        var m = analysis.Metrics;

        Assert.InRange(m.FrequencyHz, 995, 1005);
        Assert.InRange(m.PeriodMs, 0.995, 1.005);
        Assert.InRange(m.Vrms, 1.39, 1.45);
        Assert.InRange(m.Vpp, 3.9, 4.1);
        Assert.True(m.ThdPercent < 2.5, $"THD was {m.ThdPercent}");
        Assert.True(analysis.HarmonicsValid);
        Assert.InRange(analysis.Harmonics[0], 1.9, 2.1);
        Assert.True(analysis.Harmonics[1] < 0.12);
        Assert.True(analysis.Energy.FundamentalPercent > 95);
    }

    [Fact]
    public void Square_HasOddHarmonics_AndExpectedThd()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Square));
        var analysis = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs);

        Assert.True(analysis.HarmonicsValid);
        // Peak amplitudes of a +/-2 V square wave: fundamental 4A/pi = 2.546 V,
        // 3rd = 0.849 V, 5th = 0.509 V, even harmonics ~ 0.
        Assert.InRange(analysis.Harmonics[0], 2.35, 2.75);
        Assert.True(analysis.Harmonics[1] < 0.15, $"2nd = {analysis.Harmonics[1]}");
        Assert.InRange(analysis.Harmonics[2], 0.7, 1.0);   // 4A/(3*pi)
        Assert.InRange(analysis.Harmonics[4], 0.4, 0.65);  // 4A/(5*pi)
        Assert.True(analysis.Harmonics[3] < 0.15);         // 4th is even
        Assert.InRange(analysis.Metrics.ThdPercent, 35, 58);
    }

    [Fact]
    public void Triangle_HasLowEvenHarmonics()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Triangle, frequency: 2000, amplitude: 1.5));
        var analysis = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs);
        var m = analysis.Metrics;

        Assert.InRange(m.FrequencyHz, 1970, 2030);
        Assert.InRange(m.Vrms, 0.836, 0.896);
        Assert.True(analysis.Harmonics[1] < 0.06, $"2nd = {analysis.Harmonics[1]}");
        Assert.InRange(analysis.Harmonics[2], 0.05, 0.25); // 3rd harmonic
        Assert.True(m.ThdPercent > 5 && m.ThdPercent < 30, $"THD = {m.ThdPercent}");
    }

    [Fact]
    public void SquareDutyCycle_IsMeasured()
    {
        var settings = TestSignals.Clean(WaveformKind.Square);
        settings.DutyPercent = 25;
        var y = TestSignals.Frame(settings);
        var m = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs).Metrics;

        Assert.InRange(m.FrequencyHz, 985, 1015);
        Assert.InRange(m.DutyPercent, 22, 28);
    }

    [Fact]
    public void WhiteNoise_HasNoFrequency_AndEnergyIsMostlyNoise()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Noise, amplitude: 1.0));
        var analysis = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs);
        var m = analysis.Metrics;

        Assert.True(double.IsNaN(m.FrequencyHz));
        Assert.True(double.IsNaN(m.ThdPercent));
        Assert.True(double.IsNaN(m.SnrDb));
        Assert.False(analysis.HarmonicsValid);
        Assert.True(analysis.Harmonics.All(h => h == 0));
        Assert.True(analysis.Energy.NoisePercent > 94, $"noise% = {analysis.Energy.NoisePercent}");
    }

    [Fact]
    public void FlatLine_IsSafe_AndHasNoEnergyData()
    {
        var y = new double[2048];
        var analysis = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs);

        Assert.Equal(0, analysis.Metrics.Vpp);
        Assert.Equal(0, analysis.Metrics.Vrms);
        Assert.True(double.IsNaN(analysis.Metrics.FrequencyHz));
        Assert.False(analysis.Energy.HasData);
        Assert.Equal(0, analysis.Energy.NoisePercent);
    }

    [Fact]
    public void EnergyPercentages_SumToOneHundred_AndIncludeDc()
    {
        var settings = TestSignals.Clean(WaveformKind.Sine);
        settings.OffsetV = 1.0;
        settings.NoiseVrms = 0.2;
        var y = TestSignals.Frame(settings);
        var ch = SignalAnalyzer.AnalyzeChannel(y, TestSignals.Fs);
        var energy = ch.Energy;

        Assert.True(energy.HasData, $"HasData false; dc={energy.DcPercent} fund={energy.FundamentalPercent} harm={energy.HarmonicPercent} noise={energy.NoisePercent}");
        double sum = energy.DcPercent + energy.FundamentalPercent + energy.HarmonicPercent + energy.NoisePercent;
        Assert.True(sum >= 99.99 && sum <= 100.01, $"sum={sum} dc={energy.DcPercent} fund={energy.FundamentalPercent} harm={energy.HarmonicPercent} noise={energy.NoisePercent}");
        Assert.True(energy.DcPercent > 10, $"dc={energy.DcPercent}"); // offset 1.0 contributes real DC power
        Assert.True(energy.FundamentalPercent > energy.NoisePercent, $"fund={energy.FundamentalPercent} noise={energy.NoisePercent}");
        Assert.True(energy.DcPercent >= 0 && energy.FundamentalPercent >= 0 && energy.HarmonicPercent >= 0 && energy.NoisePercent >= 0, "negative share");
    }

    [Fact]
    public void Fft_CoherentSine_ReachesPeakAmplitude_AndDcIsNormalized()
    {
        const int n = 2048;
        // Choose a frequency that falls exactly on FFT bin 10.
        double f = 10.0 * TestSignals.Fs / n;
        var sine = new double[n];
        for (int i = 0; i < n; i++) sine[i] = 2.0 * Math.Sin(2 * Math.PI * f * i / TestSignals.Fs);
        var spectrum = Fft.AmplitudeSpectrum(sine, useHann: true);

        Assert.Equal(n / 2 + 1, spectrum.Length);
        Assert.InRange(spectrum[10], 1.9, 2.1);
        Assert.True(spectrum[20] < 0.05, $"20th bin={spectrum[20]}");
        // A Hann window splits a coherent sine across the two adjacent bins at half amplitude.
        Assert.InRange(spectrum[11], 0.9, 1.1);

        var dc = new double[n];
        Array.Fill(dc, 1.0);
        var dcSpectrum = Fft.AmplitudeSpectrum(dc, useHann: true);
        Assert.InRange(dcSpectrum[0], 0.99, 1.01);
    }

    [Fact]
    public void AnalyzePairs_BothChannels()
    {
        var ch1 = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine));
        var ch2 = TestSignals.Frame(TestSignals.Clean(WaveformKind.Square, frequency: 2000));
        var result = SignalAnalyzer.Analyze(ch1, ch2, TestSignals.Fs);

        Assert.InRange(result.Ch1.Metrics.FrequencyHz, 995, 1005);
        Assert.InRange(result.Ch2.Metrics.FrequencyHz, 1980, 2020);
        Assert.Equal(2048, result.SampleCount);
    }
}
