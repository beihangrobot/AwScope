using AwScope.Core;

namespace AwScope.Core.Tests;

public class WaveformFeaturesTests
{
    [Fact]
    public void Ohlc_Produces32Segments_WithInvariants()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine), count: 2048);
        var segments = WaveformFeatures.BuildOhlc(y, TestSignals.Fs);

        Assert.Equal(32, segments.Count);
        for (int i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            Assert.True(s.High >= Math.Max(s.Open, s.Close) - 1e-12);
            Assert.True(s.Low <= Math.Min(s.Open, s.Close) + 1e-12);
            Assert.True(s.High >= s.Low);
            if (i > 0) Assert.True(s.XMs > segments[i - 1].XMs);
            Assert.False(string.IsNullOrWhiteSpace(s.Label));
        }
    }

    [Fact]
    public void Ohlc_FirstSegment_MatchesManualSlice()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Triangle, frequency: 1500), count: 2048);
        var segments = WaveformFeatures.BuildOhlc(y, TestSignals.Fs);
        var s0 = segments[0];
        var slice = y.Take(64).ToArray();

        Assert.Equal(y[0], s0.Open);
        Assert.Equal(y[63], s0.Close);
        Assert.Equal(slice.Max(), s0.High);
        Assert.Equal(slice.Min(), s0.Low);
        Assert.Equal((0 + 63) / 2.0 * 1000.0 / TestSignals.Fs, s0.XMs, 9);
    }

    [Fact]
    public void XyScatter_UsesSameTimeSamples_AndStride4()
    {
        var ch1 = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine));
        var ch2 = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine), seed: 99);
        var points = WaveformFeatures.BuildXy(ch1, ch2);

        Assert.Equal(512, points.Count);
        Assert.Equal(ch1[0], points[0].X);
        Assert.Equal(ch2[0], points[0].Y);
        Assert.Equal(ch1[2044], points[^1].X);
        Assert.Equal(ch2[2044], points[^1].Y);
        Assert.Equal(ch2[4], points[1].Y);
    }

    [Fact]
    public void XyScatter_RespectsMaxPointBudget()
    {
        var a = Enumerable.Range(0, 100).Select(i => (double)i).ToArray();
        var b = a.Select(v => -v).ToArray();
        var points = WaveformFeatures.BuildXy(a, b, maxPoints: 30);
        Assert.True(points.Count <= 30);
        Assert.Equal(25, points.Count); // stride = ceil(100/30) = 4 => 100/4 = 25 points
    }

    [Fact]
    public void TimeValueScatter_UsesMilliseconds()
    {
        var y = TestSignals.Frame(TestSignals.Clean(WaveformKind.Sine));
        var points = WaveformFeatures.BuildTimeValue(y, TestSignals.Fs);
        Assert.Equal(512, points.Count);
        Assert.Equal(0, points[0].X);
        Assert.Equal(y[0], points[0].Y);
        Assert.Equal(2044 * 1000.0 / TestSignals.Fs, points[^1].X, 9);
    }
}
