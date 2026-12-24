namespace AwScope.Desktop;

/// <summary>Static option tables shared by the UI and the engine.</summary>
public static class ScopeOptions
{
    public static readonly double[] SampleRates = [50_000, 100_000, 200_000];
    public static readonly string[] SampleRateLabels = ["50 kSps", "100 kSps", "200 kSps"];

    public static readonly double[] VoltsPerDiv = [0.1, 0.2, 0.5, 1.0, 2.0, 5.0];
    public static readonly string[] VoltsPerDivLabels = ["0.1 V/div", "0.2 V/div", "0.5 V/div", "1.0 V/div", "2.0 V/div", "5.0 V/div"];

    public static readonly int[] RefreshRates = [30, 60];
    public static readonly string[] RefreshLabels = ["30 Hz（流畅）", "60 Hz（高刷）"];

    public const int CaptureLength = 2048;
    public const int PreTriggerSamples = 512;
    public const int HistoryLimit = 100;

    public const int WindowPointsMin = 100;
    public const int WindowPointsMax = 100_000;
    public const int WindowPointsDefault = 1000;
    public const int MaxFftSamples = 32_768;

    public const int RingCapacity = WindowPointsMax;
    public const int HistoryCapacity = 131_072;

    public static int NearestIndex(double[] options, double value)
    {
        int best = 0;
        double bestDelta = double.MaxValue;
        for (int i = 0; i < options.Length; i++)
        {
            double d = Math.Abs(options[i] - value);
            if (d < bestDelta)
            {
                bestDelta = d;
                best = i;
            }
        }
        return best;
    }
}
