using System.Globalization;

namespace AwScope.Core;

public readonly record struct ScatterSample(double X, double Y);

/// <summary>One time segment of a waveform: first value = open, last = close, extremes = high/low.</summary>
public sealed class OhlcSegment
{
    public double XMs { get; init; }
    public double Open { get; init; }
    public double High { get; init; }
    public double Low { get; init; }
    public double Close { get; init; }
    public string Label { get; init; } = string.Empty;
}

/// <summary>Derived views used by the non-time-series chart controls.</summary>
public static class WaveformFeatures
{
    public const int DefaultOhlcSegments = 32;
    public const int MaxScatterPoints = 600;

    public static IReadOnlyList<OhlcSegment> BuildOhlc(ReadOnlySpan<double> y, double sampleRateHz,
        int segments = DefaultOhlcSegments)
    {
        var result = new List<OhlcSegment>();
        if (y.Length == 0 || segments <= 0 || !(sampleRateHz > 0)) return result;
        int used = Math.Min(segments, y.Length);
        for (int s = 0; s < used; s++)
        {
            int start = (int)((long)s * y.Length / used);
            int end = (int)((long)(s + 1) * y.Length / used);
            if (end <= start) continue;

            double open = y[start];
            double close = y[end - 1];
            double high = y[start];
            double low = y[start];
            for (int i = start + 1; i < end; i++)
            {
                double v = y[i];
                if (v > high) high = v;
                if (v < low) low = v;
            }

            double centerSamples = (start + end - 1) / 2.0;
            result.Add(new OhlcSegment
            {
                XMs = centerSamples * 1000.0 / sampleRateHz,
                Open = open,
                High = high,
                Low = low,
                Close = close,
                Label = string.Create(CultureInfo.InvariantCulture, $"{start * 1000.0 / sampleRateHz:0.00} ms"),
            });
        }
        return result;
    }

    public static IReadOnlyList<ScatterSample> BuildXy(double[] ch1, double[] ch2,
        int maxPoints = MaxScatterPoints)
    {
        ArgumentNullException.ThrowIfNull(ch1);
        ArgumentNullException.ThrowIfNull(ch2);
        int n = Math.Min(ch1.Length, ch2.Length);
        if (n <= 0) return [];
        int stride = Math.Max(1, (int)Math.Ceiling(n / (double)Math.Max(1, maxPoints)));
        var list = new List<ScatterSample>((n + stride - 1) / stride);
        for (int i = 0; i < n; i += stride)
            list.Add(new ScatterSample(ch1[i], ch2[i]));
        return list;
    }

    /// <summary>X = time in ms, Y = voltage. Used when only one channel is enabled.</summary>
    public static IReadOnlyList<ScatterSample> BuildTimeValue(double[] y, double sampleRateHz,
        int maxPoints = MaxScatterPoints)
    {
        ArgumentNullException.ThrowIfNull(y);
        int n = y.Length;
        if (n <= 0) return [];
        int stride = Math.Max(1, (int)Math.Ceiling(n / (double)Math.Max(1, maxPoints)));
        var list = new List<ScatterSample>((n + stride - 1) / stride);
        for (int i = 0; i < n; i += stride)
            list.Add(new ScatterSample(i * 1000.0 / sampleRateHz, y[i]));
        return list;
    }
}
