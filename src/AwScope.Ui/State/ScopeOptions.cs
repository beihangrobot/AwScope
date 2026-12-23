namespace AwScope.Desktop;

/// <summary>Static option tables shared by the UI and the engine.</summary>
public static class ScopeOptions
{
    public static readonly double[] SampleRates = [50_000, 100_000, 200_000];
    public static readonly string[] SampleRateLabels = ["50 kSps", "100 kSps", "200 kSps"];

    public static readonly double[] TimePerDivMs = [0.1, 0.2, 0.5, 1.0, 2.0, 5.0];
    public static readonly string[] TimePerDivLabels = ["0.1 ms/div", "0.2 ms/div", "0.5 ms/div", "1.0 ms/div", "2.0 ms/div", "5.0 ms/div"];

    public static readonly double[] VoltsPerDiv = [0.1, 0.2, 0.5, 1.0, 2.0, 5.0];
    public static readonly string[] VoltsPerDivLabels = ["0.1 V/div", "0.2 V/div", "0.5 V/div", "1.0 V/div", "2.0 V/div", "5.0 V/div"];

    public static readonly int[] RefreshRates = [30, 60];
    public static readonly string[] RefreshLabels = ["30 Hz（流畅）", "60 Hz（高刷）"];

    public const int CaptureLength = 2048;
    public const int PreTriggerSamples = 512;
    public const int HistoryLimit = 100;

    public const int RingCapacity = 10_000;
    public const int HistoryCapacity = 16_384;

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
