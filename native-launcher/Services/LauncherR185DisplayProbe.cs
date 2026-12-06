using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real compiled original WPF tree, forced to precise logical RP6 surfaces.
/// The runner's actual Window is clamped (~1044 DIP) and is reported
/// separately; this is NOT physical 1920-pixel monitor/device acceptance.
/// No owner installs, remote services, provider writes, screen capture or OSK.
/// </summary>
public static class LauncherR185DisplayProbe
{
    public sealed record Scenario(
        string Target,int OutputPixelsWidth,int OutputPixelsHeight,
        int ScalePercent,double RequestedDipWidth,double RequestedDipHeight,
        double HostWindowWidth,double ActualRootWidth,double ActualRootHeight,
        double ContentWidth,bool ExactLogicalLayout,bool CorrectResponsiveMode,
        bool TouchTargets,bool OriginalWizardReadability,
        bool WizardFocusRecovered,bool PlayerTouchFocusRetained,
        bool AssetDpadScrolled,bool DisabledAssetSkipped,
        bool OverlayBackPreserved,bool NoPrivilegedActivation);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int PrimaryRp6Profiles,int CompactStressProfiles,
        IReadOnlyList<Scenario> Scenarios);

    private static ScrollViewer? FindScroll(DependencyObject root)
    {
        if(root is ScrollViewer s)return s;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            if(FindScroll(VisualTreeHelper.GetChild(root,i)) is { } child)return child;
        return null;
    }

    private static bool TargetInsideLogicalSurface(FrameworkElement element,Grid surface)
    {
        if(!element.IsVisible || element.ActualWidth<1 || element.ActualHeight<1)
            return false;
        var pos=element.TranslatePoint(new Point(0,0),surface);
        return double.IsFinite(pos.X) && double.IsFinite(pos.Y)
            && pos.X>=0 && pos.X+element.ActualWidth<=surface.ActualWidth+2
            && pos.Y>=0 && pos.Y+element.ActualHeight<=surface.ActualHeight+2;
    }

    public static Report Run()
    {
        var requests=new[]{
            (Scale:100,Width:1920d,Height:1080d,Target:"RP6 real 1920x1080 100% layout"),
            (Scale:125,Width:1536d,Height:864d,Target:"RP6 real 1920x1080 125% layout"),
            (Scale:150,Width:1280d,Height:720d,Target:"RP6 real 1920x1080 150% layout"),
            (Scale:0,Width:910d,Height:512d,Target:"Secondary compact stress only")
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
                var windowWidth=owner.ActualWidth;
                owner.ArrangeOriginalLogicalSurfaceForQa(request.Width,request.Height);
                var measuredRoot=owner.WorkbenchRoot;
                var exact=Math.Abs(measuredRoot.ActualWidth-request.Width)<=1
                    && Math.Abs(measuredRoot.ActualHeight-request.Height)<=1;
                var fullHd=request.Scale!=0;
                var expectedMode=!fullHd;
                var correctMode=owner.IsWorkspaceStackedForQa==expectedMode
                    && owner.NavigationColumn.Width.Value==(fullHd?190:162)
                    && (fullHd?owner.AreSplitPanelsOriginalForQa()
                        :owner.AreSplitPanelsStackedForQa());
                var touch=owner.TouchKeyboardButton.MinHeight>=44
                    && owner.AllTasksButton.MinHeight>=44
                    && owner.WizardNextButton.MinHeight>=44
                    && owner.HubCloseButton.MinHeight>=44;

                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.SetWizardStepForQa(0);
                owner.WizardStepDescription.Text=string.Join(" ",
                    Enumerable.Repeat(
                        "Verify your own private server and read each authentication warning carefully.",9));
                owner.ServerWizardTitle.Text=string.Join(" ",
                    Enumerable.Repeat("Private server setup",6));
                measuredRoot.UpdateLayout();
                var caption=owner.WizardStepDescription;
                var header=owner.ServerWizardTitle;
                var longText=caption.TextWrapping==TextWrapping.Wrap
                    && caption.ActualWidth<=441
                    && caption.ActualHeight>=25
                    && header.TextWrapping==TextWrapping.Wrap
                    && TargetInsideLogicalSurface(header,measuredRoot);

                owner.SetControllerFocusForQa(owner.ServerHost);
                owner.SetWizardStepForQa(2);
                measuredRoot.UpdateLayout();
                owner.RecoverWizardFocusForQa();
                var wizardFocus=owner.ControllerFocusedControlNameForQa
                    =="ServerLoginPassword" && owner.ServerLoginPassword.IsVisible;
                owner.SetWizardStepForQa(4);
                measuredRoot.UpdateLayout();
                owner.RecoverWizardFocusForQa();
                wizardFocus &= owner.ControllerFocusedControlNameForQa=="ServerStaging";

                owner.MainTabs.SelectedItem=owner.AccountsTab;
                measuredRoot.UpdateLayout();
                // Simulate a user tapping a real password field and then
                // moving to another workspace and back with a gamepad.
                owner.TrackWorkspaceFocusForQa(owner.PlayerPassword);
                var accountIndex=owner.MainTabs.SelectedIndex;
                var saved=owner.HasSavedWorkspaceFocusForQa(accountIndex);
                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                measuredRoot.UpdateLayout();
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                measuredRoot.UpdateLayout();
                owner.RestoreWorkspaceFocusForQa();
                var touchRestored=saved
                    && owner.ControllerFocusedControlNameForQa=="PlayerPassword";

                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                measuredRoot.UpdateLayout();
                owner.AssetsList.ItemsSource=null;
                for(var i=0;i<20;i++)
                    owner.AssetsList.Items.Add(new ListViewItem
                    {Content="Synthetic local private release asset "+i,IsEnabled=i!=13});
                owner.AssetsList.ApplyTemplate();
                measuredRoot.UpdateLayout();
                owner.SetControllerFocusForQa(owner.AssetsList);
                var viewer=FindScroll(owner.AssetsList);
                var start=viewer?.VerticalOffset??0;
                for(var i=0;i<13;i++)
                {
                    owner.ControllerActionForQa(LauncherPadAction.Down);
                    measuredRoot.UpdateLayout();
                }
                owner.ControllerActionForQa(LauncherPadAction.Down);
                measuredRoot.UpdateLayout();
                var dpadMoved=(viewer?.VerticalOffset??0)>start
                    && owner.AssetsList.SelectedIndex==14;
                var disabled=owner.AssetsList.SelectedIndex==14
                    && owner.AssetsList.Items[13] is ListViewItem {IsEnabled:false};

                owner.MainTabs.SelectedItem=owner.AccountsTab;
                measuredRoot.UpdateLayout();
                owner.SetControllerFocusForQa(owner.PlayerPassword);
                var before=owner.ControllerBackHistoryDepthForQa;
                owner.OpenTaskHubForQa();
                measuredRoot.UpdateLayout();
                var hubFits=owner.HubCard.ActualWidth<=request.Width+1
                    && TargetInsideLogicalSurface(owner.HubCloseButton,measuredRoot);
                owner.ControllerActionForQa(LauncherPadAction.Back);
                measuredRoot.UpdateLayout();
                var overlaySafe=hubFits
                    && owner.MainTabs.SelectedItem==owner.AccountsTab
                    && !owner.AllTasksOverlay.IsVisible
                    && owner.ControllerFocusedControlNameForQa=="PlayerPassword"
                    && owner.ControllerBackHistoryDepthForQa==before;

                scenes.Add(new Scenario(request.Target,
                    fullHd?1920:0,fullHd?1080:0,
                    request.Scale,request.Width,request.Height,
                    windowWidth,measuredRoot.ActualWidth,measuredRoot.ActualHeight,
                    owner.MainTabs.ActualWidth,exact,correctMode,touch,longText,
                    wizardFocus,touchRestored,dpadMoved,disabled,overlaySafe,
                    owner.StagePackageButton.IsEnabled==false));
            }
            finally{owner.Close();}
        }
        return new Report(scenes.Count==4 && scenes.All(s=>
            s.ExactLogicalLayout && s.CorrectResponsiveMode && s.TouchTargets
            && s.OriginalWizardReadability && s.WizardFocusRecovered
            && s.PlayerTouchFocusRetained && s.AssetDpadScrolled
            && s.DisabledAssetSkipped && s.OverlayBackPreserved
            && s.NoPrivilegedActivation),
            true,3,1,scenes);
    }
}
