using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WoWRetailLauncher.Services;

/// <summary>
/// R195: create a real independent HWND presentation surface whose pixel
/// dimensions do not inherit GitHub runner's monitor-limited WPF Window.
/// Reparent the original unmodified WorkbenchRoot, not a reconstruction.
/// Strictly hosted, no live stream/client/server/account/provider access.
/// </summary>
public static class LauncherR195OffscreenWpfProbe
{
    private const int TargetWidth=1920;
    private const int TargetHeight=1080;
    private const int PopupStyle=unchecked((int)0x80000000); // WS_POPUP, no chrome
    private const int ToolWindowStyle=0x00000080; // WS_EX_TOOLWINDOW
    private static readonly string[] Names={
        "01-overview","02-client","03-updates","04-server",
        "05-console","06-backups","07-players","08-settings",
        "09-desktop-overview"
    };
    public sealed record ImageReceipt(
        string Name, int Width, int Height, long Bytes,
        double LayoutZoom, double RootRenderWidthDip, double RootRenderHeightDip,
        double RootDesiredWidth, double RootDesiredHeight,
        int DistinctSampledColors,int CoverageSamplesChecked,string Sha256);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool RealOriginalWpf,bool DedicatedHwndSource,
        int TargetWidth,int TargetHeight,int ImagesExpected,string SourceCommit,
        string RenderingMethod,IReadOnlyList<ImageReceipt> Images);

    public static Report Run(string destination)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("R195 is restricted to isolated hosted Windows Actions.");
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(string.IsNullOrWhiteSpace(temp))
            throw new InvalidOperationException("Runner temp unavailable.");
        var baseDir=Path.GetFullPath(temp);
        var full=Path.GetFullPath(destination);
        if(!full.StartsWith(baseDir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)
            || Directory.Exists(full) || File.Exists(full))
            throw new InvalidOperationException("Refusing non-temp or existing screenshot destination.");
        Directory.CreateDirectory(full);
        var owner=new MainWindow(skipStartup:true)
        {
            ShowInTaskbar=false,ShowActivated=false,
            WindowState=WindowState.Normal
        };
        // This Window is intentionally NEVER shown: its own MinWidth/monitor
        // clamps are irrelevant to the independently sized WPF presentation
        // surface. Original WPF visual is created by InitializeComponent.
        var root=owner.WorkbenchRoot;
        if(!ReferenceEquals(owner.Content,root))
            throw new InvalidOperationException("Original WPF root ownership mismatch.");
        var result=new List<ImageReceipt>();
        HwndSource? hwnd=null;
        try
        {
            SanitizeSyntheticFields(owner);
            var tabs=owner.MainTabs.Items.OfType<TabItem>().ToArray();
            if(tabs.Length!=8)
                throw new InvalidOperationException("R195 requires all eight original WPF tabs.");

            // This HWND is not a top-level WPF Window and has neither the
            // owner's 910-DIP MinWidth nor any screen-size maximization.
            // Coordinates are offscreen; it is not shown and has no user data.
            var parameters=new HwndSourceParameters("R195-Isolated-Original-WPF")
            {
                Width=TargetWidth,
                Height=TargetHeight,
                PositionX=-32000,
                PositionY=-32000,
                WindowStyle=PopupStyle,
                ExtendedWindowStyle=ToolWindowStyle
            };
            owner.Content=null;
            hwnd=new HwndSource(parameters);
            hwnd.CompositionTarget.BackgroundColor=Color.FromRgb(17,24,39);
            hwnd.RootVisual=root;
            if(!ReferenceEquals(PresentationSource.FromVisual(root),hwnd))
                throw new InvalidOperationException("Original WPF root not owned by dedicated HwndSource.");

            for(var i=0;i<Names.Length;i++)
            {
                var rp6=i<8;
                owner.MainTabs.SelectedItem=rp6?tabs[i]:owner.OverviewTab;
                var profile=owner.SetRp6ReadableForQa(TargetWidth,TargetHeight,1,rp6);
                if(rp6 && Math.Abs(profile.LayoutZoom-2)>0.001)
                    throw new InvalidOperationException("RP6 200 percent source profile invalid.");
                if(!rp6 && Math.Abs(profile.LayoutZoom-1)>0.001)
                    throw new InvalidOperationException("Desktop 100 percent source profile invalid.");
                ArrangeOriginalFullHd(root,profile);
                if(rp6 && i==3)
                {
                    // Render the same real initial form reveal as navigation.
                    owner.RevealInitialServerAddressForQa();
                    root.UpdateLayout();
                }
                result.Add(CaptureOriginal(root,full,Names[i],profile.LayoutZoom));
            }
        }
        finally
        {
            if(hwnd is not null)
            {
                // Do not dispose or close the original owner while it has a
                // child visual hosted by a foreign HwndSource.
                hwnd.RootVisual=null;
                hwnd.Dispose();
            }
            if(owner.Content is null)
                owner.Content=root;
            owner.Close();
        }
        var pass=result.Count==Names.Length &&
            result.Select(r=>r.Name).SequenceEqual(Names) &&
            result.All(r=>r.Width==TargetWidth&&r.Height==TargetHeight
                &&r.Bytes>10000&&r.DistinctSampledColors>=15&&r.CoverageSamplesChecked>=16) &&
            result.Take(8).All(r=>Math.Abs(r.LayoutZoom-2)<0.001) &&
            Math.Abs(result[^1].LayoutZoom-1)<0.001;
        var report=new Report(pass,true,false,true,true,TargetWidth,TargetHeight,
            Names.Length,Environment.GetEnvironmentVariable("GITHUB_SHA")??"",
            "original-WPF dedicated-offscreen-HwndSource-direct-RenderTargetBitmap",result);
        File.WriteAllText(Path.Combine(full,"R195-ORIGINAL-WPF-EVIDENCE.json"),
            JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
        return report;
    }

    private static void SanitizeSyntheticFields(MainWindow window)
    {
        // Domain reserved under RFC 2606. No owner identifiers or credentials.
        window.OriginalPath.Text="";
        window.CopyDestination.Text="";
        window.ServerHost.Text="server.example.invalid";
        window.ServerUser.Text="test-only";
        window.ServerKeyPath.Text="";
        window.ServerFingerprint.Text="";
        window.ServerStaging.Text="synthetic-staging";
        window.SoapUsername.Text="";
        window.SoapPassword.Clear();
        window.PlayerUsername.Text="";
        window.PlayerPassword.Clear();
        window.UseRemoteAccounts.IsChecked=false;
        window.BackupFolder.Text="";
        window.LocalServerPath.Text="";
        window.BackupArchive.Text="";
        window.RestoreDestination.Text="";
        window.AccountsLog.Text="Synthetic preview only. No server or account connection.";
    }

    private static void ArrangeOriginalFullHd(
        FrameworkElement root,LauncherRp6ReadabilityPolicy.Result profile)
    {
        // Use the layout's existing actual 200%-zoom WPF transform. Root
        // RenderSize is in logical 960x540 DIP; DesiredSize in 1920x1080 DIP.
        root.Width=profile.EffectiveWidthDip;
        root.Height=profile.EffectiveHeightDip;
        root.InvalidateMeasure();
        root.Measure(new Size(TargetWidth,TargetHeight));
        root.Arrange(new Rect(0,0,TargetWidth,TargetHeight));
        root.UpdateLayout();
        var expectedW=profile.EffectiveWidthDip;
        var expectedH=profile.EffectiveHeightDip;
        if(Math.Abs(root.RenderSize.Width-expectedW)>1
            || Math.Abs(root.RenderSize.Height-expectedH)>1
            || Math.Abs(root.DesiredSize.Width-TargetWidth)>1
            || Math.Abs(root.DesiredSize.Height-TargetHeight)>1)
            throw new InvalidOperationException(
                "WPF source geometry refused: actual="+root.RenderSize+
                " desired="+root.DesiredSize+" required DIP="+expectedW+"x"+expectedH);
    }

    private static ImageReceipt CaptureOriginal(FrameworkElement root,
        string directory,string name,double zoom)
    {
        var bitmap=new RenderTargetBitmap(
            TargetWidth,TargetHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(root);
        var stride=TargetWidth*4;
        var raw=new byte[stride*TargetHeight];
        bitmap.CopyPixels(raw,stride,0);
        // Pixel coverage is checked BEFORE accepting the image. Four isolated
        // corners alone did not catch the R194 crop, so inspect 16 distributed
        // near-edge points, including the bottom and far-right boundaries.
        var points=new (int X,int Y)[]{
            (12,12),(TargetWidth/2,12),(TargetWidth-13,12),
            (12,TargetHeight/2),(TargetWidth-13,TargetHeight/2),
            (12,TargetHeight-13),(TargetWidth/2,TargetHeight-13),
            (TargetWidth-13,TargetHeight-13),
            (80,80),(TargetWidth-81,80),
            (80,TargetHeight-81),(TargetWidth-81,TargetHeight-81),
            (TargetWidth/4,TargetHeight/4),
            (3*TargetWidth/4,TargetHeight/4),
            (TargetWidth/4,3*TargetHeight/4),
            (3*TargetWidth/4,3*TargetHeight/4)
        };
        foreach(var (x,y) in points)
        {
            var alpha=raw[y*stride+x*4+3];
            if(alpha<240)
                throw new InvalidOperationException(
                    "R195 original WPF alpha coverage refused: workspace="+name+
                    " x="+x+" y="+y+" alpha="+alpha);
        }
        var colors=new HashSet<uint>();
        for(var y=0;y<TargetHeight;y+=19)
            for(var x=0;x<TargetWidth;x+=19)
                colors.Add(BitConverter.ToUInt32(raw,y*stride+x*4));
        if(colors.Count<15)
            throw new InvalidOperationException("R195 image lacks genuine WPF visual detail: "+name);
        var path=Path.Combine(directory,name+".png");
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            encoder.Save(stream);
        var info=new FileInfo(path);
        var sha=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
            .ToLowerInvariant();
        return new(name,bitmap.PixelWidth,bitmap.PixelHeight,info.Length,zoom,
            root.RenderSize.Width,root.RenderSize.Height,
            root.DesiredSize.Width,root.DesiredSize.Height,
            colors.Count,points.Length,sha);
    }
}
