"""R202 source and original WPF safeguards. No live services or owner installs."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class R202Native(unittest.TestCase):
 def test_candidate_exact_version_and_historical_pin(self):
  self.assertIn("<Version>0.3.15</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn('0.3.15-native-preview',read("native-launcher/Models/LauncherModels.cs"))
  self.assertIn('v0.3.11-native-preview',read("tools/r202_verify_candidate.py"))
  self.assertIn('v0.3.10-native-preview',read("tools/r201_verify_candidate.py"))
 def test_first_run_shortcuts_reuse_original_server_and_soap_cues(self):
  src=read("native-launcher/MainWindow.PlayerUsability.cs")
  for term in ('private void OpenQuickServer(','private void OpenQuickPlayers(',
    'LauncherR202QuickFocusPolicy.Server(','ServerHost.Text,ServerUser.Text',
    'SetWizardStep(0);','(Control)ServerUser:ServerHost;',
    'CurrentPlayerNextCue()','PlayerNextControl(cue.TargetName)',
    'if(_playerActionBusy)return;','FocusAndReveal(target);'):
   self.assertIn(term,src)
  self.assertNotIn('HttpClient',src)
  self.assertNotIn('Process.Start(',src)
  self.assertNotIn('NativeUpdateRecovery.Recover(',src)
 def test_first_run_server_focus_policy_is_readonly(self):
  source=read("native-launcher/Services/LauncherR202QuickFocusPolicy.cs")
  for term in ('Cue Server(','string? host','string? user','"ServerHost"',
     '"ServerUser"','no connection','no sign-in','before explicitly signing in'):
   self.assertIn(term,source)
  self.assertNotIn('File.',source)
  self.assertNotIn('HttpClient',source)
 def test_wpf_orphan_copy_only_touch_button_and_events(self):
  x=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  buttons=[n for n in x.iter() if n.attrib.get("Name")=="NativeOrphanCopyDiagnostic"]
  self.assertEqual(len(buttons),1)
  b=buttons[0]
  self.assertEqual(b.attrib["Click"],"CopyOrphanedUpdateDiagnostic")
  self.assertEqual(b.attrib["Visibility"],"Collapsed")
  self.assertGreaterEqual(int(b.attrib["MinHeight"]),44)
  self.assertGreaterEqual(int(b.attrib["MinWidth"]),250)
  self.assertIn("without paths",b.attrib["AutomationProperties.Name"])
 def test_orphan_diagnostic_display_without_release_internet(self):
  src=read("native-launcher/MainWindow.xaml.cs")
  for term in ('RefreshNativeRecoveryDiagnostics();',
   'private void RefreshNativeRecoveryDiagnostics(',
   'NativeUpdateRecovery.Inspect(journal)',
   'NativeUpdateRecovery.DescribeOrphanedDiagnostic(journal)',
   'NativeOrphanCopyDiagnostic.Visibility=orphan.CanCopy',
   'NativeRecoveryCopyInstructions.Visibility=guide.CanCopy',
   'NativeRecoveryGuidance.Text=guide.State=="none"',
   'internal void RefreshNativeRecoveryForQa(string journal)'):
   self.assertIn(term,src)
  self.assertLess(src.index('RefreshNativeRecoveryDiagnostics();\n        RefreshCopiesInternal();'),
                  src.index('var releaseCheck=RefreshReleaseListAsync(false);'))
 def test_clipboard_user_action_only_rechecks_orphan_diagnostic(self):
  src=read("native-launcher/MainWindow.PlayerUsability.cs")
  for term in ('private void CopyOrphanedUpdateDiagnostic(',
    'NativeUpdateRecovery.DescribeOrphanedDiagnostic(',
    'if(report.CanCopy && report.Text.Length>0)',
    'Clipboard.SetText(report.Text);'):
   self.assertIn(term,src)
 def test_helper_validation_shared_by_recovery_and_guidance(self):
  src=read("native-launcher/Services/NativeUpdateRecovery.cs")
  for term in ('private static bool VerifiedOriginalHelper(Receipt r)',
   'public static bool IsVerifiedOriginalHelper(string journal)',
   'Path.GetFullPath(r.HelperPath)',
   'FileAttributes.ReparsePoint',
   'Digest(path).Equals(r.PreviousSha256',
   'if(!VerifiedOriginalHelper(r))',
   'if(!VerifiedOriginalHelper(receipt))',
   'Original staged update helper is unavailable, replaced, reparse-linked or unverified'):
   self.assertIn(term,src)
 def test_redacted_orphan_report_never_contains_commands_or_paths(self):
  src=read("native-launcher/Services/NativeUpdateRecovery.cs")
  a=src.index('public static OwnerDiagnostic DescribeOrphanedDiagnostic(')
  b=src.index('private static bool VerifiedOriginalHelper(',a)
  method=src[a:b]
  self.assertIn('Inspect(journal).State!="orphaned"',method)
  self.assertIn('Recovery command: NONE',method)
  self.assertIn('no local paths, private settings or passwords',method)
  self.assertNotIn('Path.GetFullPath',method)
  self.assertNotIn('Read(journal)',method)
  self.assertNotIn('--recover-native-update',method)
 def test_original_real_wpf_3dpi_four_foci_and_orphan_ui(self):
  src=read("native-launcher/Services/LauncherR201FirstRunWpfProbe.cs")
  for term in ('new[]{100,125,150}','LauncherPadAction.Activate',
    'R202EmptyServerHostFocusedByControllerA',
    'R202MissingSshUserFocusedByControllerA',
    'R202MissingSoapAdminFocusedByControllerA',
    'R202MissingSoapPasswordFocusedByControllerA',
    'R202OrphanStatusVisibleButRecoveryCommandHidden',
    'R202OrphanDiagnosticDisappearsWhenFixtureRemoved',
    'owner.RefreshNativeRecoveryForQa(journal)',
    'owner.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed',
    'Directory.Delete(fixture,recursive:true)'):
   self.assertIn(term,src)
 def test_compiled_policy_covers_unsafe_helpers_without_executing_recovery(self):
  src=read("tests/r202-safe-helper-focus/Program.cs")
  for term in ('NativeUpdateRecovery.IsVerifiedOriginalHelper(journal)',
   'File.WriteAllBytes(helper,newer)',
   'wrong executable name rejected',
   'correct bytes outside updater directory rejected',
   'junction or symlink escape rejected',
   'Recovery command: NONE','diagnostic does not include user-specific path',
   'NativeUpdateRecovery.DescribeOrphanedDiagnostic(orphanPath)'):
   self.assertIn(term,src)
  self.assertNotIn('NativeUpdateRecovery.Recover(',src)
 def test_exact_source_hosted_windows_fail_closed_and_no_release(self):
  src=read(".github/workflows/r202-native-focus-orphan-fullhd.yml")
  for term in ('engineering/r202-guided-focus-orphan-help-20261207',
    'tests.test_r202_native_focus_orphan',
    'tests/r202-safe-helper-focus/R202.Tests.csproj',
    'R202MissingSshUserFocusedByControllerA',
    'R202OrphanStatusVisibleButRecoveryCommandHidden',
    '--r201-journal-write-report',
    '--r200-boundary-report',
    '--r195-offscreen-original-wpf-screenshots',
    'tools/r195_verify_screenshots.py','tools/r202_verify_candidate.py',
    'v0.3.11-native-preview','retention-days: 30'):
   self.assertIn(term,src)
  self.assertNotIn("gh release create",src)
  self.assertNotIn("Start-Service",src)
if __name__=="__main__":unittest.main()
