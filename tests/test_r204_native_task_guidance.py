"""Original R204 read-only WPF setup-progress and remote-SSH-first acceptance."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class OriginalR204(unittest.TestCase):
 def test_source_pinned_candidate_and_historical_verifier(self):
  self.assertIn("<Version>0.3.16</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn('0.3.16-native-preview',read("native-launcher/Models/LauncherModels.cs"))
  self.assertIn('v0.3.13-native-preview',read("tools/r204_verify_candidate.py"))
  self.assertIn('v0.3.12-native-preview',read("tools/r203_verify_candidate.py"))
 def test_diagnostics_accept_only_boolean_completeness_without_identity(self):
  source=read("native-launcher/Services/LauncherR204TaskDiagnosticPolicy.cs")
  for term in ('string Summary','ServerStatus','PlayerStatus',
    'bool serverHostEntered','bool serverUsernameEntered',
    'bool sshVerifiedThisSession','bool remotePlayerMode',
    'bool administratorFieldsValid','bool playerFieldsValid','bool playerBusy',
    'not a game-login or compatibility test','no account request sent',
    'SSH not verified this session','request in progress','PlayerReviewServer'):
   self.assertIn(term,source)
  for forbidden in ('File.Read','HttpClient','Process.Start','Clipboard.SetText',
   'password.Trim','PasswordBox','Settings.Save','ServerHost.Text','SoapPassword.Password'):
   self.assertNotIn(forbidden,source)
 def test_actual_overview_status_is_visible_reactive_and_redacted(self):
  src=read("native-launcher/MainWindow.xaml.cs")
  for term in ('var status=LauncherR204TaskDiagnosticPolicy.Evaluate(',
   'var readiness=CurrentPlayerFormReview();',
   'readiness.AdminReady,readiness.PlayerReady,_playerActionBusy',
   'FirstRunTaskSummary.Text=status.Summary',
   'FirstRunTaskSummary.ToolTip=review.Summary',
   'RefreshServerStepFocusCue();',
   'RefreshFirstRunTaskGuidance();'):
   self.assertIn(term,src)
  self.assertIn('|| ServerUser is null || SoapUsername is null',src)
  self.assertIn('|| PlayerPassword is null || UseRemoteAccounts is null',src)
 def test_original_player_remote_ssh_first_never_submits(self):
  src=read("native-launcher/MainWindow.PlayerUsability.cs")
  for term in ('CurrentPlayerNextCue()','UseRemoteAccounts.IsChecked!=true',
    '|| _serverSessionVerified','nameof(PlayerReviewServer)',
    '"Next: review server SSH"',
    'Remote player access needs session-verified SSH',
    'nameof(PlayerReviewServer)=>PlayerReviewServer',
    'No connection has been made.',
    'RefreshFirstRunTaskGuidance();'):
   self.assertIn(term,src)
  self.assertIn('if(!cue.Enabled || UseRemoteAccounts.IsChecked!=true',src)
  self.assertIn('PlayerTransportVerifiedForAction()',src)
  self.assertIn('result.CanList&&transportReady',src)
  self.assertIn('result.CanMutate&&transportReady',src)
  handler=read("native-launcher/MainWindow.xaml.cs")
  self.assertIn('if(_playerActionBusy || !PlayerTransportVerifiedForAction()',handler)
  self.assertIn('if (MainTabs.SelectedItem==AccountsTab) RefreshPlayerFormReadiness();',handler)
 def test_server_wizard_step_zero_uses_real_next_missing_input(self):
  src=read("native-launcher/MainWindow.ServerGuidedFocus.cs")
  for term in ('if(_wizardStep!=0||_fingerprintPanelOpen||_advancedServerOpen',
   'LauncherR202QuickFocusPolicy.Server(', 'ServerHost.Text,ServerUser.Text',
   'nameof(ServerUser)=>ServerUser','"Focus server username"',
   'no sign-in has occurred'):
   self.assertIn(term,src)
 def test_native_wpf_three_dpi_real_a_b_local_remote_and_no_secrets(self):
  src=read("native-launcher/Services/LauncherR204LiveTaskWpfProbe.cs")
  for term in ('new[]{100,125,150}','new MainWindow(skipStartup:true)',
   'SetRp6ReadableForQa','LauncherPadAction.Activate','LauncherPadAction.Back',
   'ServerHostnameLiveRefresh','ServerUsernameLiveRefresh',
   'RemoteSshGateStatusLive','RemoteSshGateGuidedControl',
   'RemoteUnverifiedAccountButtonsStayDisabled',
   'ControllerAOpensPlayersAndFocusesServerReview',
   'ControllerAOnNextFieldFocusesButNeverSubmits',
   'RemoteReviewFocusesMissingSshUsername',
   'ServerWizardStepZeroFocusesMissingUsername',
   'ControllerBReturnsPlayersThenOverview',
   'LocalModeResumesOriginalPlayerNextRequiredField',
   'LocallyReadyNeverClaimsAccountCreated',
   'LocalAccountActionsAvailableOnlyAfterValidInputs',
   'BusyDisablesPlayerShortcuts',
   'NonsecretStatusNeverEchoesUserFields',
   'OverviewTaskStatusFullyWithinViewport',
   'DesktopStatusAvailableAfterScaleSwitch',
   'NoServerOrAccountAction','OriginalInMemoryCredentialsPreserved'):
   self.assertIn(term,src)
  self.assertIn('owner.SoapPassword.Clear();',src)
  self.assertNotIn('HttpClient',src)
  self.assertNotIn('Process.Start',src)
 def test_existing_original_player_actions_still_explicit_approval(self):
  src=read("native-launcher/MainWindow.xaml.cs")
  self.assertIn('if (ConfirmApproval(',src)
  self.assertIn('if(!BeginPlayerAction(requiresPlayer:true))return;',src)
  self.assertIn('AccountConnection()',src)
  self.assertIn('PlayerAccounts.ValidatePlayer(',read("native-launcher/MainWindow.PlayerUsability.cs"))
 def test_original_visual_safety_no_new_buttons_or_mutated_protected_renderers(self):
  w=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  self.assertTrue(any(x.attrib.get("Name")=="OverviewPlayersShortcut" for x in w.iter()))
  self.assertTrue(any(x.attrib.get("Name")=="FirstRunTaskSummary" for x in w.iter()))
  self.assertEqual(read("native-launcher/Services/LauncherR195OffscreenWpfProbe.cs").count(
   '"09-desktop-overview"'),1)
  self.assertIn('10-updates-orphan-diagnostic.png',
    read("native-launcher/Services/LauncherR203OrphanOffscreenProbe.cs"))
 def test_ci_requires_actual_three_dpi_and_all_ten_original_png_hashes(self):
  yml=read(".github/workflows/r204-native-task-guidance-fullhd.yml")
  for term in ('engineering/r204-native-task-guidance-20261207',
    'tests.test_r204_native_task_guidance',
    'tests/r204-live-task/R204.Tests.csproj',
    '--r204-live-task-report',
    'RemoteSshGateStatusLive',
    'ServerWizardStepZeroFocusesMissingUsername',
    'OverviewTaskStatusFullyWithinViewport',
    'tools/r195_verify_screenshots.py',
    'tools/r203_verify_orphan_screenshot.py',
    'tools/r204_verify_candidate.py',
    '--r195-offscreen-original-wpf-screenshots',
    '--r203-orphan-original-wpf-screenshot',
    'v0.3.13-native-preview','retention-days: 30'):
   self.assertIn(term,yml)
  self.assertNotIn('gh release create',yml)
  self.assertNotIn('Start-Service',yml)
 def test_historical_native_r194_now_requires_real_remote_ssh_gate(self):
  src=read("native-launcher/Services/LauncherR194PlayerUxProbe.cs")
  self.assertIn('SSH has not been verified this session',src)
  self.assertIn('!owner.PlayerListEnabledForQa',src)
  self.assertIn('!owner.PlayerMutationsEnabledForQa',src)
  self.assertIn('!owner.CreatePlayerAccountButton.IsEnabled',src)
  self.assertIn('!owner.ResetPlayerPasswordButton.IsEnabled',src)
 def test_hosted_wpf_entrypoint_is_not_an_owner_install_action(self):
  src=read("native-launcher/App.xaml.cs")
  self.assertIn('--r204-live-task-report',src)
  self.assertIn('R204LiveTaskWpfProbe.Run()',src)
  self.assertIn('GITHUB_ACTIONS',src)
  self.assertIn('RUNNER_TEMP',src)
 def test_readonly_policy_compiles_original_shared_sources(self):
  project=read("tests/r204-live-task/R204.Tests.csproj")
  self.assertIn('LauncherR204TaskDiagnosticPolicy.cs',project)
  self.assertIn('LauncherR198PlayerNextFieldPolicy.cs',project)
  self.assertIn('LauncherPlayerReadinessPolicy.cs',project)
  src=read("tests/r204-live-task/Program.cs")
  for term in ('remote unverified first navigates to server',
    'remote guard visible','no premature account ready',
    'original player command remains separate',
    'diagnostic has no raw usernames/hostnames or passwords'):
   self.assertIn(term,src)
  self.assertNotIn('NativeUpdateRecovery.Recover(',src)
if __name__=="__main__":unittest.main()
