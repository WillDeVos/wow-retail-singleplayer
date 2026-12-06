namespace WoWRetailLauncher.Services;

/// <summary>
/// RP6 has a physically small 5.5-inch display but a 1920x1080 stream.
/// A DPI-correct *physical* zoom makes every existing WPF control readable,
/// rather than claiming that a 44-DIP control is finger-sized on 400 PPI.
/// Does not change the stream, Windows DPI, monitor, or provider settings.
/// </summary>
public static class LauncherRp6ReadabilityPolicy
{
    public const int PhysicalOutputWidth = 1920;
    public const int PhysicalOutputHeight = 1080;
    public const double IdealPhysicalZoom = 2.0;
    public const double MinimumWorkAreaWidth = 910;
    public const double MinimumWorkAreaHeight = 512;

    public readonly record struct Result(
        double LayoutZoom,
        double PhysicalZoom,
        double EffectiveWidthDip,
        double EffectiveHeightDip,
        bool StackWorkspaces,
        double MinimumButtonPixels,
        double TypicalBodyPixels);

    public static Result ForViewport(
        double viewportWidthDip, double viewportHeightDip,
        double dpiScale, bool rp6Readable)
    {
        if (!double.IsFinite(viewportWidthDip) || viewportWidthDip <= 0 ||
            !double.IsFinite(viewportHeightDip) || viewportHeightDip <= 0 ||
            !double.IsFinite(dpiScale) || dpiScale <= 0 || dpiScale > 4)
            throw new ArgumentOutOfRangeException(nameof(viewportWidthDip));

        // Original desktop remains completely unscaled.
        if (!rp6Readable)
        {
            var desktopLayout = LauncherWorkspaceLayoutPolicy.ForWidth(viewportWidthDip);
            return new(1, dpiScale, viewportWidthDip, viewportHeightDip,
                desktopLayout.StackPanels, 44 * dpiScale, 13 * dpiScale);
        }

        // Limit zoom by BOTH axes. Even a small window stays navigable and
        // does not become an oversized, clipped UI. WPF DPI is converted
        // to physical pixels exactly once, avoiding double scaling.
        var physicalWidth = viewportWidthDip * dpiScale;
        var physicalHeight = viewportHeightDip * dpiScale;
        var fit = Math.Min(physicalWidth / MinimumWorkAreaWidth,
            physicalHeight / MinimumWorkAreaHeight);
        var physicalZoom = Math.Clamp(fit, 1, IdealPhysicalZoom);
        var layoutZoom = physicalZoom / dpiScale;
        var logicalWidth = viewportWidthDip / layoutZoom;
        var logicalHeight = viewportHeightDip / layoutZoom;
        var layout = LauncherWorkspaceLayoutPolicy.ForWidth(logicalWidth);

        return new(layoutZoom, physicalZoom, logicalWidth, logicalHeight,
            layout.StackPanels, 44 * physicalZoom, 13 * physicalZoom);
    }
}
