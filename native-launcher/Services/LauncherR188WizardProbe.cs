using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Hosted Windows original WPF visual tree. One MainWindow for repeated
/// RP6 1920x1080 output profile transitions and safe wizard 0-5 page changes.
/// No owner hardware, passwords, SSH, client files or provider writes.
/// </summary>
public static class LauncherR188WizardProbe
{
    public sealed record Scenario(
        int ScalePercent,double WidthDip,double HeightDip,
        int SelectedOriginalWorkspaces,int WrappedSharedHeaders,
        int SafeOverlayBClosures,bool SafeOverlayAClosure,
        int SixWizardStepsVisited,int SafeStepPanelFocusTransitions,
        bool OriginalWizardPanelsExclusive,bool SameStepPreservesScroll,
        bool ChangedStepResetsScroll,bool NativeBReturnsOneStep,
        bool WizardAvailableActionReachable,bool BoundedInnerWizard,
        bool LongClientWrapped,bool LongReleaseWrapped,
        bool LongBackupsWrapped,bool LongAccountsWrapped,
        bool LongSettingsWrapped,bool NoPrivilegedActivation,
        int FirstUnreachableStep,double FirstUnreachableActionBottomDip,
        double FirstUnreachableHeaderHeightDip);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int PrimaryProfiles,int SecondaryCompactProfiles,
        int DynamicTransitions,int OriginalWorkspaces,
        IReadOnlyList<Scenario> Scenarios);

    private static bool Inside(FrameworkElement element,FrameworkElement root)
    {
        if(!element.IsVisible || element.ActualWidth<1 || element.ActualHeight<1)
            return false;
        var pt=element.TranslatePoint(new Point(0,0),root);
        return double.IsFinite(pt.X)&&double.IsFinite(pt.Y)
            &&pt.Y>=-2&&pt.Y+element.ActualHeight<=root.ActualHeight+3
            &&pt.X>=-2&&pt.X+element.ActualWidth<=root.ActualWidth+3;
    }
    private static Control? FirstControl(DependencyObject root)
    {
        if(root is Button or TextBox or PasswordBox or ComboBox or CheckBox)
        {
            var control=(Control)root;
            if(control.IsVisible && control.IsEnabled && control.Focusable
               &&control.ActualWidth>0 &&control.ActualHeight>0)
                return control;
        }
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            if(FirstControl(VisualTreeHelper.GetChild(root,i)) is { } child)
                return child;
        return null;
    }
    private static StackPanel[] WizardPanels(MainWindow owner)=>new[]{
        owner.WizardConnectionPanel,owner.WizardIdentityPanel,
        owner.WizardSignInPanel,owner.WizardVerifyPanel,
        owner.WizardPreparePanel,owner.WizardReadyPanel
    };

    public static Report Run()
    {
        var owner=new MainWindow(skipStartup:true)
        {
            Width=910,Height=512,WindowState=WindowState.Normal,
            ShowInTaskbar=false,ShowActivated=false,
            Left=-10000,Top=-10000
        };
        var scenes=new List<Scenario>();
        try
        {
            owner.Show();owner.UpdateLayout();
            var sequence=new[]{
                LauncherR187ResizePolicy.Primary[0],
                LauncherR187ResizePolicy.Primary[2],
                LauncherR187ResizePolicy.Primary[1],
                LauncherR187ResizePolicy.SecondaryCompact,
                LauncherR187ResizePolicy.Primary[0]
            };
            var tabs=owner.MainTabs.Items.OfType<TabItem>().ToArray();
            var warning=string.Join(" ",Enumerable.Repeat(
                "Read each independent private server verification warning carefully.",145));
            var header=string.Join(" ",Enumerable.Repeat(
                "Translated launcher workspace title",5));
            var subtitle=string.Join(" ",Enumerable.Repeat(
                "Guided private setup is available without external sign-in.",8));
            var status=string.Join(" ",Enumerable.Repeat(
                "Long localized native status does not authorize an operation.",22));
            // No credential field is ever assigned, read or serialized here.
            owner.WizardPrepareExplanation.Text=warning;
            owner.WizardReadyNext.Text=warning;
            owner.ServerInspectionDetails.Text=warning;

            foreach(var p in sequence)
            {
                owner.ArrangeOriginalLogicalSurfaceForQa(p.WidthDip,p.HeightDip);
                var root=owner.WorkbenchRoot;
                var selected=0;
                var wrapped=0;
                var safeB=0;
                foreach(var tab in tabs)
                {
                    owner.MainTabs.SelectedItem=tab;
                    root.UpdateLayout();
                    if(tab.IsSelected&&ReferenceEquals(owner.MainTabs.SelectedContent,tab.Content)
                       &&tab.Content is FrameworkElement element
                       &&element.IsVisible&&element.ActualWidth>1
                       &&element.ActualHeight>1)selected++;
                    owner.WorkspaceTitle.Text=header;
                    owner.WorkspaceSubtitle.Text=subtitle;
                    root.UpdateLayout();
                    if(owner.WorkspaceTitle.TextWrapping==TextWrapping.Wrap
                       &&owner.WorkspaceSubtitle.TextWrapping==TextWrapping.Wrap
                       &&owner.WorkspaceTitle.ActualHeight>20
                       &&owner.WorkspaceSubtitle.ActualHeight>25)
                        wrapped++;
                    var history=owner.ControllerBackHistoryDepthForQa;
                    owner.OpenTaskHubForQa();
                    owner.ControllerActionForQa(LauncherPadAction.Back);
                    if(owner.AllTasksOverlay.Visibility!=Visibility.Visible
                       &&owner.MainTabs.SelectedItem==tab
                       &&owner.ControllerBackHistoryDepthForQa==history)
                        safeB++;
                }
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                root.UpdateLayout();
                var aHistory=owner.ControllerBackHistoryDepthForQa;
                owner.OpenTaskHubForQa();
                root.UpdateLayout();
                // Real WPF button must be measured before the synthetic
                // controller A pulse; a fresh overlay can still be unloaded.
                owner.SetControllerFocusForQa(owner.HubCloseButton);
                root.UpdateLayout();
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                var safeA=owner.AllTasksOverlay.Visibility!=Visibility.Visible
                    &&owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.ControllerBackHistoryDepthForQa==aHistory;
                owner.MainTabs.SelectedItem=owner.ClientTab;
                owner.ClientInspectionLabel.Text=status;
                root.UpdateLayout();
                var client=owner.ClientInspectionLabel.TextWrapping==TextWrapping.Wrap
                    &&owner.ClientInspectionLabel.ActualHeight>15;
                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                owner.ReleasesStatus.Text=status;
                root.UpdateLayout();
                var releases=owner.ReleasesStatus.TextWrapping==TextWrapping.Wrap
                    &&owner.ReleasesStatus.ActualHeight>15;
                owner.MainTabs.SelectedItem=owner.BackupsTab;
                owner.BackupLog.Text=status;
                root.UpdateLayout();
                var backups=owner.BackupLog.TextWrapping==TextWrapping.Wrap
                    &&owner.BackupLog.ActualHeight>15;
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                owner.AccountsLog.Text=status;
                root.UpdateLayout();
                var accounts=owner.AccountsLog.TextWrapping==TextWrapping.Wrap
                    &&owner.AccountsLog.ActualHeight>15;
                owner.MainTabs.SelectedItem=owner.SettingsTab;
                owner.SettingsVersionLabel.Text=status;
                root.UpdateLayout();
                var settings=owner.SettingsVersionLabel.TextWrapping==TextWrapping.Wrap
                    &&owner.SettingsVersionLabel.ActualHeight>15;

                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.SetWizardStepForQa(0);
                root.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerPlatform);
                var panels=WizardPanels(owner);
                var visited=new HashSet<int>();
                var safePanelFocus=0;
                var exclusive=true;
                var actionsReachable=true;
                var firstUnreachableStep=-1;
                var firstActionBottom=0d;
                var firstHeaderHeight=0d;
                var stepOrder=new[]{0,1,2,3,4,5,4,2,1,0};
                foreach(var step in stepOrder)
                {
                    owner.SetWizardStepForQa(step);
                    owner.WizardStepLabel.Text=header;
                    owner.WizardStepDescription.Text=subtitle;
                    root.UpdateLayout();
                    owner.RecoverWizardFocusForQa();
                    root.UpdateLayout();
                    visited.Add(step);
                    exclusive &=panels.Count(x=>x.Visibility==Visibility.Visible)==1
                        &&panels[step].Visibility==Visibility.Visible
                        &&owner.WizardStepForQa==step;
                    if(owner.IsCurrentWizardFocusWithinForQa(panels[step]))
                        safePanelFocus++;
                    // The original SSH verification gate deliberately
                    // hides Continue on step 3. Focus the currently authorized
                    // visible Verify SSH action, never fabricate readiness.
                    Control permittedAction=owner.WizardNextButton.IsVisible
                        ?owner.WizardNextButton:owner.WizardReconnectButton;
                    owner.RevealFocusForQa(permittedAction);
                    root.UpdateLayout();
                    var buttonInside=Inside(permittedAction,root);
                    if(!buttonInside && firstUnreachableStep<0)
                    {
                        firstUnreachableStep=step;
                        firstActionBottom=permittedAction.TranslatePoint(
                            new Point(0,permittedAction.ActualHeight),root).Y;
                        firstHeaderHeight=owner.WorkspaceTitle.ActualHeight+
                            owner.WorkspaceSubtitle.ActualHeight;
                    }
                    actionsReachable &=buttonInside;
                    // Restore a safe original field before changing page;
                    // a previously hidden panel must never retain D-pad focus.
                    if(FirstControl(panels[step]) is { } field)
                        owner.SetControllerFocusForQa(field);
                    root.UpdateLayout();
                }

                owner.SetWizardStepForQa(4);
                root.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerStaging);
                root.UpdateLayout();
                var wizard=owner.WizardPanelViewport;
                var expectedCap=LauncherR187ResizePolicy.Cap(p);
                var bounded=double.IsPositiveInfinity(expectedCap)
                    ?double.IsPositiveInfinity(wizard.MaxHeight)
                    :Math.Abs(wizard.MaxHeight-expectedCap)<1;
                var sameStepPreserved=true;
                if(wizard.ScrollableHeight>80)
                {
                    wizard.ScrollToVerticalOffset(Math.Min(120,wizard.ScrollableHeight));
                    root.UpdateLayout();
                    var before=wizard.VerticalOffset;
                    owner.SetWizardStepForQa(4);
                    root.UpdateLayout();
                    sameStepPreserved=Math.Abs(wizard.VerticalOffset-before)<3;
                }
                var changedStepReset=true;
                owner.SetWizardStepForQa(3);
                root.UpdateLayout();
                owner.RecoverWizardFocusForQa();
                root.UpdateLayout();
                changedStepReset=wizard.VerticalOffset<=3;
                owner.SetWizardStepForQa(4);
                root.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerStaging);
                owner.ControllerActionForQa(LauncherPadAction.Back);
                var bReturns=owner.WizardStepForQa==3
                    &&owner.ServersTab.IsSelected;
                // The original 910x512 compact viewer is the secondary
                // stress path; controller focus must reveal the action.
                Control finalAction=owner.WizardNextButton.IsVisible
                    ?owner.WizardNextButton:owner.WizardReconnectButton;
                owner.RevealFocusForQa(finalAction);
                root.UpdateLayout();
                actionsReachable &=Inside(finalAction,root);
                var privileged=!owner.StagePackageButton.IsEnabled
                    &&!owner.ServiceStartButton.IsEnabled
                    &&!owner.ServiceRestartButton.IsEnabled;
                scenes.Add(new Scenario(p.ScalePercent,p.WidthDip,p.HeightDip,
                    selected,wrapped,safeB,safeA,visited.Count,safePanelFocus,
                    exclusive,sameStepPreserved,changedStepReset,bReturns,
                    actionsReachable,bounded,client,releases,backups,accounts,
                    settings,privileged,firstUnreachableStep,
                    firstActionBottom,firstHeaderHeight));
            }
        }
        finally{owner.Close();}
        return new Report(scenes.Count==5&&scenes.All(s=>
            s.SelectedOriginalWorkspaces==8
            &&s.WrappedSharedHeaders==8
            &&s.SafeOverlayBClosures==8
            &&s.SafeOverlayAClosure
            &&s.SixWizardStepsVisited==6
            &&s.SafeStepPanelFocusTransitions>=8
            &&s.OriginalWizardPanelsExclusive
            &&s.SameStepPreservesScroll
            &&s.ChangedStepResetsScroll
            &&s.NativeBReturnsOneStep
            &&s.WizardAvailableActionReachable
            &&s.BoundedInnerWizard
            &&s.LongClientWrapped&&s.LongReleaseWrapped
            &&s.LongBackupsWrapped&&s.LongAccountsWrapped
            &&s.LongSettingsWrapped&&s.NoPrivilegedActivation),
            true,3,1,5,8,scenes);
    }
}
