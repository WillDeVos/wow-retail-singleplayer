using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>Actual original native WPF controls, offscreen and synthetic only.</summary>
public static class LauncherR184LayoutProbe
{
    public sealed record Scenario(int RequestedWidth,int RequestedHeight,
        double EffectiveWidth,double PlayerOffset,double WizardOffset,
        double AssetPageOffset,double AssetItemsOffset,
        bool PlayerFocusRevealed,bool WizardStepFocusRecovered,
        bool NestedWizardRevealed,bool AssetTableRevealed,
        bool DpadScrollsAssetRows,bool DisabledAssetSkipped,
        bool OverlayBackRestoresFocus,bool OverlayKeepsHistory,bool RootBackSafe);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    private static bool TargetIsVisibleInside(Control target,ScrollViewer viewport)
    {
        if(!target.IsVisible || target.ActualHeight<=0
            || viewport.ViewportHeight<=1)return false;
        var point=target.TranslatePoint(new Point(0,0),viewport);
        return double.IsFinite(point.Y) && point.Y>=-12
            && point.Y+target.ActualHeight<=viewport.ViewportHeight+12;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        if(root is ScrollViewer viewer)return viewer;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            if(FindScrollViewer(VisualTreeHelper.GetChild(root,i)) is { } found)
                return found;
        return null;
    }

    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var (w,h) in new[]{(1920,1080),(1536,864),(1280,720),(910,512)})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=w,Height=h,WindowState=WindowState.Normal,
                ShowInTaskbar=false,ShowActivated=false,
                Left=-10000,Top=-10000
            };
            try
            {
                owner.Show();owner.UpdateLayout();
                // Real WPF player account fields are in the second originally
                // two-column panel. Focus below the fold at 910x512.
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                owner.UpdateLayout();
                var playerViewport=owner.CompactViewerForQa(owner.AccountsTab)!;
                playerViewport.ScrollToHome();owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.PlayerPassword);
                owner.UpdateLayout();
                var playerOffset=playerViewport.VerticalOffset;
                var playerFocus=owner.ControllerFocusedControlNameForQa=="PlayerPassword"
                    && TargetIsVisibleInside(owner.PlayerPassword,playerViewport)
                    && (w!=910 || playerOffset>1);

                // Step change must not leave the D-pad on a hidden old field.
                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.SetWizardStepForQa(0);
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerHost);
                owner.SetWizardStepForQa(2);
                owner.UpdateLayout();
                owner.RecoverWizardFocusForQa();
                var recovered=owner.ControllerFocusedControlNameForQa=="ServerLoginPassword"
                    && owner.ServerLoginPassword.IsVisible
                    && !owner.ServerHost.IsVisible;
                // Advanced original nested server controls, no handler Click.
                owner.WizardSignInPanel.Visibility=Visibility.Collapsed;
                owner.WizardAdvancedPanel.Visibility=Visibility.Visible;
                owner.UpdateLayout();
                var wizardViewport=owner.CompactViewerForQa(owner.ServersTab)!;
                wizardViewport.ScrollToHome();owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerService);
                owner.UpdateLayout();
                var wizardOffset=wizardViewport.VerticalOffset;
                var wizardRevealed=owner.ControllerFocusedControlNameForQa=="ServerService"
                    && TargetIsVisibleInside(owner.ServerService,wizardViewport)
                    && (w!=910 || wizardOffset>1);

                // Original release ListView has a separate, touch-pannable
                // 192-DIP internal viewport. Fixtures never trigger download.
                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                owner.UpdateLayout();
                var releaseViewport=owner.CompactViewerForQa(owner.ReleasesTab)!;
                releaseViewport.ScrollToHome();owner.UpdateLayout();
                owner.AssetsList.ItemsSource=null;
                for(var i=0;i<18;i++)
                    owner.AssetsList.Items.Add(new ListViewItem
                    {
                        Content="Local synthetic asset "+i,
                        IsEnabled=i!=13
                    });
                owner.AssetsList.ApplyTemplate();owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.AssetsList);
                owner.UpdateLayout();
                var releaseOffset=releaseViewport.VerticalOffset;
                var tableVisible=TargetIsVisibleInside(owner.AssetsList,releaseViewport)
                    && (w!=910 || releaseOffset>1);
                var inner=FindScrollViewer(owner.AssetsList);
                var before=inner?.VerticalOffset??0;
                for(var i=0;i<13;i++)
                {
                    owner.ControllerActionForQa(LauncherPadAction.Down);
                    owner.UpdateLayout();
                }
                // -1 => 0..12, then skip the disabled index 13.
                var index12=owner.AssetsList.SelectedIndex==12;
                owner.ControllerActionForQa(LauncherPadAction.Down);
                owner.UpdateLayout();
                var skipped=index12 && owner.AssetsList.SelectedIndex==14;
                var after=inner?.VerticalOffset??0;
                var listScrolled=after>before+1;

                owner.MainTabs.SelectedItem=owner.AccountsTab;
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.PlayerPassword);
                var beforeHistory=owner.ControllerBackHistoryDepthForQa;
                owner.OpenTaskHubForQa();
                owner.UpdateLayout();
                owner.ControllerActionForQa(LauncherPadAction.Back);
                owner.UpdateLayout();
                var safeOverlay=!owner.AllTasksOverlay.IsVisible
                    && owner.MainTabs.SelectedItem==owner.AccountsTab
                    && owner.ControllerFocusedControlNameForQa=="PlayerPassword";
                var history=owner.ControllerBackHistoryDepthForQa==beforeHistory;
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.ResetControllerHistoryForQa();
                owner.ControllerActionForQa(LauncherPadAction.Back);
                var root=owner.MainTabs.SelectedItem==owner.OverviewTab
                    && owner.ControllerBackHistoryDepthForQa==0;
                scenarios.Add(new Scenario(w,h,owner.ActualWidth,
                    playerOffset,wizardOffset,releaseOffset,after,
                    playerFocus,recovered,wizardRevealed,tableVisible,
                    listScrolled,skipped,safeOverlay,history,root));
            }
            finally{owner.Close();}
        }
        return new Report(scenarios.Count==4 && scenarios.All(x=>
            x.PlayerFocusRevealed && x.WizardStepFocusRecovered
            && x.NestedWizardRevealed && x.AssetTableRevealed
            && x.DpadScrollsAssetRows && x.DisabledAssetSkipped
            && x.OverlayBackRestoresFocus && x.OverlayKeepsHistory
            && x.RootBackSafe),true,scenarios.Count,scenarios);
    }
}
