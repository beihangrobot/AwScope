namespace AwScope.Core;

/// <summary>
/// Pure analysis of a captured sample block: domain metrics, zero-crossing frequency,
/// Hann-windowed harmonic projection, THD/SNR estimates and a power breakdown.
/// </summary>
public static class SignalAnalyzer
{
    const double TwoPi = Math.PI * 2.0;

    public static SignalAnalysis Analyze(double[] ch1, double[] ch2, double sampleRateHz)
    {
        ArgumentNullException.ThrowIfNull(ch1);
        ArgumentNullException.ThrowIfNull(ch2);
        return new SignalAnalysis
        {
            Ch1 = AnalyzeChannel(ch1, sampleRateHz),
            Ch2 = AnalyzeChannel(ch2, sampleRateHz),
            SampleRateHz = sampleRateHz,
            SampleCount = Math.Max(ch1.Length, ch2.Length),
        };
    }

    public static ChannelAnalysis AnalyzeChannel(ReadOnlySpan<double> y, double sampleRateHz)
    {
        if (y.Length < 8 || !(sampleRateHz > 0) || !double.IsFinite(sampleRateHz))
            return new ChannelAnalysis { Metrics = SignalMetrics.Empty, Energy = new EnergyBreakdown() };

        int n = y.Length;
        double min = double.PositiveInfinity, max = double.NegativeInfinity, sum = 0, sumSq = 0;
        for (int i = 0; i < n; i++)
        {
            double v = y[i];
            if (!double.IsFinite(v)) continue;
            if (v < min) min = v;
            if (v > max) max = v;
            sum += v;
            sumSq += v * v;
        }
        if (!double.IsFinite(min)) min = max = 0;
        double mean = sum / n;
        double vrms = Math.Sqrt(Math.Max(0, sumSq / n));
        double acPower = Math.Max(0, sumSq / n - mean * mean);

        var (frequency, duty, valid) = MeasureFrequency(y, mean, min, max, sampleRateHz);

        var harmonics = new double[ChannelAnalysis.HarmonicCount];
        double thd = double.NaN;
        double snr = double.NaN;
        bool harmonicsValid = false;

        if (valid)
        {
            ComputeHarmonics(y, mean, sampleRateHz, frequency, harmonics);
            harmonicsValid = true;
            double h1 = harmonics[0];
            if (h1 > 1e-12)
            {
                double harmonicSq = 0;
                for (int k = 1; k < harmonics.Length; k++) harmonicSq += harmonics[k] * harmonics[k];
                thd = Math.Sqrt(harmonicSq) / h1 * 100.0;

                double pSignal = 0;
                for (int k = 0; k < harmonics.Length; k++) pSignal += harmonics[k] * harmonics[k] * 0.5;
                double pNoise = Math.Max(0, acPower - pSignal);
                double epsilon = Math.Max(1e-15, acPower * 1e-7);
                if (pNoise <= epsilon || pSignal <= 1e-15)
                    snr = 60.0;
                else
                    snr = Math.Clamp(10.0 * Math.Log10(pSignal / pNoise), -20.0, 60.0);
            }
        }

        double pDc = mean * mean;
        double pFund = harmonicsValid ? harmonics[0] * harmonics[0] * 0.5 : 0.0;
        double pHarm = 0.0;
        if (harmonicsValid)
            for (int k = 1; k < harmonics.Length; k++) pHarm += harmonics[k] * harmonics[k] * 0.5;
        double pNoisePart = Math.Max(0.0, acPower - pFund - pHarm);
        double total = pDc + pFund + pHarm + pNoisePart;
        EnergyBreakdown energy;
        if (total <= 1e-20 || !double.IsFinite(total))
        {
            energy = new EnergyBreakdown();
        }
        else
        {
            energy = new EnergyBreakdown
            {
                DcPercent = pDc / total * 100.0,
                FundamentalPercent = pFund / total * 100.0,
                HarmonicPercent = pHarm / total * 100.0,
                NoisePercent = pNoisePart / total * 100.0,
                HasData = true,
            };
        }

        var metrics = new SignalMetrics
        {
            Vmax = max,
            Vmin = min,
            Vpp = max - min,
            Vavg = mean,
            Vrms = vrms,
            FrequencyHz = valid ? frequency : double.NaN,
            PeriodMs = valid ? 1000.0 / frequency : double.NaN,
            DutyPercent = valid ? duty : double.NaN,
            ThdPercent = thd,
            SnrDb = snr,
        };

        return new ChannelAnalysis
        {
            Metrics = metrics,
            Harmonics = harmonics,
            HarmonicsValid = harmonicsValid,
            Energy = energy,
        };
    }

