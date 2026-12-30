using Musebase.Windows.Services;
using Xunit;

namespace Musebase.Core.Tests;

public class PanelGeometryTests
{
    [Theory]
    [InlineData(1, 150, 100, 710, 334)]
    [InlineData(2, 150, 100, 710, 334)]
    [InlineData(3, 150, 100, 710, 334)]
    [InlineData(4, 150, 100, 710, 334)]
    [InlineData(5, 150, 100, 710, 334)]
    [InlineData(6, 150, 100, 710, 334)]
    [InlineData(7, 150, 100, 710, 334)]
    [InlineData(8, 150, 100, 710, 334)]
    public void DragKeepsOppositeEdgesFixed(int edge, int left, int top, int right, int bottom)
    {
        if (edge is 3 or 6) right += 70;
        else if (edge is 4 or 5) top += 20;
        else bottom += 50;
        Assert.Equal((150, 100, 710, 334), PanelGeometry.Resize(left, top, right, bottom, edge, true, 1));
    }

    [Fact]
    public void SquareAndWideBoundsScaleWithDpi()
    {
        Assert.Equal((-450, 10, 0, 460), PanelGeometry.Resize(-450, 10, 0, 280, 1, false, 1.5));
        Assert.Equal((0, 0, 390, 390), PanelGeometry.Resize(0, 0, 10, 50, 8, false, 1.5));
        Assert.Equal((0, 0, 840, 351), PanelGeometry.Resize(0, 0, 840, 100, 2, true, 1.5));
        Assert.Equal((0, 0, 1440, 602), PanelGeometry.Resize(0, 0, 2000, 100, 2, true, 1.5));
        Assert.Equal((0, 0, 550, 230), PanelGeometry.Resize(0, 0, 100, 100, 6, true, 1.25));
    }

    [Fact]
    public void SeekUsesWindowsTicksAndRealSeekLimits()
    {
        var end = TimeSpan.FromSeconds(186);
        var min = TimeSpan.FromSeconds(12);
        var max = TimeSpan.FromSeconds(170);
        Assert.Equal(TimeSpan.FromSeconds(93).Ticks, PanelGeometry.SeekTicks(.5, end, min, max));
        Assert.Equal(min.Ticks, PanelGeometry.SeekTicks(-1, end, min, max));
        Assert.Equal(max.Ticks, PanelGeometry.SeekTicks(1.2, end, min, max));
        Assert.Equal(end.Ticks, PanelGeometry.SeekTicks(1, end, default, default));
        Assert.Null(PanelGeometry.SeekTicks(0, default, default, default));
        Assert.Null(PanelGeometry.SeekTicks(.5, end, max, min));
        Assert.Null(PanelGeometry.SeekTicks(double.NaN, end, min, max));
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(73, "1:13")]
    [InlineData(186, "3:06")]
    [InlineData(3605, "1:00:05")]
    [InlineData(90000, "25:00:00")]
    public void ClockLabels(int seconds, string text) =>
        Assert.Equal(text, PanelGeometry.TimeLabel(TimeSpan.FromSeconds(seconds)));
}
