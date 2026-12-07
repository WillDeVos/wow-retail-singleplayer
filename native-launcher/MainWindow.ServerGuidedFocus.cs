using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private LauncherServerStepFocusPolicy.Cue CurrentServerStepCue()=>
        LauncherServerStepFocusPolicy.Evaluate(_wizardStep,_fingerprintPanelOpen,_advancedServerOpen);

    private Control ServerStepFocusControl()
    {
        var cue=CurrentServerStepCue();
        return cue.TargetName switch
        {
            nameof(ServerHost)=>ServerHost,
            nameof(WizardReadIdentityButton)=>WizardReadIdentityButton,
            nameof(ServerFingerprint)=>ServerFingerprint,
            nameof(ServerLoginPassword)=>ServerLoginPassword,
            nameof(WizardReconnectButton)=>WizardReconnectButton,
            nameof(ServerStaging)=>ServerStaging,
            nameof(WizardViewReleasesButton)=>WizardViewReleasesButton,
            nameof(ServerService)=>ServerService,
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
            if(MainTabs.SelectedItem!=ServersTab)return;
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
