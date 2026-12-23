using AwAUI;
using AwAUI.Charts;
using AwAUI.UI;

namespace AwScope.Desktop;

/// <summary>
/// Persistent component that builds the live StreamingLineChart. It rebuilds only when the
/// display configuration it reads (grid / crosshair / V-per-div / enabled channels / colors)
/// changes. Each rebuild hands a fresh chart instance to the engine, which invalidates the
/// living chart directly on every sample tick.
/// </summary>
public sealed class LiveChartHost : Component
{
    int _generation;

    protected override Node Build()
    {
        var m = AppServices.Scope;
        var eng = AppServices.Engine;

        var series = eng.ActiveSeries;
        var chart = new StreamingLineChart
        {
            Key = ++_generation,
            Series = series,
            Width = 4000f,
            Height = 330f,
            ShowLegend = true,
            ShowTooltip = true,
            ShowCrosshair = m.ShowCrosshair,
            ShowGridLines = m.ShowGrid,
            YMin = -5.0 * m.VoltsPerDiv,
            YMax = 5.0 * m.VoltsPerDiv,
            YTickCount = 5,
            Padding = new ChartPadding(54f, 14f, 18f, 34f),
            BackgroundColor = Color.Transparent,
            HoveredChanged = eng.SetHovered,
        };
        eng.BindChart(chart);
        return chart;
    }
}
