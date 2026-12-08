using System.Windows;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Source-built ORIGINAL native WPF settings and real ComboBox
/// switching on disposable hosted Windows CI at three streamed RP6 DPI
/// profiles. Synthetic outcomes only, no UAC helper, service restart,
/// network, owner Apollo/Sunshine, SSH, SOAP or updater execution.</summary>
public static class LauncherR215ProviderSwitchWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool UninspectedSunshineNotApollo,
        bool ApolloAndSunshineStatusesIsolated,
        bool CustomSunshineReadOnlyOnly,
        bool ApolloUacResultNotShownOnSunshine,
        bool SunshineRestartResultNotShownOnApollo,
        bool SwitchDuringUacDisablesBothActions,
        bool ExistingControllerFocusTouchTargets,
        bool NoServerOrPlayerAction);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool ProviderConfigurationModified,bool LiveProviderContacted,
        bool OwnerLauncherUpdated,bool PhysicalRp6Accepted,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||LauncherRuntimeChannel.IsRp6PortableQa
            ||!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("R215 original hosted standard WPF only.");
        var cases=new List<Scenario>();
        foreach(var dpi in new[]{100,125,150})
        {
            var win=new MainWindow(skipStartup:true)
            {
                Width=910,Height=512,Left=-10000,Top=-10000,
                ShowInTaskbar=false,ShowActivated=false,
                WindowState=WindowState.Normal
            };
            try
            {
                win.Show();
                win.MainTabs.SelectedItem=win.SettingsTab;
                var profile=win.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                win.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                win.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                win.WorkbenchRoot.Measure(new Size(1920,1080));
                win.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                win.WorkbenchRoot.UpdateLayout();
                void Idle()=>win.Dispatcher.Invoke(new Action(()=>{}),
                    DispatcherPriority.ApplicationIdle);
                var beforeServer=win.ServerLog.Text;
                var beforePlayer=win.AccountsLog.Text;
                static StreamingHostDiscovery.Snapshot Snapshot(
                    string provider,string state)=>
                    new(provider,state,state=="Current"?1:0,
                        state=="Current","Synthetic R215 in-memory original.");
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Apollo","Missing"));
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var apollo=win.StreamingDiscoveryStatus.Text.Contains("Apollo detected")
                    &&!win.StreamingDiscoveryStatus.Text.Contains("Sunshine detected")
                    &&win.RegisterStreamingButton.IsEnabled;
                win.StreamingProvider.SelectedIndex=1;
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var uninspected=win.StreamingDiscoveryStatus.Text.Contains(
                        "Sunshine: default app entries have not been inspected")
                    &&!win.StreamingDiscoveryStatus.Text.Contains("Apollo detected")
                    &&!win.RegisterStreamingButton.IsEnabled;
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Sunshine","Current"));
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var sunshine=win.StreamingDiscoveryStatus.Text.Contains("Sunshine detected")
                    &&!win.StreamingDiscoveryStatus.Text.Contains("Apollo detected")
                    &&!win.RegisterStreamingButton.IsEnabled;
                win.StreamingProvider.SelectedIndex=0;
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var isolated=apollo&&sunshine
                    &&win.StreamingDiscoveryStatus.Text.Contains("Apollo detected")
                    &&!win.StreamingDiscoveryStatus.Text.Contains("Sunshine detected")
                    &&win.RegisterStreamingButton.IsEnabled;
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Sunshine","Missing"),custom:true);
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var custom=win.StreamingDiscoveryStatus.Text.Contains(
                        "Custom apps.json is read-only")
                    &&!win.RegisterStreamingButton.IsEnabled;
                win.StreamingProvider.SelectedIndex=0;
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                custom=custom&&win.RegisterStreamingButton.IsEnabled
                    &&!win.StreamingDiscoveryStatus.Text.Contains("Custom apps.json is read-only");
                win.SetSyntheticProviderOutcomesForQa("Apollo",
                    "Apollo: registration verified in hosted fixture.","");
                win.StreamingProvider.SelectedIndex=1;
                Idle();
                var noApollo=!win.StreamingDiscoveryStatus.Text.Contains(
                    "Apollo: registration verified in hosted fixture.");
                win.StreamingProvider.SelectedIndex=0;
                Idle();
                noApollo=noApollo&&win.StreamingDiscoveryStatus.Text.Contains(
                    "Apollo: registration verified in hosted fixture.");
                win.SetSyntheticProviderOutcomesForQa("Sunshine","",
                    "Sunshine restart verified in hosted fixture.");
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var noSunshine=!win.StreamingRestartStatus.Text.Contains(
                    "Sunshine restart verified in hosted fixture.");
                win.StreamingProvider.SelectedIndex=1;
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                noSunshine=noSunshine&&win.StreamingRestartStatus.Text.Contains(
                    "Sunshine restart verified in hosted fixture.");
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Sunshine","Missing"));
                win.SetSyntheticStreamingRegistrationBusyForQa(true);
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                var busy=!win.RegisterStreamingButton.IsEnabled
                    &&!win.RestartStreamingHostButton.IsEnabled;
                win.StreamingProvider.SelectedIndex=0;
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                busy=busy&&!win.RegisterStreamingButton.IsEnabled
                    &&!win.RestartStreamingHostButton.IsEnabled;
                win.SetSyntheticStreamingRegistrationBusyForQa(false);
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Apollo","Missing"));
                win.ApplySyntheticStreamingActionStateForQa(false);
                win.RegisterStreamingButton.Focus();
                Idle();
                var touch=win.RegisterStreamingButton.MinHeight>=44
                    &&win.RestartStreamingHostButton.MinHeight>=44
                    &&win.RegisterStreamingButton.Focusable
                    &&win.RestartStreamingHostButton.Focusable;
                cases.Add(new(dpi,uninspected,isolated,custom,noApollo,
                    noSunshine,busy,touch,
                    win.ServerLog.Text==beforeServer
                    &&win.AccountsLog.Text==beforePlayer));
            }
            finally{win.Close();}
        }
        return new Report(cases.Count==3&&cases.All(x=>
            x.UninspectedSunshineNotApollo
            &&x.ApolloAndSunshineStatusesIsolated
            &&x.CustomSunshineReadOnlyOnly
            &&x.ApolloUacResultNotShownOnSunshine
            &&x.SunshineRestartResultNotShownOnApollo
            &&x.SwitchDuringUacDisablesBothActions
            &&x.ExistingControllerFocusTouchTargets
            &&x.NoServerOrPlayerAction),
            true,false,false,false,false,cases);
    }
}
