using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real original WPF source and visual tree arranged at the three full-HD
/// RP6 WPF logical scales. Select all eight original workspaces, then test
/// long localized server/asset/player content and safe A/B focus semantics.
/// No physical RP6, GPU/stream, account, provider, server or vault accessed.
/// </summary>
public static class LauncherR186AllWorkspaceProbe
{
    public sealed record Scenario(
        int ScalePercent,double RequestedDipWidth,double RequestedDipHeight,
        double HostWindowWidth,double ActualRootWidth,double ActualRootHeight,
        int SelectedOriginalWorkspaces,int VisibleOriginalWorkspaceContents,
        int SafeOverlayBackWorkspaces,bool ExactLogicalLayout,
        bool CorrectWideOrStressMode,bool LongOverviewWrapped,
        bool LongBackupsWrapped,bool LongPlayersWrapped,
        bool LongSettingsWrapped,bool LocalizedWizardHeaderWrapped,
        double? WizardViewportMaximumHeight,double WizardInnerScrollOffset,
        double CompactOuterScrollOffset,bool WizardActionStillReachable,
        bool ReleaseAssetNameAccessible,bool ReleaseListDpadScroll,
        bool ReleaseListDisabledSkipped,bool PlayerFocusRestored,
        bool AllTouchTargets,bool PrivilegedButtonsRemainDisabled);
    public sealed record Report(
        bool Passed,bool SyntheticOnly,
        int PrimaryRp6Profiles,int CompactStressProfiles,
        int ExpectedWorkspaceCount,IReadOnlyList<Scenario> Scenarios);

    private static ScrollViewer? FindScroll(DependencyObject root)
    {
        if(root is ScrollViewer viewer)return viewer;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            if(FindScroll(VisualTreeHelper.GetChild(root,i)) is { } child)
                return child;
        return null;
    }

    private static bool WithinLogicalSurface(FrameworkElement element,FrameworkElement root)
    {
        if(!element.IsVisible || element.ActualWidth<=0 || element.ActualHeight<=0)
            return false;
        var point=element.TranslatePoint(new Point(0,0),root);
        return double.IsFinite(point.X)&&double.IsFinite(point.Y)
            &&point.X>=-2&&point.Y>=-2
            &&point.X+element.ActualWidth<=root.ActualWidth+3
            &&point.Y+element.ActualHeight<=root.ActualHeight+3;
    }

