namespace WoWRetailLauncher.Services;

/// <summary>Original WPF synthetic resize path: primary RP6 output stays
/// 1920x1080 physical pixels. No stream/provider/device access.</summary>
public static class LauncherR187ResizePolicy
{
    public readonly record struct Profile(int ScalePercent,double WidthDip,double HeightDip);
    public static readonly Profile[] Primary =
    {
        new(100,1920,1080),new(125,1536,864),new(150,1280,720)
    };
    public static readonly Profile SecondaryCompact=new(0,910,512);
    public static double Cap(Profile p)=>
        LauncherWizardViewportPolicy.MaximumContentHeightDip(p.WidthDip,p.HeightDip);
    public static bool Valid(Profile p)=>
        double.IsFinite(p.WidthDip)&&double.IsFinite(p.HeightDip)
        &&p.WidthDip>=910&&p.HeightDip>=512;
}
