using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private LauncherServerStepFocusPolicy.Cue CurrentServerStepCue()
    {
        var cue=LauncherServerStepFocusPolicy.Evaluate(
            _wizardStep,_fingerprintPanelOpen,_advancedServerOpen);
        // In the existing advanced panel the next explicit action is
        // read-only status, not a mutation. Keep the selector available
        // when identity is unverified or a request is busy.
        if(_advancedServerOpen&&ServiceStatusButton is {IsEnabled:true}
            &&ServerAdvancedExpander is {IsExpanded:true})
            return new(nameof(ServiceStatusButton),"Focus Check status",
                "Focus the read-only status control. Press separately to query the selected service.");
        if(_wizardStep!=0||_fingerprintPanelOpen||_advancedServerOpen
            ||ServerHost is null||ServerUser is null)return cue;
        // Step 0 already asks for BOTH hostname and server username.
        // Focus the missing one, never initiate a network identity request.
        var next=LauncherR202QuickFocusPolicy.Server(
            ServerHost.Text,ServerUser.Text);
        return next.TargetName==nameof(ServerUser)
            ?new(nameof(ServerUser),"Focus server username",
                "The server address was entered locally. Enter the server SSH username; no sign-in has occurred.")
            :cue;
    }

    private Control ServerStepFocusControl()
    {
        var cue=CurrentServerStepCue();
        return cue.TargetName switch
        {
            nameof(ServerHost)=>ServerHost,
            nameof(ServerUser)=>ServerUser,
            nameof(WizardReadIdentityButton)=>WizardReadIdentityButton,
            nameof(ServerFingerprint)=>ServerFingerprint,
            nameof(ServerLoginPassword)=>ServerLoginPassword,
            nameof(WizardReconnectButton)=>WizardReconnectButton,
            nameof(ServerStaging)=>ServerStaging,
            nameof(WizardViewReleasesButton)=>WizardViewReleasesButton,
            nameof(ServerService)=>ServerService,
            nameof(ServiceStatusButton)=>ServiceStatusButton,
            _=>throw new InvalidOperationException("Unknown guided focus target.")
        };
    }

    private void RefreshServerStepFocusCue()
    {
        if(WizardFocusCurrentButton is null)return;
        var cue=CurrentServerStepCue();
        WizardFocusCurrentButton.Content=cue.ButtonLabel;
        WizardFocusCurrentButton.ToolTip=cue.Guidance;
    }

    private void FocusCurrentServerStep(object sender,RoutedEventArgs e)
    {
        if(MainTabs.SelectedItem!=ServersTab)MainTabs.SelectedItem=ServersTab;
        RefreshServerStepFocusCue();
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem!=ServersTab
                ||AllTasksOverlay.Visibility==Visibility.Visible)return;
            var target=ServerStepFocusControl();
            if(target.IsVisible && target.IsEnabled)
                FocusAndReveal(target);
        }), DispatcherPriority.Loaded);
    }

    // Test-only stage selection; never executes a server operation.
    internal void ShowFingerprintForQa()=>
        OpenFingerprintVerification(this,new RoutedEventArgs());
    internal void ShowAdvancedForQa()=>
        ToggleServerAdvanced(this,new RoutedEventArgs());
    internal string ServerStepCueTargetForQa=>CurrentServerStepCue().TargetName;
    internal bool ServerSshVerifiedForQa=>_serverSessionVerified;
}