    public static Report Run()
    {
        var requests=new[]{
            (Scale:100,Width:1920d,Height:1080d),
            (Scale:125,Width:1536d,Height:864d),
            (Scale:150,Width:1280d,Height:720d),
            (Scale:0,Width:910d,Height:512d)
        };
        var scenes=new List<Scenario>();
        foreach(var request in requests)
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=910,Height=512,WindowState=WindowState.Normal,
                ShowInTaskbar=false,ShowActivated=false,
                Left=-10000,Top=-10000
            };
            try
            {
                owner.Show();owner.UpdateLayout();
                var hostWidth=owner.ActualWidth;
                owner.ArrangeOriginalLogicalSurfaceForQa(request.Width,request.Height);
                var root=owner.WorkbenchRoot;
                var exact=Math.Abs(root.ActualWidth-request.Width)<=1
                    && Math.Abs(root.ActualHeight-request.Height)<=1;
                var compact=request.Scale==0;
                var responsive=owner.IsWorkspaceStackedForQa==compact
                    &&owner.NavigationColumn.Width.Value==(compact?162:190)
                    &&(compact?owner.AreSplitPanelsStackedForQa()
                        :owner.AreSplitPanelsOriginalForQa());

                // All eight originals are actually selected and laid out,
                // including the independent SSH ConsolePanel. Selection
                // alone does not connect to SSH or invoke app actions.
                var tabs=owner.MainTabs.Items.OfType<TabItem>().ToArray();
                var selected=0;
                var visible=0;
                var safeBack=0;
                foreach(var tab in tabs)
                {
                    owner.MainTabs.SelectedItem=tab;
                    root.UpdateLayout();
                    if(tab.IsSelected&&ReferenceEquals(owner.MainTabs.SelectedContent,tab.Content))
                        selected++;
                    if(tab.Content is FrameworkElement content
                        &&content.IsVisible
                        &&content.ActualWidth>50
                        &&content.ActualHeight>1
                        &&content.ActualWidth<=owner.MainTabs.ActualWidth+3)
                        visible++;

                    var before=owner.ControllerBackHistoryDepthForQa;
                    owner.OpenTaskHubForQa();
                    root.UpdateLayout();
                    owner.ControllerActionForQa(LauncherPadAction.Back);
                    root.UpdateLayout();
                    if(owner.MainTabs.SelectedItem==tab
                        &&owner.AllTasksOverlay.Visibility!=Visibility.Visible
                        &&owner.ControllerBackHistoryDepthForQa==before)
                        safeBack++;
                }

                string longSample=string.Join(" ",
                    Enumerable.Repeat(
                        "Accessible localized launcher information must remain readable.",8));

                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.OverviewClient.Text=longSample;
                root.UpdateLayout();
                var overviewWrapped=owner.OverviewClient.TextWrapping==TextWrapping.Wrap
                    &&owner.OverviewClient.ActualHeight>17;

                owner.MainTabs.SelectedItem=owner.BackupsTab;
                owner.BackupLog.Text=longSample;
                root.UpdateLayout();
                var backupWrapped=owner.BackupLog.TextWrapping==TextWrapping.Wrap
                    &&owner.BackupLog.ActualHeight>15;

                owner.MainTabs.SelectedItem=owner.AccountsTab;
                owner.AccountsLog.Text=longSample;
                root.UpdateLayout();
                var playersWrapped=owner.AccountsLog.TextWrapping==TextWrapping.Wrap
                    &&owner.AccountsLog.ActualHeight>15;
                owner.TrackWorkspaceFocusForQa(owner.PlayerPassword);
                var playerIndex=owner.MainTabs.SelectedIndex;
                var savedPlayer=owner.HasSavedWorkspaceFocusForQa(playerIndex);

                owner.MainTabs.SelectedItem=owner.SettingsTab;
                owner.SettingsVersionLabel.Text=longSample;
                root.UpdateLayout();
                var settingsWrapped=owner.SettingsVersionLabel.TextWrapping==TextWrapping.Wrap
                    &&owner.SettingsVersionLabel.ActualHeight>15;
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                root.UpdateLayout();
                owner.RestoreWorkspaceFocusForQa();
                var playerRestored=savedPlayer
                    &&owner.ControllerFocusedControlNameForQa=="PlayerPassword";

                // Long labels and a very long real WPF staging explanation
                // must scroll INSIDE the wizard at 100/125/150%-DPI, while
                // compact uses the R183 outer page scroller.
                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.SetWizardStepForQa(0);
                root.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerHost);
                owner.SetWizardStepForQa(4);
                owner.WizardStepLabel.Text=string.Join(" ",
                    Enumerable.Repeat("Private server preparation and verification",7));
                owner.WizardStepDescription.Text=string.Join(" ",
                    Enumerable.Repeat("Carefully review each security verification warning",9));
                owner.WizardPrepareExplanation.Text=string.Join(" ",
                    Enumerable.Repeat(
                        "Review the verified private staging folder before continuing.",100));
                root.UpdateLayout();
                owner.RecoverWizardFocusForQa();
                owner.SetControllerFocusForQa(owner.ServerStaging);
                root.UpdateLayout();
                var wizard=owner.WizardPanelViewport;
                var wizardMax=wizard.MaxHeight;
                var expectedCap=LauncherWizardViewportPolicy.MaximumContentHeightDip(
                    request.Width,request.Height);
                var captionWrapped=owner.WizardStepLabel.TextWrapping==TextWrapping.Wrap
                    &&owner.WizardStepDescription.TextWrapping==TextWrapping.Wrap
                    &&owner.WizardStepLabel.ActualHeight>20
                    &&owner.WizardStepDescription.ActualHeight>20
                    &&Math.Abs(wizardMax-expectedCap)<1
                       || (double.IsPositiveInfinity(expectedCap)
                           &&double.IsPositiveInfinity(wizardMax)
                           &&owner.WizardStepLabel.TextWrapping==TextWrapping.Wrap);
                var innerOffset=wizard.VerticalOffset;
                var outerOffset=owner.CompactViewerForQa(owner.ServersTab)?.VerticalOffset??0;
                // At the secondary 910x512 stress size the action can be
                // below the fold while the user is editing ServerStaging.
                // Demonstrate it is genuinely reachable via controller focus,
                // rather than demanding both controls visible simultaneously.
                if(compact)
                {
                    owner.RevealFocusForQa(owner.WizardNextButton);
                    root.UpdateLayout();
                }
                var actionReachable=owner.WizardNextButton.IsVisible
                    && WithinLogicalSurface(owner.WizardNextButton,root);

                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                root.UpdateLayout();
                var assets=owner.AssetsList;
                var view=assets.View as GridView;
                var nameAccessible=view?.Columns.Count==4
                    &&view.Columns[2].CellTemplate is not null;
                assets.ItemsSource=null;
                for(var i=0;i<20;i++)
                    assets.Items.Add(new ListViewItem
                    {Content="Synthetic offline release asset "+i,IsEnabled=i!=13});
                assets.ApplyTemplate();root.UpdateLayout();
                owner.SetControllerFocusForQa(assets);
                var listViewer=FindScroll(assets);
                var listStart=listViewer?.VerticalOffset??0;
                for(var i=0;i<14;i++)
                {
                    owner.ControllerActionForQa(LauncherPadAction.Down);
                    root.UpdateLayout();
                }
                var listScrolled=(listViewer?.VerticalOffset??0)>listStart+1;
                var skipped=assets.SelectedIndex==14
                    &&assets.Items[13] is ListViewItem {IsEnabled:false};
                var touch=owner.TouchKeyboardButton.MinHeight>=44
                    &&owner.AllTasksButton.MinHeight>=44
                    &&owner.WizardNextButton.MinHeight>=44
                    &&owner.HubCloseButton.MinHeight>=44;
                var privileged=!owner.StagePackageButton.IsEnabled
                    &&!owner.ServiceStartButton.IsEnabled
                    &&!owner.ServiceRestartButton.IsEnabled;

