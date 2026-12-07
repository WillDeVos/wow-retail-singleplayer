using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace WoWRetailLauncher.Services;

// Source-built original WPF first-run shortcuts and native controller A,
// synthetic-only: no client, service, network or account requests.
public static class LauncherR201FirstRunWpfProbe
{
    public sealed record Case(int DpiPercent,bool NativeOriginalWpf,
        bool FirstRunSummaryVisible,bool ServerStepVisible,
        bool PlayerStepVisible,bool ServerShortcutTouchSized,
        bool PlayerShortcutTouchSized,
        bool ControllerAOpensServerWithoutNetwork,
        bool ControllerAOpensPlayersWithoutNetwork,bool NoAccountAction,
        bool NoClippedDuplicateReadinessSection,
        bool DesktopReadinessPreserved,
        bool R202EmptyServerHostFocusedByControllerA,
        bool R202MissingSshUserFocusedByControllerA,
        bool R202MissingSoapAdminFocusedByControllerA,
        bool R202MissingSoapPasswordFocusedByControllerA,
        bool R202OrphanStatusVisibleButRecoveryCommandHidden,
        bool R202OrphanDiagnosticDisappearsWhenFixtureRemoved);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Case> Cases);
    public static Report Run()
    {
        var outcomes=new List<Case>();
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
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                var profile=owner.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                owner.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                owner.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                owner.WorkbenchRoot.Measure(new Size(1920,1080));
                owner.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                owner.WorkbenchRoot.UpdateLayout();
                owner.ServerHost.Text="";
                owner.ServerUser.Text="";
                owner.SoapUsername.Text="";
                owner.SoapPassword.Clear();
                owner.RefreshFirstRunTasksForQa();
                var summary=owner.FirstRunTaskSummary.IsVisible
                    &&owner.FirstRunTaskSummary.Text.Contains("Server setup")
                    &&owner.FirstRunTaskSummary.Text.Contains("Players");
                var server=owner.FirstRunServerStep.IsVisible
                    &&owner.FirstRunServerStep.Text.Contains("hostname")
                    &&owner.OverviewServerShortcut.Content.ToString()=="Set up private server";
                var player=owner.FirstRunPlayerStep.IsVisible
                    &&owner.FirstRunPlayerStep.Text.Contains("SOAP");
                bool RectVisible(Control button)
                {
                    if(!button.IsVisible||button.ActualHeight<44)return false;
                    var pt=button.TransformToAncestor(owner.WorkbenchRoot)
                        .Transform(new Point(0,0));
                    return pt.X>=0&&pt.Y>=0
                        &&pt.X+button.ActualWidth<=owner.WorkbenchRoot.RenderSize.Width+2
                        &&pt.Y+button.ActualHeight<=owner.WorkbenchRoot.RenderSize.Height+2;
                }
                var serverTouch=RectVisible(owner.OverviewServerShortcut);
                var playerTouch=RectVisible(owner.OverviewPlayersShortcut);
                var log=owner.AccountsLog.Text;
                owner.SetControllerFocusForQa(owner.OverviewServerShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var serverNav=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.ServerHost.IsVisible;
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                owner.SetControllerFocusForQa(owner.OverviewPlayersShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var playerNav=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.SoapUsername.IsVisible;
                var noClipped=owner.OverviewReadinessDetails.Visibility==Visibility.Collapsed;
                string FocusViaA(System.Windows.Controls.Button action)
                {
                    owner.MainTabs.SelectedItem=owner.OverviewTab;
                    owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                    owner.SetControllerFocusForQa(action);
                    owner.ControllerActionForQa(LauncherPadAction.Activate);
                    owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                    return owner.ControllerFocusedControlNameForQa??"";
                }
                owner.ServerHost.Text="";
                owner.ServerUser.Text="";
                var hostNext=FocusViaA(owner.OverviewServerShortcut)==nameof(owner.ServerHost)
                    &&owner.MainTabs.SelectedItem==owner.ServersTab;
                owner.ServerHost.Text="server.example.invalid";
                owner.ServerUser.Text="";
                var sshNext=FocusViaA(owner.OverviewServerShortcut)==nameof(owner.ServerUser)
                    &&owner.MainTabs.SelectedItem==owner.ServersTab;
                owner.SoapUsername.Text="";
                owner.SoapPassword.Clear();
                var soapNext=FocusViaA(owner.OverviewPlayersShortcut)==nameof(owner.SoapUsername)
                    &&owner.MainTabs.SelectedItem==owner.AccountsTab;
                owner.SoapUsername.Text="synthetic_admin";
                owner.SoapPassword.Clear();
                var secretNext=FocusViaA(owner.OverviewPlayersShortcut)==nameof(owner.SoapPassword)
                    &&owner.MainTabs.SelectedItem==owner.AccountsTab;
                var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                    ||string.IsNullOrWhiteSpace(temp))
                    throw new InvalidOperationException("R202 orphan WPF UI acceptance hosted Windows only.");
                var fixture=System.IO.Path.Combine(temp,"r202-native-orphan-ui-"
                    +Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(fixture);
                var orphanVisible=false;
                var orphanGone=false;
                try
                {
                    var fake=System.IO.Path.Combine(fixture,"disposable-synthetic.exe");
                    var journal=NativeUpdateRecovery.JournalFor(fake);
                    var fragment=journal+".writing-incomplete";
                    File.WriteAllText(fragment,"{synthetic untrusted fragment}");
                    owner.MainTabs.SelectedItem=owner.ReleasesTab;
                    owner.RefreshNativeRecoveryForQa(journal);
                    owner.WorkbenchRoot.UpdateLayout();
                    orphanVisible=owner.NativeOrphanCopyDiagnostic.IsVisible
                        && owner.NativeOrphanCopyDiagnostic.ActualHeight>=44
                        && owner.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed
                        && owner.NativeRecoveryGuidance.Text.Contains("orphaned")
                        && !owner.NativeRecoveryGuidance.Text.Contains(fixture);
                    File.Delete(fragment); // synthetic hosted fixture only
                    owner.RefreshNativeRecoveryForQa(journal);
                    orphanGone=owner.NativeOrphanCopyDiagnostic.Visibility==Visibility.Collapsed
                        && owner.NativeRecoveryGuidance.Visibility==Visibility.Collapsed;
                }
                finally{Directory.Delete(fixture,recursive:true);}
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.SetRp6ReadableForQa(1920,1080,dpi/100.0,false);
                var desktopRestored=owner.OverviewReadinessDetails.Visibility==Visibility.Visible;
                outcomes.Add(new(dpi,owner.MainTabs.Items.Count==8,summary,
                    server,player,serverTouch,playerTouch,serverNav,playerNav,
                    owner.AccountsLog.Text==log,noClipped,desktopRestored,
                    hostNext,sshNext,soapNext,secretNext,orphanVisible,orphanGone));
            }
            finally{owner.Close();}
        }
        return new(outcomes.Count==3&&outcomes.All(c=>
            c.NativeOriginalWpf&&c.FirstRunSummaryVisible
            &&c.ServerStepVisible&&c.PlayerStepVisible
            &&c.ServerShortcutTouchSized&&c.PlayerShortcutTouchSized
            &&c.ControllerAOpensServerWithoutNetwork
            &&c.ControllerAOpensPlayersWithoutNetwork&&c.NoAccountAction
            &&c.NoClippedDuplicateReadinessSection
            &&c.DesktopReadinessPreserved
            &&c.R202EmptyServerHostFocusedByControllerA
            &&c.R202MissingSshUserFocusedByControllerA
            &&c.R202MissingSoapAdminFocusedByControllerA
            &&c.R202MissingSoapPasswordFocusedByControllerA
            &&c.R202OrphanStatusVisibleButRecoveryCommandHidden
            &&c.R202OrphanDiagnosticDisappearsWhenFixtureRemoved),
            true,false,false,outcomes);
    }
}
