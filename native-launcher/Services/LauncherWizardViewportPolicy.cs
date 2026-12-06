namespace WoWRetailLauncher.Services;

/// <summary>
/// Prevent long localized warnings from pushing the native server wizard's
/// Back/Continue actions below the primary RP6 1920x1080 stream viewport.
/// Preserve existing single-scroller compact behavior at below 1200 DIPs.
/// Pure DPI-independent source; no client/provider/SSH operations.
/// </summary>
public static class LauncherWizardViewportPolicy
{
    public const double WideLayoutThresholdDip=1200;
    public const double WideContentHeightFraction=0.8;
    public const double ReservedHeaderAndActionSpaceDip=346;
    public const double MinimumWideContentHeightDip=220;

    public static double MaximumContentHeightDip(double widthDip,double heightDip)
    {
        if(!double.IsFinite(widthDip)||!double.IsFinite(heightDip)
            ||widthDip<=0||heightDip<=0)
            throw new ArgumentOutOfRangeException(nameof(widthDip));
        return widthDip<WideLayoutThresholdDip
            ?double.PositiveInfinity
            :Math.Max(MinimumWideContentHeightDip,
                Math.Floor(heightDip*WideContentHeightFraction
                    -ReservedHeaderAndActionSpaceDip));
    }
}