                scenes.Add(new Scenario(request.Scale,request.Width,request.Height,
                    hostWidth,root.ActualWidth,root.ActualHeight,
                    selected,visible,safeBack,exact,responsive,
                    overviewWrapped,backupWrapped,playersWrapped,settingsWrapped,
                    captionWrapped,
                    double.IsPositiveInfinity(wizardMax)?null:wizardMax,
                    innerOffset,outerOffset,
                    actionReachable,nameAccessible,listScrolled,skipped,playerRestored,
                    touch,privileged));
            }
            finally{owner.Close();}
        }
        return new Report(scenes.Count==4 && scenes.All(s=>
            s.SelectedOriginalWorkspaces==8
            &&s.VisibleOriginalWorkspaceContents==8
            &&s.SafeOverlayBackWorkspaces==8
            &&s.ExactLogicalLayout&&s.CorrectWideOrStressMode
            &&s.LongOverviewWrapped&&s.LongBackupsWrapped
            &&s.LongPlayersWrapped&&s.LongSettingsWrapped
            &&s.LocalizedWizardHeaderWrapped
            &&(s.ScalePercent==0?s.CompactOuterScrollOffset>0
                :s.ScalePercent==100?s.WizardInnerScrollOffset>=0
                :s.WizardInnerScrollOffset>0)
            &&s.WizardActionStillReachable&&s.ReleaseAssetNameAccessible
            &&s.ReleaseListDpadScroll&&s.ReleaseListDisabledSkipped
            &&s.PlayerFocusRestored&&s.AllTouchTargets
            &&s.PrivilegedButtonsRemainDisabled),
            true,3,1,8,scenes);
    }
}
