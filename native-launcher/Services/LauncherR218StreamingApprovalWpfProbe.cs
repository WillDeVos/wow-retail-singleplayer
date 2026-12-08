using System.Windows;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Actual original .NET 10/WPF Settings RP6 three-DPI
/// provider-selection and post-approval STALE UAC refusal. In-memory synthetic
/// typed snapshots only: no UAC, provider files, service restarts, network,
/// downloads, launcher updates, DELL, or remote server/player actions.</summary>
public static class LauncherR218StreamingApprovalWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool MissingStillAllowed,bool AlreadyCurrentAvoidsDuplicateUac,
        bool StaleAndUnreadableBlocked,bool ProviderSwitchRefusesOriginalUac,
        bool RestartNoLongerReadyBlocksUac,bool CustomReadOnlyNeverElevates,
        bool OriginProviderStatusDoesNotLeak,bool OriginalTouchAndControllerRemain,
        bool NoExecutableOrServerPlayerAction);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool ProviderConfigurationModified,bool LiveProviderContacted,
        bool OwnerLauncherUpdated,bool PhysicalRp6Accepted,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||LauncherRuntimeChannel.IsRp6PortableQa
           ||!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("R218 original hosted WPF only.");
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
                var server=win.ServerLog.Text;
                var player=win.AccountsLog.Text;
                static StreamingHostDiscovery.Snapshot Snapshot(
                    string provider,string state)=>new(provider,state,
                        state=="Current"?1:0,state=="Current",
                        "Hosted synthetic R218 provider.");
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Apollo","Missing"));
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var allowed=win.RegisterStreamingButton.IsEnabled
                    &&win.PresentSyntheticStreamingApprovalRecheckForQa(
                        "Apollo",false,"Missing","Missing");
                var current=!win.PresentSyntheticStreamingApprovalRecheckForQa(
                    "Apollo",false,"Missing","AlreadyCurrent");
                Idle();
                current=current&&win.StreamingDiscoveryStatus.Text.Contains(
                    "No Windows UAC requested",StringComparison.Ordinal)
                    &&win.StreamingDiscoveryStatus.Text.Contains("AlreadyCurrent");
                var stale=true;
                foreach(var changed in new[]{"Stale","Ambiguous","Unavailable"})
                {
                    stale&=!win.PresentSyntheticStreamingApprovalRecheckForQa(
                        "Apollo",false,"Missing",changed);
                    Idle();
                    stale&=win.StreamingDiscoveryStatus.Text.Contains(
                        "No Windows UAC requested",StringComparison.Ordinal);
                }
                // Provider focus/selection can change while a modal is shown:
                // never reinterpret Apollo approval as Sunshine approval.
                var switchBlocked=!win.PresentSyntheticStreamingApprovalRecheckForQa(
                    "Apollo",false,"Missing","Missing",sameProvider:false);
                Idle();
                switchBlocked=switchBlocked&&win.StreamingDiscoveryStatus.Text.Contains(
                    "provider changed",StringComparison.OrdinalIgnoreCase);
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Sunshine","Current"));
                Idle();
                var isolated=!win.StreamingDiscoveryStatus.Text.Contains(
                    "Apollo: Selected streaming provider changed",
                    StringComparison.OrdinalIgnoreCase);
                win.StreamingProvider.SelectedIndex=0;
                Idle();
                isolated=isolated&&win.StreamingDiscoveryStatus.Text.Contains(
                    "Apollo: Selected streaming provider changed",
                    StringComparison.OrdinalIgnoreCase);
                var custom=!win.PresentSyntheticStreamingApprovalRecheckForQa(
                    "Apollo",false,"Missing","Missing",custom:true);
                Idle();
                custom=custom&&win.StreamingDiscoveryStatus.Text.Contains(
                    "read-only",StringComparison.OrdinalIgnoreCase);
                var restart=!win.PresentSyntheticStreamingApprovalRecheckForQa(
                    "Apollo",true,"Ready","NotRunning");
                Idle();
                restart=restart&&win.StreamingRestartStatus.Text.Contains(
                    "No Windows UAC restart requested",StringComparison.Ordinal);
                restart=restart&&win.PresentSyntheticStreamingApprovalRecheckForQa(
                    "Apollo",true,"Ready","Ready")
                    &&!win.PresentSyntheticStreamingApprovalRecheckForQa(
                        "Apollo",true,"Ready","Ready",sameProvider:false);
                win.StreamingProvider.SelectedIndex=1;
                Idle();
                isolated=isolated&&!win.StreamingRestartStatus.Text.Contains(
                    "Apollo: Selected streaming provider changed",
                    StringComparison.OrdinalIgnoreCase);
                win.StreamingProvider.SelectedIndex=0;
                win.RegisterStreamingButton.Focus();
                Idle();
                var touch=win.RegisterStreamingButton.MinHeight>=44
                    &&win.RestartStreamingHostButton.MinHeight>=44
                    &&win.RegisterStreamingButton.Focusable
                    &&win.RestartStreamingHostButton.Focusable;
                cases.Add(new(dpi,allowed,current,stale,switchBlocked,restart,
                    custom,isolated,touch,
                    win.ServerLog.Text==server&&win.AccountsLog.Text==player));
            }
            finally{win.Close();}
        }
        return new Report(cases.Count==3&&cases.All(s=>
            s.MissingStillAllowed&&s.AlreadyCurrentAvoidsDuplicateUac
            &&s.StaleAndUnreadableBlocked&&s.ProviderSwitchRefusesOriginalUac
            &&s.RestartNoLongerReadyBlocksUac&&s.CustomReadOnlyNeverElevates
            &&s.OriginProviderStatusDoesNotLeak
            &&s.OriginalTouchAndControllerRemain
            &&s.NoExecutableOrServerPlayerAction),
            true,false,false,false,false,cases);
    }
}
