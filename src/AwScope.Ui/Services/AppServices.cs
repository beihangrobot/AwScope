using AwAUI.UI;
using AwScope.Core;

namespace AwScope.Desktop;

/// <summary>Application-scoped services (created once, alive for the whole process).</summary>
public static class AppServices
{
    public static ScopeModel Scope { get; } = new();
    public static CaptureStore Store { get; } = new();
    public static AcquisitionEngine Engine { get; } = new(Scope, Store);
    public static LiveChartHost LiveChartHost { get; } = new();
    public static LiveAnalysisHost LiveAnalysisHost { get; } = new();

    public static bool Initialized { get; private set; }

    public static void Initialize(UIClock? clock)
    {
        if (Initialized) return;
        Initialized = true;
        SeedExamples();
        Engine.RefreshIdleBanner();
        Engine.Attach(clock);
    }

    /// <summary>Rebuilds the six seeded example captures (newest first) and makes the first active.</summary>
    public static void SeedExamples()
    {
        var now = DateTimeOffset.Now;
        var list = new List<CaptureRecord>();
        for (int i = 0; i < PresetCatalog.All.Length; i++)
            list.Add(PresetCatalog.CreateExample(PresetCatalog.All[i], now.AddMinutes(-(i + 1) * 4), i));
        Store.ReplaceAll(list);
    }
}
