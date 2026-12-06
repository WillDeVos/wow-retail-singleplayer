using WoWRetailLauncher.Services;
var count=0;
void Check(bool ok,string detail)
{
    if(!ok)throw new InvalidOperationException("R185_NATIVE_FULLHD_FAILED: "+detail);
    count++;
}
Check(LauncherStreamDisplayProfiles.Rp6OutputWidthPixels==1920,
    "RP6 output pixels width must be real full HD, not capture size");
Check(LauncherStreamDisplayProfiles.Rp6OutputHeightPixels==1080,
    "RP6 output pixels height must be real full HD, not capture size");
Check(LauncherStreamDisplayProfiles.CaptureStressWidthDip==910
    && LauncherStreamDisplayProfiles.CaptureStressHeightDip==512,
    "secondary capture stress dimensions remain separately named");
foreach(var (scale,width,height,touchPx) in new[]{
    (100,1920d,1080d,44d),(125,1536d,864d,55d),(150,1280d,720d,66d)})
{
    var p=LauncherStreamDisplayProfiles.ForRp6(scale);
    Check(p.OutputPixelsWidth==1920 && p.OutputPixelsHeight==1080,
        "RP6 output pixels must not be changed by Windows scaling "+scale);
    Check(p.WindowsScalePercent==scale,"retains source scale "+scale);
    Check(p.LogicalWidthDip==width,"exact original WPF width DIP "+scale);
    Check(p.LogicalHeightDip==height,"exact original WPF height DIP "+scale);
    Check(p.TouchTargetPixels==touchPx,"44 DIP touch pixel equivalent "+scale);
    Check(!p.StackWorkspaces,"primary RP6 layouts must use wide source geometry "+scale);
    Check(p.SidebarDip==190,"primary RP6 sidebar remains readable "+scale);
    var layout=LauncherWorkspaceLayoutPolicy.ForWidth(width);
    Check(layout.SidebarDip==p.SidebarDip && !layout.StackPanels,
        "original production layout matches full-HD profile "+scale);
    Check(width>=LauncherWorkspaceLayoutPolicy.MinimumWidthDip
          && height>=LauncherWorkspaceLayoutPolicy.MinimumHeightDip,
          "logical RP6 profile fits minimum launcher surface "+scale);
}
foreach(var scale in new[]{0,99,110,151,200,-10})
{
    try{_ =LauncherStreamDisplayProfiles.ForRp6(scale);
        Check(false,"unsupported scaling accepted "+scale);}
    catch(ArgumentOutOfRangeException){Check(true,"unsupported scaling rejected "+scale);}
}
var compact=LauncherWorkspaceLayoutPolicy.ForWidth(910);
Check(compact.StackPanels && compact.SidebarDip==162,
    "910 dip is compact stress only");
Check(LauncherScrollPolicy.RevealOffset(0,512,1000,700,44)>0,
    "compact stress scroll is not disabled");
Check(LauncherScrollPolicy.RevealOffset(0,1080,0,500,44)==0,
    "full-HD visible control must not artificially scroll");
Console.WriteLine("R185_RP6_FULLHD_PROFILE_PASS checks="+count+
    " rp6_pixels=1920x1080 scales=100,125,150 source_only=true");
