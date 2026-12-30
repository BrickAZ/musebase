namespace Musebase.Windows.Services;

internal static class PanelGeometry
{
    internal const double WideAspect = 560d / 234;
    internal const double MinWide = 440, MaxWide = 960;
    internal const double MinSquare = 260, MaxSquare = 600;

    // WM_SIZING supplies physical pixels. Preserve the opposite edge, including
    // when the user pulls the top-left corner or a monitor has fractional DPI.
    internal static (int Left, int Top, int Right, int Bottom) Resize(
        int left, int top, int right, int bottom, int edge, bool wide, double scale)
    {
        double ratio = wide ? WideAspect : 1;
        double width = edge is 3 or 6 ? (bottom - top) * ratio : right - left;
        int w = (int)Math.Round(Math.Clamp(width, (wide ? MinWide : MinSquare) * scale,
            (wide ? MaxWide : MaxSquare) * scale));
        int h = (int)Math.Round(w / ratio);
        if (edge is 1 or 4 or 7) left = right - w;
        else right = left + w;
        if (edge is 3 or 4 or 5) top = bottom - h;
        else bottom = top + h;
        return (left, top, right, bottom);
    }

    internal static string TimeLabel(TimeSpan value) =>
        value.TotalHours >= 1 ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}"
                              : $"{value.Minutes}:{value.Seconds:00}";

    internal static long? SeekTicks(double fraction, TimeSpan end, TimeSpan min, TimeSpan max)
    {
        if (!double.IsFinite(fraction) || end <= TimeSpan.Zero) return null;
        long from = Math.Max(0, min.Ticks);
        long to = max > TimeSpan.Zero ? Math.Min(max.Ticks, end.Ticks) : end.Ticks;
        if (from >= to) return null;
        return Math.Clamp((long)Math.Round(Math.Clamp(fraction, 0, 1) * end.Ticks), from, to);
    }
}
