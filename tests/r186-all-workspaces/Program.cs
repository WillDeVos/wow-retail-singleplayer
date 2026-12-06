using WoWRetailLauncher.Services;
var count=0;
void Check(bool ok,string detail)
{
    if(!ok)throw new InvalidOperationException("R186_NATIVE_FAILED "+detail);
    count++;
}
foreach(var (scale,width,height,expectedMax) in new[]{
    (100,1920d,1080d,518d),(125,1536d,864d,414d),
    (150,1280d,720d,345d)})
{
    var rp6=LauncherStreamDisplayProfiles.ForRp6(scale);
    Check(rp6.OutputPixelsWidth==1920 && rp6.OutputPixelsHeight==1080,
        "RP6 output pixels are not low-res recording "+scale);
    Check(rp6.LogicalWidthDip==width && rp6.LogicalHeightDip==height,
        "genuine RP6 logical viewport "+scale);
    Check(!rp6.StackWorkspaces,"primary 1920px stream is wide "+scale);
    var bounded=LauncherWizardViewportPolicy.MaximumContentHeightDip(width,height);
    Check(double.IsFinite(bounded)&&bounded==expectedMax,
        "localized wizard internal scroll budget "+scale);
    Check(bounded<height-160,"keep action row visible after long localizations "+scale);
    Check(rp6.SidebarDip==190,"wide navigation preserved "+scale);
    Check(rp6.TouchTargetPixels>=44,"physical touch affordance preserved "+scale);
}
var compact=LauncherWizardViewportPolicy.MaximumContentHeightDip(910,512);
Check(double.IsPositiveInfinity(compact),
    "secondary compact viewport keeps previous single-scroller behavior");
Check(double.IsPositiveInfinity(
    LauncherWizardViewportPolicy.MaximumContentHeightDip(1199,1080)),
    "below-1200 WPF layout remains single-scroll");
Check(LauncherWizardViewportPolicy.MaximumContentHeightDip(1200,720)==345,
    "at-1200 boundary switches to bounded wizard viewport");
Check(LauncherWizardViewportPolicy.MinimumWideContentHeightDip==220,
    "keep reachable minimum native panel");
Check(LauncherWizardViewportPolicy.WideContentHeightFraction==.48,
    "responsive content budget unchanged");
Check(LauncherWizardViewportPolicy.MaximumContentHeightDip(1280,200)==220,
    "very-short wide layout minimum safe wizard content");
foreach(var value in new[]{double.NaN,double.PositiveInfinity,
    double.NegativeInfinity,0,-1})
{
    try{_ =LauncherWizardViewportPolicy.MaximumContentHeightDip(value,720);
        Check(false,"invalid width accepted");}
    catch(ArgumentOutOfRangeException){Check(true,"invalid width fail-closed");}
    try{_ =LauncherWizardViewportPolicy.MaximumContentHeightDip(1280,value);
        Check(false,"invalid height accepted");}
    catch(ArgumentOutOfRangeException){Check(true,"invalid height fail-closed");}
}
foreach(var width in new[]{1200d,1280d,1536d,1920d})
{
    var cap=LauncherWizardViewportPolicy.MaximumContentHeightDip(width,720);
    Check(cap==345,"wide logical viewport never overflows at 150% "+width);
}
Check(LauncherWizardViewportPolicy.MaximumContentHeightDip(1280,721)==346,
    "continuous resizing uses new original viewport height");
Console.WriteLine("R186_NATIVE_WIZARD_FULLHD_PASS checks="+count+
    " rp6_pixels=1920x1080 dpi=100,125,150 compact_stress_separate=true"+
    " synthetic_only=true client_io=false provider_writes=false");
