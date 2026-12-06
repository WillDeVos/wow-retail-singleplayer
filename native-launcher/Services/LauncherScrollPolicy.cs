namespace WoWRetailLauncher.Services;

/// <summary>Pure DPI-independent viewport offset policy. No input activation or IO.</summary>
public static class LauncherScrollPolicy
{
    public const double FocusMarginDip=12;
    public static double RevealOffset(double current,double viewportHeight,
        double maximumOffset,double targetTop,double targetHeight)
    {
        if(!double.IsFinite(current)||!double.IsFinite(viewportHeight)
            ||!double.IsFinite(maximumOffset)||!double.IsFinite(targetTop)
            ||!double.IsFinite(targetHeight)
            ||viewportHeight<=1||maximumOffset<0||targetHeight<=0)
            return 0; // invalid geometry never scrolls an unrelated control
        current=Math.Clamp(current,0,maximumOffset);
        if(targetTop<FocusMarginDip)
            return Math.Clamp(current+targetTop-FocusMarginDip,0,maximumOffset);
        if(targetTop+targetHeight>viewportHeight-FocusMarginDip)
            return Math.Clamp(current+targetTop+targetHeight
                -viewportHeight+FocusMarginDip,0,maximumOffset);
        return current;
    }
}
