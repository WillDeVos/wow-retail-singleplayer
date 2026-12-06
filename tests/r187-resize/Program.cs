using WoWRetailLauncher.Services;
var n=0;
void Check(bool v,string m){if(!v)throw new Exception("R187_FAIL "+m);n++;}
var p=LauncherR187ResizePolicy.Primary;
Check(p.Length==3,"three RP6 scales");
for(int i=0;i<3;i++)
{
    Check(LauncherR187ResizePolicy.Valid(p[i]),"valid fullhd");
    Check(p[i].WidthDip*(p[i].ScalePercent/100d)==1920,"1920 physical px");
    Check(p[i].HeightDip*(p[i].ScalePercent/100d)==1080,"1080 physical px");
    Check(double.IsFinite(LauncherR187ResizePolicy.Cap(p[i])),"bounded wizard");
    Check(LauncherR187ResizePolicy.Cap(p[i])<=p[i].HeightDip-200,"actions");
    for(int j=0;j<3;j++)
    {
        Check(LauncherR187ResizePolicy.Valid(p[j]),"roundtrip destination");
        Check(LauncherR187ResizePolicy.Cap(p[j])==new[]{518d,345d,230d}[j],
            "reversible resize budget");
    }
}
Check(double.IsPositiveInfinity(LauncherR187ResizePolicy.Cap(
    LauncherR187ResizePolicy.SecondaryCompact)),"secondary only compact");
foreach(var w in new[]{double.NaN,double.PositiveInfinity,-1d,0d,909d})
    Check(!LauncherR187ResizePolicy.Valid(new(100,w,1080)),"invalid width");
foreach(var h in new[]{double.NaN,double.PositiveInfinity,-1d,0d,511d})
    Check(!LauncherR187ResizePolicy.Valid(new(100,1920,h)),"invalid height");
Check(LauncherR187ResizePolicy.Valid(new(150,1280,720)),"150pct");
Console.WriteLine("R187_NATIVE_RESIZE_PASS checks="+n+
    " rp6_pixels=1920x1080 primary=100,125,150 compact=secondary_only");
