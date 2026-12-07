using System.Windows;
using System.Windows.Controls;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Offscreen WPF acceptance for the safe next step when an update receipt is
/// valid but its preserved helper cannot be verified. The route only opens the
/// existing Releases & updates workspace; it does not start an update.
/// </summary>
public static class LauncherR205UpdateHelperRepairProbe
{
    public sealed record Scenario(int DpiPercent,
        bool MissingHelperRepairVisibleAndEnabled,
        bool MissingHelperRecoveryHidden,
        bool GuidanceKeepsReceipt,
        bool ReviewActionNavigatesToReleaseWorkspace,
        bool NoDownloadStarted,
        bool RefusedReceiptOffersNoRepair,
        bool RepairControlAtLeast44Dip,
        bool InsideFullHdViewport);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveInstallationModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var cases=new List<Scenario>();
        foreach(var dpi in new[]{100,125,150})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=910,Height=512,ShowInTaskbar=false,ShowActivated=false,
                Left=-10000,Top=-10000,WindowState=WindowState.Normal
            };
            try
            {
                owner.Show();
                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                var profile=owner.SetRp6ReadableForQa(1920.0*100/dpi,
                    1080.0*100/dpi,dpi/100.0,true);
                owner.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                owner.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                owner.WorkbenchRoot.Measure(new Size(1920,1080));
                owner.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                owner.WorkbenchRoot.UpdateLayout();

                var missingHelper=new NativeUpdateRecovery.Review(
                    "missing",true,false,
                    "Original executable missing; verified previous version is available for explicit recovery.");
                owner.SetNativeRecoveryGuidanceForQa(missingHelper,false);
                owner.WorkbenchRoot.UpdateLayout();
                var repair=owner.ReviewNativeUpdateHelperButton;
                var enabled=repair.IsVisible&&repair.IsEnabled;
                var recoveryHidden=owner.RecoverNativeUpdateButton.Visibility
                    ==Visibility.Collapsed;
                var guidance=owner.NativeRecoveryGuidance.Text;
                var keepsReceipt=guidance.Contains("Keep this receipt",
                    StringComparison.Ordinal)
                    &&guidance.Contains("SHA-256 verification",
                        StringComparison.Ordinal);
                var location=repair.TransformToAncestor(owner.WorkbenchRoot)
                    .Transform(new Point(0,0));
                var inside=enabled&&location.X>=0&&location.Y>=0
                    &&location.Y+repair.ActualHeight
                        <=owner.WorkbenchRoot.RenderSize.Height+2;
                var target=repair.MinHeight>=44&&repair.MinWidth>=250;

                owner.MainTabs.SelectedIndex=0;
                var progress=owner.DownloadProgressBar.Value;
                repair.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                owner.WorkbenchRoot.UpdateLayout();
                var navigated=owner.MainTabs.SelectedItem==owner.ReleasesTab;
                var noDownload=owner.DownloadProgressBar.Value==progress
                    &&!owner.IsLauncherUpdateBusyForQa;

                owner.SetNativeRecoveryGuidanceForQa(
                    new NativeUpdateRecovery.Review("refused",false,false,
                        "Recovery receipt could not be verified. No changes were made."),
                    false);
                owner.WorkbenchRoot.UpdateLayout();
                var refused=owner.ReviewNativeUpdateHelperButton.Visibility
                        ==Visibility.Collapsed
                    &&owner.RecoverNativeUpdateButton.Visibility
                        ==Visibility.Collapsed;

                cases.Add(new(dpi,enabled,recoveryHidden,keepsReceipt,navigated,
                    noDownload,refused,target,inside));
            }
            finally{owner.Close();}
        }
        var passed=cases.Count==3&&cases.All(x=>
            x.MissingHelperRepairVisibleAndEnabled
            &&x.MissingHelperRecoveryHidden&&x.GuidanceKeepsReceipt
            &&x.ReviewActionNavigatesToReleaseWorkspace
            &&x.NoDownloadStarted&&x.RefusedReceiptOffersNoRepair
            &&x.RepairControlAtLeast44Dip&&x.InsideFullHdViewport);
        return new(passed,true,false,false,cases);
    }
}
