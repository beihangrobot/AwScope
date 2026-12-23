using AwScope.Core;

namespace AwScope.Core.Tests;

public class EdgeTriggerDetectorTests
{
    [Fact]
    public void RisingEdge_TriggersOnFirstSampleAtOrAboveLevel()
    {
        var detector = new EdgeTriggerDetector(rising: true, levelV: 0.5, hysteresisV: 0.1);
        detector.ResetWith(0.0);
        Assert.False(detector.Feed(0.2));
        Assert.False(detector.Feed(0.4));
        Assert.True(detector.Feed(0.55));
    }

    [Fact]
    public void RisingEdge_RequiresRearmBelowHysteresis()
    {
        var detector = new EdgeTriggerDetector(rising: true, levelV: 0.5, hysteresisV: 0.1);
        detector.ResetWith(0.0);
        Assert.True(detector.Feed(0.6));
        Assert.False(detector.Feed(0.7));
        Assert.False(detector.Feed(0.45)); // not below 0.4 yet
        Assert.False(detector.Feed(0.3));  // rearms
        Assert.False(detector.Feed(0.45));
        Assert.True(detector.Feed(0.5));
    }

    [Fact]
    public void FallingEdge_TriggersOnFirstSampleAtOrBelowLevel()
    {
        var detector = new EdgeTriggerDetector(rising: false, levelV: 0.5, hysteresisV: 0.1);
        detector.ResetWith(1.0);
        Assert.False(detector.Feed(0.8));
        Assert.False(detector.Feed(0.6));
        Assert.True(detector.Feed(0.45));
    }

    [Fact]
    public void NeverTriggers_WhenSignalStaysOnOneSide()
    {
        var detector = new EdgeTriggerDetector(rising: true, levelV: 0.5, hysteresisV: 0.1);
        detector.ResetWith(0.0);
        for (int i = 0; i < 100; i++)
            Assert.False(detector.Feed(0.1));
    }

    [Fact]
    public void ArmState_WhenInitiallyAboveLevel_DoesNotTriggerUntilRearmed()
    {
        var detector = new EdgeTriggerDetector(rising: true, levelV: 0.5, hysteresisV: 0.1);
        detector.ResetWith(1.0);
        Assert.False(detector.Feed(0.9));
        Assert.False(detector.Feed(0.7));
        Assert.False(detector.Feed(0.3)); // rearm
        Assert.True(detector.Feed(0.5));
    }

    [Fact]
    public void Detector_FindsCosistentIndex_InGeneratedSine()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine), count: 4096);
        var detector = new EdgeTriggerDetector(true, 0.0, 0.05);
        detector.ResetWith(y[0]);
        int found = -1;
        for (int i = 1; i < y.Length; i++)
            if (detector.Feed(y[i])) { found = i; break; }
        Assert.True(found > 0);
        Assert.True(y[found] >= 0.0);
        Assert.True(y[found - 1] < 0.0);
    }
}
