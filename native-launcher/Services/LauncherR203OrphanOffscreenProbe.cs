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
/// A TENTH, independent genuine 1920x1080 original-WPF screenshot showing
/// the actual orphaned update warning, without altering the nine protected
/// R195 workspace screenshots. Only a hosted temporary synthetic receipt.
/// </summary>
public static class LauncherR203OrphanOffscreenProbe
{
    private const int Width=1920,Height=1080;
    private const int PopupStyle=unchecked((int)0x80000000);
    private const int ToolWindowStyle=0x00000080;
    private const string Name="10-updates-orphan-diagnostic.png";
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool RealOriginalWpf,bool DedicatedHwndSource,bool PhysicalRp6Accepted,
        bool OwnerInstallationModified,int TargetWidth,int TargetHeight,
        double LayoutZoom,int CoverageSamplesChecked,int DistinctSampledColors,
        long Bytes,string Sha256,string SourceCommit,
        bool OrphanWarningVisible,bool ReadonlyCopyTouchTargetFullyInsideViewport,
        bool ExecutableRecoveryButtonHidden,bool RedactedNoLocalPaths,
        bool SyntheticFragmentDeleted,string RenderingMethod);
    public static Report Run(string destination)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("R203 only accepts hosted synthetic WPF.");
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(string.IsNullOrWhiteSpace(temp))
            throw new InvalidOperationException("Hosted runner temp unavailable.");
        var rootTemp=Path.GetFullPath(temp).TrimEnd(Path.DirectorySeparatorChar)
            +Path.DirectorySeparatorChar;
        var target=Path.GetFullPath(destination);
        if(!target.StartsWith(rootTemp,StringComparison.OrdinalIgnoreCase)
            ||File.Exists(target)||Directory.Exists(target))
            throw new InvalidOperationException("Refuse existing or owner screenshot path.");
        Directory.CreateDirectory(target);
        var synthetic=Path.Combine(target,"synthetic-only-receipt-fixture");
        Directory.CreateDirectory(synthetic);
        var journal=NativeUpdateRecovery.JournalFor(
            Path.Combine(synthetic,"synthetic-original-launcher.exe"));
        var fragment=journal+".writing-incomplete";
        File.WriteAllText(fragment,"{synthetic untrusted receipt fragment; NOT authoritative}");
        MainWindow? owner=null;
        HwndSource? hwnd=null;
        bool passed=false,warning=false,button=false,recoveryHidden=false,redacted=false;
        int colorsCount=0,pointCount=0;
        string digest="";
        long bytes=0;
        double zoom=0;
        try
        {
            owner=new MainWindow(skipStartup:true)
            {
                ShowInTaskbar=false,ShowActivated=false,
                WindowState=WindowState.Normal
            };
            var original=owner.WorkbenchRoot;
            if(!ReferenceEquals(owner.Content,original))
                throw new InvalidOperationException("Original WPF root ownership mismatch.");
            // No saved host, usernames, credentials or gameplay files are
            // inspected by the synthetic capture.
            owner.ServerHost.Text="";
            owner.ServerUser.Text="";
            owner.SoapUsername.Text="";
            owner.SoapPassword.Clear();
            owner.PlayerUsername.Text="";
            owner.PlayerPassword.Clear();
            owner.MainTabs.SelectedItem=owner.ReleasesTab;
            var parameters=new HwndSourceParameters("R203-Orphan-Original-WPF")
            {
                Width=Width,Height=Height,PositionX=-32000,PositionY=-32000,
                WindowStyle=PopupStyle,ExtendedWindowStyle=ToolWindowStyle
            };
            owner.Content=null;
            hwnd=new HwndSource(parameters);
            hwnd.CompositionTarget.BackgroundColor=Color.FromRgb(17,24,39);
            hwnd.RootVisual=original;
            if(!ReferenceEquals(PresentationSource.FromVisual(original),hwnd))
                throw new InvalidOperationException("Original HWND presentation mismatch.");
            var profile=owner.SetRp6ReadableForQa(Width,Height,1,true);
            zoom=profile.LayoutZoom;
            original.Width=profile.EffectiveWidthDip;
            original.Height=profile.EffectiveHeightDip;
            original.InvalidateMeasure();
            original.Measure(new Size(Width,Height));
            original.Arrange(new Rect(0,0,Width,Height));
            original.UpdateLayout();
            // The ONLY substituted journal is under RUNNER_TEMP, contains no
            // executable and has no recovery receipt or previous EXE backup.
            owner.RefreshNativeRecoveryForQa(journal);
            original.UpdateLayout();
            warning=owner.NativeRecoveryGuidance.IsVisible
                &&owner.NativeRecoveryGuidance.Text.Contains("orphaned");
            var action=owner.NativeOrphanCopyDiagnostic;
            button=action.IsVisible&&action.ActualHeight>=44
                &&action.ActualWidth>=250;
            if(button)
            {
                var point=action.TransformToAncestor(original)
                    .Transform(new Point(0,0));
                button=point.X>=0&&point.Y>=0
                    &&point.X+action.ActualWidth<=original.RenderSize.Width+2
                    &&point.Y+action.ActualHeight<=original.RenderSize.Height+2;
            }
            recoveryHidden=owner.NativeRecoveryCopyInstructions.Visibility
                ==Visibility.Collapsed;
            var summary=owner.NativeRecoveryGuidance.Text;
            var report=NativeUpdateRecovery.DescribeOrphanedDiagnostic(journal);
            redacted=report.CanCopy&&report.Text.Contains("Recovery command: NONE")
                &&!summary.Contains(synthetic,StringComparison.OrdinalIgnoreCase)
                &&!report.Text.Contains(synthetic,StringComparison.OrdinalIgnoreCase)
                &&!report.Text.Contains("--recover-native-update")
                &&!report.Text.Contains("PowerShell");
            var bmp=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            bmp.Render(original);
            var stride=Width*4;
            var pixels=new byte[stride*Height];
            bmp.CopyPixels(pixels,stride,0);
            var samplePoints=new (int X,int Y)[]
            {
                (12,12),(Width/2,12),(Width-13,12),
                (12,Height/2),(Width-13,Height/2),
                (12,Height-13),(Width/2,Height-13),
                (Width-13,Height-13),
                (80,80),(Width-81,80),
                (80,Height-81),(Width-81,Height-81),
                (Width/4,Height/4),(3*Width/4,Height/4),
                (Width/4,3*Height/4),(3*Width/4,3*Height/4)
            };
            foreach(var (x,y) in samplePoints)
                if(pixels[y*stride+x*4+3]<240)
                    throw new InvalidOperationException(
                        "R203 original WPF pixel coverage failed at "+x+","+y);
            pointCount=samplePoints.Length;
            var colors=new HashSet<uint>();
            for(var y=0;y<Height;y+=19)
                for(var x=0;x<Width;x+=19)
                    colors.Add(BitConverter.ToUInt32(pixels,y*stride+x*4));
            colorsCount=colors.Count;
            var path=Path.Combine(target,Name);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            using(var file=new FileStream(path,FileMode.CreateNew,
                FileAccess.Write,FileShare.None))
                encoder.Save(file);
            bytes=new FileInfo(path).Length;
            digest=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
                .ToLowerInvariant();
            passed=warning&&button&&recoveryHidden&&redacted
                &&pointCount==16&&colorsCount>=15&&bytes>10000
                &&Math.Abs(zoom-2)<0.001
                &&bmp.PixelWidth==Width&&bmp.PixelHeight==Height
                &&Math.Abs(original.RenderSize.Width-960)<1
                &&Math.Abs(original.RenderSize.Height-540)<1
                &&Math.Abs(original.DesiredSize.Width-Width)<1
                &&Math.Abs(original.DesiredSize.Height-Height)<1;
        }
        finally
        {
            if(hwnd is not null)
            {
                hwnd.RootVisual=null;
                hwnd.Dispose();
            }
            if(owner is not null)
            {
                if(owner.Content is null)owner.Content=owner.WorkbenchRoot;
                owner.Close();
            }
            if(Directory.Exists(synthetic))
                Directory.Delete(synthetic,recursive:true);
        }
        var result=new Report(passed,true,true,true,false,false,Width,Height,
            zoom,pointCount,colorsCount,bytes,digest,
            Environment.GetEnvironmentVariable("GITHUB_SHA")??"",
            warning,button,recoveryHidden,redacted,
            !Directory.Exists(synthetic),
            "original-WPF dedicated-offscreen-HwndSource-direct-RenderTargetBitmap");
        File.WriteAllText(Path.Combine(target,"R203-ORPHAN-ORIGINAL-WPF-EVIDENCE.json"),
            JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
        return result;
    }
}
