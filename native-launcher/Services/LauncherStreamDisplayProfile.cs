namespace WoWRetailLauncher.Services;

/// <summary>
/// RP6 STREAMING pixels are 1920x1080. Lower-res screen capture is NOT the
/// device display and compact 910x512 is only a separate stress-test viewport.
/// DPI scaling converts these physical output pixels into WPF logical DIPs.
/// This class never probes a device or changes Windows display settings.
/// </summary>
public readonly record struct LauncherStreamDisplayProfile(
    int OutputPixelsWidth,int OutputPixelsHeight,int WindowsScalePercent,
    double LogicalWidthDip,double LogicalHeightDip,
    int SidebarDip,bool StackWorkspaces,double TouchTargetPixels);

public static class LauncherStreamDisplayProfiles
{
    public const int Rp6OutputWidthPixels=1920;
    public const int Rp6OutputHeightPixels=1080;
    public const int CaptureStressWidthDip=910;
    public const int CaptureStressHeightDip=512;

    public static LauncherStreamDisplayProfile ForRp6(int windowsScalePercent)
    {
        if(windowsScalePercent is not (100 or 125 or 150))
            throw new ArgumentOutOfRangeException(nameof(windowsScalePercent));
        var width=(double)Rp6OutputWidthPixels*100/windowsScalePercent;
        var height=(double)Rp6OutputHeightPixels*100/windowsScalePercent;
        var mode=LauncherWorkspaceLayoutPolicy.ForWidth(width);
        return new LauncherStreamDisplayProfile(
            Rp6OutputWidthPixels,Rp6OutputHeightPixels,windowsScalePercent,
            width,height,mode.SidebarDip,mode.StackPanels,
            44.0*windowsScalePercent/100.0);
    }
}
