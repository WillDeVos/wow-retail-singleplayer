using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Render the REAL original WPF window's eight workspaces into 1920x1080 PNGs
/// on an isolated GitHub Windows runner. Strictly synthetic, no owner-local
/// screenshots, credentials, network calls, original client, or provider edits.
/// </summary>
public static class LauncherR194SyntheticScreenshotProbe
{
    private const int WidthPixels=1920;
    private const int HeightPixels=1080;
    public sealed record ImageReceipt(
        string Name, int Width, int Height, long Bytes,
        double LayoutZoom, int DistinctSampledColors, string Sha256);
    public sealed record Report(bool Passed, bool SyntheticOnly,
        bool PhysicalRp6Accepted, int OutputWidth, int OutputHeight,
        string Source, IReadOnlyList<ImageReceipt> Images);

    public static Report Run(string destination)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Synthetic screenshots run only on isolated GitHub Actions.");
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(string.IsNullOrWhiteSpace(temp))
            throw new InvalidOperationException("Hosted runner temporary directory is unavailable.");
        var baseDir=Path.GetFullPath(temp);
        var full=Path.GetFullPath(destination);
        if(!full.StartsWith(baseDir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Screenshot output must remain inside hosted runner temp.");
        if(Directory.Exists(full)||File.Exists(full))
            throw new IOException("Refuse to overwrite any existing screenshot output.");
        Directory.CreateDirectory(full);
        var owner=new MainWindow(skipStartup:true)
        {
            Width=910,Height=512,ShowInTaskbar=false,ShowActivated=false,
            WindowState=WindowState.Normal,Left=-10000,Top=-10000
        };
        var results=new List<ImageReceipt>();
        try
        {
            // These are synthetic inputs only. No private local account,
            // SSH key path, fingerprint, or installed game is ever captured.
            owner.OriginalPath.Text="";
            owner.CopyDestination.Text="";
            owner.ServerHost.Text="server.example.invalid";
            owner.ServerUser.Text="test-only";
            owner.ServerKeyPath.Text="";
            owner.ServerFingerprint.Text="";
            owner.SoapUsername.Text="";
            owner.SoapPassword.Clear();
            owner.PlayerUsername.Text="";
            owner.PlayerPassword.Clear();
            owner.UseRemoteAccounts.IsChecked=false;
            owner.BackupFolder.Text="";
            owner.LocalServerPath.Text="";
            owner.BackupArchive.Text="";
            owner.RestoreDestination.Text="";
            owner.Show();
            owner.UpdateLayout();

            var tabs=owner.MainTabs.Items.OfType<TabItem>().ToArray();
            if(tabs.Length!=8)
                throw new InvalidOperationException("Expected eight original WPF workspaces.");
            for(var i=0;i<tabs.Length;i++)
            {
                owner.MainTabs.SelectedItem=tabs[i];
                var profile=owner.SetRp6ReadableForQa(WidthPixels,HeightPixels,1,true);
                ArrangeRealWindow(owner,profile);
                var title=i switch
                {
                    0=>"01-overview",1=>"02-client",2=>"03-updates",3=>"04-server",
                    4=>"05-console",5=>"06-backups",6=>"07-players",_=>"08-settings"
                };
                results.Add(CaptureOriginalVisual(owner,full,title,profile.LayoutZoom));
            }
            owner.MainTabs.SelectedItem=owner.OverviewTab;
            var desktop=owner.SetRp6ReadableForQa(WidthPixels,HeightPixels,1,false);
            ArrangeRealWindow(owner,desktop);
            results.Add(CaptureOriginalVisual(owner,full,"09-desktop-overview",desktop.LayoutZoom));
        }
        finally { owner.Close(); }

        var passed=results.Count==9
            && results.All(r=>r.Width==WidthPixels&&r.Height==HeightPixels
                && r.Bytes>10000 && r.DistinctSampledColors>=15)
            && results.Take(8).All(r=>Math.Abs(r.LayoutZoom-2)<0.001)
            && Math.Abs(results.Last().LayoutZoom-1)<0.001;
        var report=new Report(passed,true,false,WidthPixels,HeightPixels,
            "original .NET 10/WPF VisualBrush synthetic-only hosted renderer",results);
        File.WriteAllText(Path.Combine(full,"R194-SYNTHETIC-EVIDENCE.json"),
            JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
        return report;
    }

    private static void ArrangeRealWindow(MainWindow owner,
        LauncherRp6ReadabilityPolicy.Result profile)
    {
        var root=owner.WorkbenchRoot;
        root.Width=profile.EffectiveWidthDip;
        root.Height=profile.EffectiveHeightDip;
        root.Measure(new Size(WidthPixels,HeightPixels));
        root.Arrange(new Rect(0,0,WidthPixels,HeightPixels));
        root.UpdateLayout();
    }

    private static ImageReceipt CaptureOriginalVisual(MainWindow owner,
        string directory,string name,double zoom)
    {
        var brush=new VisualBrush(owner.WorkbenchRoot)
        {
            Stretch=Stretch.Fill,
            ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
            ViewportUnits=BrushMappingMode.RelativeToBoundingBox
        };
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Transparent,null,
                new Rect(0,0,WidthPixels,HeightPixels));
            dc.DrawRectangle(brush,null,new Rect(0,0,WidthPixels,HeightPixels));
        }
        var bitmap=new RenderTargetBitmap(
            WidthPixels,HeightPixels,96,96,PixelFormats.Pbgra32);
        bitmap.Render(drawing);

        var path=Path.Combine(directory,name+".png");
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            encoder.Save(stream);

        // A non-blank actual screenshot is required; do not silently create
        // eight technically valid but empty 1920x1080 PNG assets.
        var stride=WidthPixels*4;
        var buffer=new byte[stride*HeightPixels];
        bitmap.CopyPixels(buffer,stride,0);
        var palette=new HashSet<uint>();
        for(var y=0;y<HeightPixels;y+=21)
            for(var x=0;x<WidthPixels;x+=21)
            {
                var j=y*stride+x*4;
                palette.Add(BitConverter.ToUInt32(buffer,j));
            }
        var info=new FileInfo(path);
        var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
            .ToLowerInvariant();
        return new(name,bitmap.PixelWidth,bitmap.PixelHeight,info.Length,
            zoom,palette.Count,hash);
    }
}
