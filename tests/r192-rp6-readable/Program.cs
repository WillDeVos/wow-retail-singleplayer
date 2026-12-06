using WoWRetailLauncher.Services;
var count=0;
void Check(bool valid,string reason)
{
    if(!valid)throw new InvalidOperationException("R192 physical viewport source: "+reason);
    count++;
}
void Close(double a,double b,string reason)
    =>Check(Math.Abs(a-b)<0.001,reason+" actual="+a+" expected="+b);
var profiles=new[]{
    (Percent:100, Width:1920d, Height:1080d, Dpi:1.0, Layout:2d),
    (Percent:125, Width:1536d, Height:864d, Dpi:1.25, Layout:1.6),
    (Percent:150, Width:1280d, Height:720d, Dpi:1.5, Layout:4d/3d)
};
foreach(var p in profiles)
{
    var readable=LauncherRp6ReadabilityPolicy.ForViewport(
        p.Width,p.Height,p.Dpi,true);
    Close(readable.LayoutZoom,p.Layout,"DPI-aware WPF zoom "+p.Percent);
    Close(readable.PhysicalZoom,2,"200 percent physical zoom "+p.Percent);
    Close(readable.EffectiveWidthDip,960,"same 960 DIP virtual width "+p.Percent);
    Close(readable.EffectiveHeightDip,540,"same 540 DIP virtual height "+p.Percent);
    Check(readable.StackWorkspaces,"all six original two-column workspaces stack "+p.Percent);
    Close(readable.MinimumButtonPixels,88,"original 44-DIP buttons become 88 pixels "+p.Percent);
    Close(readable.TypicalBodyPixels,26,"body text 13-DIP becomes 26 pixels "+p.Percent);
    var desktop=LauncherRp6ReadabilityPolicy.ForViewport(p.Width,p.Height,p.Dpi,false);
    Close(desktop.LayoutZoom,1,"desktop layout never transformed "+p.Percent);
    Close(desktop.EffectiveWidthDip,p.Width,"desktop original width "+p.Percent);
    Check(!desktop.StackWorkspaces,"desktop full-HD original layout preserved "+p.Percent);
}
var capture=LauncherRp6ReadabilityPolicy.ForViewport(910,512,1,true);
Close(capture.LayoutZoom,1,"910x512 secondary viewport does not enlarge beyond fit");
Close(capture.EffectiveWidthDip,910,"910x512 secondary viewport width");
Close(capture.EffectiveHeightDip,512,"910x512 secondary viewport height");
Check(capture.StackWorkspaces,"910x512 keeps compact scrolling");
var normal=LauncherRp6ReadabilityPolicy.ForViewport(1640,960,1,true);
Check(normal.PhysicalZoom>1.7 && normal.PhysicalZoom<2,
    "desktop window has useful responsive zoom without clipping");
Check(normal.EffectiveWidthDip>=909 && normal.EffectiveHeightDip>=511,
    "responsive viewport keeps bounded compact work area");
var before=LauncherRp6ReadabilityPolicy.ForViewport(1920,1080,1,true);
var after=LauncherRp6ReadabilityPolicy.ForViewport(1920,1080,1,false);
Close(before.LayoutZoom,2,"RP6 preference enabled");
Close(after.LayoutZoom,1,"desktop size restores");
foreach(var bad in new []{
    (0d,1080d,1d), (1920d,0d,1d), (1920d,1080d,0d),
    (double.NaN,1080d,1d), (1920d,double.PositiveInfinity,1d),
    (1920d,1080d,double.NaN)
})
{
    try{_ = LauncherRp6ReadabilityPolicy.ForViewport(bad.Item1,bad.Item2,bad.Item3,true);
        throw new Exception("Invalid DPI/size accepted");}
    catch(ArgumentOutOfRangeException){count++;}
}
// Preference-write failures remain recoverable and never leak exception details.
Check(LauncherPreferencePersistence.TrySave(()=>{},out var savedMessage)
    && savedMessage=="","Successful preference write");
foreach(var failure in new Exception[]{
    new IOException("synthetic path secret"),
    new UnauthorizedAccessException("synthetic denied path"),
    new System.Security.SecurityException("synthetic security path")
})
{
    var handled=LauncherPreferencePersistence.TrySave(
        ()=>throw failure,out var failureMessage);
    Check(!handled,"Expected local write failure is handled");
    Check(failureMessage==LauncherPreferencePersistence.SaveFailureMessage,
        "Failure text is fixed and does not expose path/exception details");
}
Console.WriteLine("R192_ORIGINAL_PHYSICAL_RP6_200_PERCENT_SOURCE_PASS assertions="+count);