    /// <summary>Hysteretic rising-edge crossing measurement with linear interpolation.</summary>
    static (double FrequencyHz, double DutyPercent, bool Valid) MeasureFrequency(
        ReadOnlySpan<double> y, double mean, double min, double max, double sampleRateHz)
    {
        double range = max - min;
        if (!(range > 1e-12)) return (double.NaN, double.NaN, false);

        // 10% of the peak-to-peak range keeps additive noise from producing a burst
        // of extra crossings right after a real crossing (which would ruin the period).
        double hysteresis = range * 0.10;
        double lower = mean - hysteresis;
        double upper = mean + hysteresis;
        bool armed = y[0] < lower;
        var crossings = new List<double>();

        for (int i = 1; i < y.Length; i++)
        {
            double prev = y[i - 1];
            double cur = y[i];
            if (!armed)
            {
                if (cur < lower) armed = true;
                continue;
            }
            // Schmitt trigger: arm below the lower threshold, trigger only above the
            // upper threshold. This rejects noise spikes on the falling slope.
            if (cur < upper) continue;

            double denom = cur - prev;
            double frac = denom > 1e-15 ? (upper - prev) / denom : 1.0;
            frac = Math.Clamp(frac, 0.0, 1.0);
            crossings.Add(i - 1 + frac);
            armed = false;
        }

        if (crossings.Count < 3) return (double.NaN, double.NaN, false);

        var periods = new List<double>(crossings.Count - 1);
        for (int i = 1; i < crossings.Count; i++)
        {
            double p = crossings[i] - crossings[i - 1];
            if (p > 0) periods.Add(p);
        }
        if (periods.Count == 0) return (double.NaN, double.NaN, false);
        periods.Sort();
        double median = periods[periods.Count / 2];
        if (!(median > 0)) return (double.NaN, double.NaN, false);

        double periodSum = 0;
        int kept = 0;
        for (int i = 0; i < periods.Count; i++)
        {
            double p = periods[i];
            if (p >= median * 0.5 && p <= median * 2.0)
            {
                periodSum += p;
                kept++;
            }
        }
        if (kept == 0) return (double.NaN, double.NaN, false);
        double avgPeriod = periodSum / kept;
        double meanPeriods = avgPeriod;

        // Reject irregular crossing trains (e.g. pure noise).
        double variance = 0;
        int used = 0;
        for (int i = 0; i < periods.Count; i++)
        {
            double p = periods[i];
            if (p >= median * 0.5 && p <= median * 2.0)
            {
                double d = p - meanPeriods;
                variance += d * d;
                used++;
            }
        }
        double cv = used > 1 ? Math.Sqrt(variance / used) / meanPeriods : 0.0;
        if (cv > 0.25) return (double.NaN, double.NaN, false);

        double frequency = sampleRateHz / avgPeriod;
        if (!(frequency > 0) || frequency >= sampleRateHz * 0.5)
            return (double.NaN, double.NaN, false);

        double first = crossings[0];
        double last = crossings[^1];
        if (!(last > first)) return (double.NaN, double.NaN, false);
        int start = (int)Math.Ceiling(first);
        int end = (int)Math.Floor(last);
        int above = 0, total = 0;
        for (int i = Math.Max(0, start); i < Math.Min(y.Length, end); i++)
        {
            total++;
            if (y[i] >= mean) above++;
        }
        double duty = total > 0 ? 100.0 * above / total : double.NaN;
        return (frequency, duty, true);
    }

    /// <summary>
    /// Windowed DFT projection at exact harmonic frequencies k*f1 (not limited to FFT bins).
    /// Returns peak amplitudes in volts.
    /// </summary>
    static void ComputeHarmonics(ReadOnlySpan<double> y, double mean, double sampleRateHz, double fundamentalHz,
        double[] amplitudes)
    {
        int n = y.Length;
        var weighted = new double[n];
        double sumW = 0;
        for (int i = 0; i < n; i++)
        {
            double w = 0.5 - 0.5 * Math.Cos(TwoPi * i / n);
            sumW += w;
            weighted[i] = (y[i] - mean) * w;
        }
        if (sumW <= 0) return;

        double nyquist = sampleRateHz * 0.5;
        for (int k = 1; k <= amplitudes.Length; k++)
        {
            double fk = fundamentalHz * k;
            amplitudes[k - 1] = fk >= nyquist * 0.98 ? 0.0 : Project(weighted, sampleRateHz, fk, sumW);
        }
    }

    static double Project(double[] weighted, double sampleRateHz, double frequencyHz, double sumW)
    {
        double step = TwoPi * frequencyHz / sampleRateHz;
        double re = 0, im = 0;
        for (int i = 0; i < weighted.Length; i++)
        {
            double angle = step * i;
            double s = weighted[i];
            re += s * Math.Cos(angle);
            im -= s * Math.Sin(angle);
        }
        return 2.0 * Math.Sqrt(re * re + im * im) / sumW;
    }
}
