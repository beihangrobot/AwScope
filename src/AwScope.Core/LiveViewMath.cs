namespace AwScope.Core;

/// <summary>Display-ready single-sided amplitude spectrum for the live FFT view.</summary>
public sealed class SpectrumSnapshot
{
    public int SampleCount { get; init; }
    public int FftLength { get; init; }
    public double SampleRateHz { get; init; }
    public double[] FrequenciesHz { get; init; } = [];
    public double[] MagnitudesV { get; init; } = [];
}

/// <summary>Traces folded over two unit intervals for the live eye-diagram view.</summary>
public sealed class EyeDiagramSnapshot
{
    public double SymbolRateHz { get; init; }
    public double UnitIntervalMs { get; init; }
    public double MeanV { get; init; }
    public double MinV { get; init; }
    public double MaxV { get; init; }
    public int SamplesInWindow { get; init; }
    public double[] X { get; init; } = [];
    public double[][] Traces { get; init; } = [];
}

/// <summary>
/// Pure, allocation-light helpers behind the live waveform's FFT and eye views. Keeping these
/// out of the UI lets the same math run on desktop and WebAssembly and be unit-tested.
/// </summary>
public static class LiveViewMath
{
    /// <summary>
    /// Computes a Hann-windowed amplitude spectrum (peak volts) from <paramref name="samples"/>.
    /// The returned display points are max-pooled to at most <paramref name="displayBins"/> so a
    /// 100000-point live window stays cheap to draw. Each point's frequency is the original FFT
    /// bin that supplied its amplitude (preserving narrow sine peaks).
    /// </summary>
    public static SpectrumSnapshot? BuildSpectrum(
        ReadOnlySpan<double> samples, double sampleRateHz, int displayBins = 256)
    {
        if (samples.Length < 8 || !double.IsFinite(sampleRateHz) || sampleRateHz <= 0 || displayBins < 8)
            return null;

        double[] amplitudes = Fft.AmplitudeSpectrum(samples, useHann: true);
        if (amplitudes.Length < 2) return null;

        int sourceBins = amplitudes.Length;
        int count = Math.Min(displayBins, sourceBins);
        int fftLength = (sourceBins - 1) * 2;
        double binHz = sampleRateHz / fftLength;
        var frequencies = new double[count];
        var magnitudes = new double[count];

        for (int i = 0; i < count; i++)
        {
            int start, end;
            if (count == sourceBins)
            {
                start = i;
                end = i + 1;
            }
            else
            {
                start = (int)((long)i * sourceBins / count);
                end = (int)((long)(i + 1) * sourceBins / count);
                if (end <= start) end = start + 1;
            }

            int best = start;
            double bestAmplitude = double.NegativeInfinity;
            for (int b = start; b < end && b < sourceBins; b++)
            {
                if (amplitudes[b] > bestAmplitude)
                {
                    bestAmplitude = amplitudes[b];
                    best = b;
                }
            }

            frequencies[i] = best * binHz;
            magnitudes[i] = double.IsFinite(bestAmplitude) ? Math.Max(0, bestAmplitude) : 0;
        }

        return new SpectrumSnapshot
        {
            SampleCount = samples.Length,
            FftLength = fftLength,
            SampleRateHz = sampleRateHz,
            FrequenciesHz = frequencies,
            MagnitudesV = magnitudes,
        };
    }

    /// <summary>
    /// Folds a periodic waveform into overlapping two-unit-interval traces. Rising crossings
    /// through the mean voltage (with 6% hysteresis) choose the trace starts; each trace is
    /// resampled with linear interpolation at <paramref name="pointsPerUi"/> points per UI.
    /// Returns null when fewer than two unit intervals fit in the window or no rising edge exists.
    /// </summary>
    public static EyeDiagramSnapshot? BuildEyeDiagram(
        ReadOnlySpan<double> samples,
        double sampleRateHz,
        double symbolRateHz,
        int maxTraces = 24,
        int pointsPerUi = 40)
    {
        if (samples.Length < 8 || maxTraces < 1 || pointsPerUi < 4
            || !double.IsFinite(sampleRateHz) || sampleRateHz <= 0
            || !double.IsFinite(symbolRateHz) || symbolRateHz <= 0)
            return null;

        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;
        double sum = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double v = samples[i];
            if (!double.IsFinite(v)) return null;
            if (v < min) min = v;
            if (v > max) max = v;
            sum += v;
        }
        double span = max - min;
        if (span < 1e-9) return null;
        double mean = sum / samples.Length;
        double periodSamples = sampleRateHz / symbolRateHz;
        if (!double.IsFinite(periodSamples) || periodSamples < 4) return null;

        int traceLength = (int)Math.Ceiling(2.0 * periodSamples) + 1;
        if (traceLength > samples.Length) return null;

        double hysteresis = 0.06 * span;
        double low = mean - hysteresis;
        double high = mean + hysteresis;
        var starts = new List<int>();
        bool belowLow = false;
        bool armed = false;
        for (int i = 0; i < samples.Length; i++)
        {
            double v = samples[i];
            if (armed)
            {
                if (v <= low)
                {
                    armed = false;
                    belowLow = true;
                }
            }
            else if (belowLow)
            {
                if (v >= high)
                {
                    if (i + traceLength <= samples.Length) starts.Add(i);
                    armed = true;
                    belowLow = false;
                }
            }
            else if (v <= low)
            {
                belowLow = true;
            }
        }

        if (starts.Count == 0) return null;
        int traceCount = Math.Min(maxTraces, starts.Count);
        int pointCount = pointsPerUi * 2 + 1;
        var x = new double[pointCount];
        for (int k = 0; k < pointCount; k++) x[k] = k / (double)pointsPerUi;

        var traces = new double[traceCount][];
        for (int t = 0; t < traceCount; t++)
        {
            int startIndex = traceCount == 1
                ? 0
                : (int)Math.Round(t * (starts.Count - 1.0) / (traceCount - 1), MidpointRounding.AwayFromZero);
            int start = starts[startIndex];
            var trace = new double[pointCount];
            for (int k = 0; k < pointCount; k++)
            {
                double pos = start + x[k] * periodSamples;
                int i0 = (int)Math.Floor(pos);
                int i1 = Math.Min(i0 + 1, samples.Length - 1);
                double frac = pos - i0;
                trace[k] = samples[i0] * (1 - frac) + samples[i1] * frac;
            }
            traces[t] = trace;
        }

        return new EyeDiagramSnapshot
        {
            SymbolRateHz = symbolRateHz,
            UnitIntervalMs = 1000.0 / symbolRateHz,
            MeanV = mean,
            MinV = min,
            MaxV = max,
            SamplesInWindow = samples.Length,
            X = x,
            Traces = traces,
        };
    }
}
