namespace AwScope.Core;

/// <summary>Tiny dependency-free radix-2 FFT with a single-sided amplitude spectrum.</summary>
public static class Fft
{
    public static int NextPowerOfTwo(int value)
    {
        if (value <= 1) return 1;
        int n = 1;
        while (n < value) n <<= 1;
        return n;
    }

    /// <summary>
    /// Returns the single-sided amplitude spectrum (bins 0..n/2, where n is the next power of two).
    /// Bin 0 is the DC amplitude; positive bins are peak amplitudes (a coherent sine of amplitude A
    /// yields a peak bin of about A when Hann is applied to a power-of-two length block).
    /// </summary>
    public static double[] AmplitudeSpectrum(ReadOnlySpan<double> samples, bool useHann = true)
    {
        if (samples.Length == 0) return [];
        int n = NextPowerOfTwo(samples.Length);
        var re = new double[n];
        var im = new double[n];
        double sumW = 0;

        for (int i = 0; i < samples.Length; i++)
        {
            double w = useHann ? 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / n) : 1.0;
            sumW += w;
            re[i] = samples[i] * w;
        }

        if (sumW <= 0) return new double[n / 2 + 1];

        // Bit-reversal permutation.
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double angle = -2.0 * Math.PI / len;
            double wRe = Math.Cos(angle);
            double wIm = Math.Sin(angle);
            int half = len >> 1;
            for (int i = 0; i < n; i += len)
            {
                double curRe = 1.0, curIm = 0.0;
                for (int j = 0; j < half; j++)
                {
                    int a = i + j;
                    int b = a + half;
                    double tRe = re[b] * curRe - im[b] * curIm;
                    double tIm = re[b] * curIm + im[b] * curRe;
                    re[b] = re[a] - tRe;
                    im[b] = im[a] - tIm;
                    re[a] += tRe;
                    im[a] += tIm;
                    double nextRe = curRe * wRe - curIm * wIm;
                    curIm = curRe * wIm + curIm * wRe;
                    curRe = nextRe;
                }
            }
        }

        int bins = n / 2 + 1;
        var result = new double[bins];
        result[0] = Math.Abs(re[0]) / sumW;
        for (int k = 1; k < n / 2; k++)
            result[k] = 2.0 * Math.Sqrt(re[k] * re[k] + im[k] * im[k]) / sumW;
        if (n >= 2) result[n / 2] = Math.Sqrt(re[n / 2] * re[n / 2] + im[n / 2] * im[n / 2]) / sumW;
        return result;
    }
}
