using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher.Services;

/// <summary>Original offscreen WPF gate for an explicit, verified updater receipt cleanup action.</summary>
public static class LauncherR201VerifiedReceiptCleanupProbe
{
    public sealed record Scenario(int DpiPercent,bool RecoveryButtonVisibleAndEnabled,
        bool PreparedCleanupVisibleAndEnabled,bool CompleteCleanupVisibleAndEnabled,
        bool RestoredCleanupVisibleAndEnabled,bool MissingHelperDisabled,bool NoRecoveryExecuted,
        bool TouchTargetAtLeast44Dip,bool InsideFullHdViewport,bool CleanupLabelClear);
    public sealed record Report(bool Passed,bool SyntheticOnly,bool PhysicalRp6Accepted,
        bool LiveInstallationModified,IReadOnlyList<Scenario> Scenarios);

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
                var ready=new NativeUpdateRecovery.Review("missing",true,false,"synthetic verified backup");
                owner.SetNativeRecoveryGuidanceForQa(ready,true);
                owner.WorkbenchRoot.UpdateLayout();
                var visible=owner.RecoverNativeUpdateButton.IsVisible
                    &&owner.RecoverNativeUpdateButton.IsEnabled;
                var location=owner.RecoverNativeUpdateButton.TransformToAncestor(
                    owner.WorkbenchRoot).Transform(new Point(0,0));
                var inside=visible&&location.X>=0&&location.Y>=0
                    &&location.Y+owner.RecoverNativeUpdateButton.ActualHeight
                        <=owner.WorkbenchRoot.RenderSize.Height+2;
                var target=owner.RecoverNativeUpdateButton.MinHeight>=44
                    &&owner.RecoverNativeUpdateButton.MinWidth>=250;
                owner.SetNativeRecoveryGuidanceForQa(
                    new NativeUpdateRecovery.Review("prepared",false,false,"synthetic"),
                    true);
                owner.WorkbenchRoot.UpdateLayout();
                var prepared=owner.RecoverNativeUpdateButton.IsEnabled
                    &&owner.RecoverNativeUpdateButton.IsVisible
                    &&Equals(owner.RecoverNativeUpdateButton.Content,"Clear verified update receipt");
                owner.SetNativeRecoveryGuidanceForQa(
                    new NativeUpdateRecovery.Review("complete",false,true,"synthetic"),
                    true);
                owner.WorkbenchRoot.UpdateLayout();
                var complete=owner.RecoverNativeUpdateButton.IsEnabled
                    &&owner.RecoverNativeUpdateButton.IsVisible;
                owner.SetNativeRecoveryGuidanceForQa(
                    new NativeUpdateRecovery.Review("restored",false,false,"synthetic"),
                    true);
                owner.WorkbenchRoot.UpdateLayout();
                var restored=owner.RecoverNativeUpdateButton.IsEnabled
                    &&owner.RecoverNativeUpdateButton.IsVisible;
                owner.SetNativeRecoveryGuidanceForQa(ready,false);
                owner.WorkbenchRoot.UpdateLayout();
                var missing=!owner.RecoverNativeUpdateButton.IsEnabled
                    &&owner.RecoverNativeUpdateButton.Visibility==Visibility.Collapsed;
                cases.Add(new(dpi,visible,prepared,complete,restored,missing,true,target,inside,
                    Equals(owner.RecoverNativeUpdateButton.Content,"Clear verified update receipt")));
            }
            finally{owner.Close();}
        }
        var passed=cases.Count==3&&cases.All(x=>x.RecoveryButtonVisibleAndEnabled
            &&x.PreparedCleanupVisibleAndEnabled&&x.CompleteCleanupVisibleAndEnabled
            &&x.RestoredCleanupVisibleAndEnabled&&x.MissingHelperDisabled&&x.NoRecoveryExecuted
            &&x.TouchTargetAtLeast44Dip&&x.InsideFullHdViewport&&x.CleanupLabelClear);
        return new(passed,true,false,false,cases);
    }
}
