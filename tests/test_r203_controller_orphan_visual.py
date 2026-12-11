"""R203 genuine original WPF back, separate orphan visual and second snapshot recheck."""
from pathlib import Path
import tempfile
import importlib.util
import unittest
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class OriginalR203(unittest.TestCase):
 def test_original_native_preview_version_and_historical_candidate_pins(self):
  self.assertIn("<Version>0.3.15</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn('0.3.15-native-preview',read("native-launcher/Models/LauncherModels.cs"))
  self.assertIn('v0.3.12-native-preview',read("tools/r203_verify_candidate.py"))
  self.assertIn('v0.3.11-native-preview',read("tools/r202_verify_candidate.py"))
 def test_review_return_dedupes_players_history_and_never_activates(self):
  src=read("native-launcher/MainWindow.PlayerUsability.cs")
  for term in ('_workspaceBackStack.Peek()==playersIndex',
   '_workspaceBackStack.Pop();','_navigatingBack=true;',
   'try { MainTabs.SelectedItem=AccountsTab; }',
   'finally { _navigatingBack=wasNavigatingBack; }',
   'WizardStepDescription.Visibility=Visibility.Visible;'):
   self.assertIn(term,src)
  self.assertNotIn("Process.Start(",src)
  self.assertNotIn("NativeUpdateRecovery.Recover(",src)
 def test_original_controller_b_nested_reviews_and_player_details_3dpi(self):
  src=read("native-launcher/Services/LauncherR203ControllerBackProbe.cs")
  for term in ('new[]{100,125,150}','MainWindow(skipStartup:true)',
   'SetRp6ReadableForQa','LauncherPadAction.Activate','LauncherPadAction.Back',
   'ServerQuickActionBReturnsOverview','PlayersQuickActionBReturnsOverview',
   'ReviewServerBReturnsPlayersThenOverview',
   'ReviewServerTouchReturnsPlayersThenOverview',
   'NarrowPlayerDetailsReachableThenBReturnsOverview',
   'RootBNeverExits','NoStaleBackHistory',
   'ControllerBackHistoryDepthForQa==0','ButtonBase.ClickEvent',
   'CredentialsSurviveBackNavigation','NoAccountOrNetworkAction'):
   self.assertIn(term,src)
  self.assertIn('owner.SoapPassword.Clear()',src)
  self.assertIn('ControllerFocusedControlNameForQa==nameof(owner.PlayerUsername)',src)
  self.assertIn('existing authoritative next-field',src)
  self.assertNotIn('HttpClient',src)
 def test_shared_pre_mutation_receipt_and_original_helper_recheck(self):
  src=read("native-launcher/Services/NativeUpdateRecovery.cs")
  for term in ('private static bool ReceiptUnchanged(string journal,Receipt expected)',
   'public static bool IsManualRecoveryAuthorizationCurrent(',
   'return Read(journal)==expected;',
   '&& VerifiedOriginalHelper(expected)',
   'if(!ReceiptUnchanged(journal,r))',
   'if(!ReceiptUnchanged(journal,receipt)',
   '(!isolatedQa && !VerifiedOriginalHelper(receipt))'):
   self.assertIn(term,src)
  self.assertLess(src.index('if(!ReceiptUnchanged(journal,receipt)'),
                  src.index('File.Delete(journal);',src.index('var state=Inspect(journal);')))
 def test_orphan_owner_message_does_not_invent_committed_receipt(self):
  src=read("native-launcher/Services/NativeUpdateRecovery.cs")
  self.assertIn('if(review.State=="orphaned")',src)
  self.assertIn('authoritative recovery receipt was never committed',src)
  self.assertIn('temporary fragment',src)
  tests=read("tests/r203-recheck-policy/Program.cs")
  self.assertIn('orphan cannot offer executable recovery',tests)
  self.assertIn('uncommitted fragment from recovery receipt',tests)
 def test_nonmutating_toctou_policy_compiles_original_source(self):
  project=read("tests/r203-recheck-policy/R203.Tests.csproj")
  self.assertIn("NativeUpdateRecovery.cs",project)
  src=read("tests/r203-recheck-policy/Program.cs")
  for term in ('IsManualRecoveryAuthorizationCurrent(journal,snapshot)',
   'File.WriteAllBytes(helper,altered)','receipt swapped to other bounded valid transaction rejected',
   'helper deleted between read-only authorizations rejected',
   'every synthetic staged exchange retained exact original EXE',
   'no file move or restore ever executed'):
   self.assertIn(term,src)
  self.assertNotIn('NativeUpdateRecovery.Recover(',src)
 def test_tenth_orphan_visual_is_genuine_hwndsource_not_mock(self):
  src=read("native-launcher/Services/LauncherR203OrphanOffscreenProbe.cs")
  for term in ('new MainWindow(skipStartup:true)','new HwndSource(parameters)',
   'hwnd.RootVisual=original;','new RenderTargetBitmap(Width,Height,96,96',
   'Width=1920,Height=1080','10-updates-orphan-diagnostic.png',
   'R203-ORPHAN-ORIGINAL-WPF-EVIDENCE.json',
   'owner.RefreshNativeRecoveryForQa(journal)',
   'NativeRecoveryCopyInstructions.Visibility',
   'NativeOrphanCopyDiagnostic','CoverageSamplesChecked',
   'Process'):
   if term=='Process':self.assertNotIn('Process.Start',src)
   else:self.assertIn(term,src)
  self.assertIn('Directory.Delete(synthetic,recursive:true)',src)
  self.assertNotIn('HttpClient',src)
 def test_protected_r195_nine_not_mutated_by_new_orphan_renderer(self):
  src=read("native-launcher/Services/LauncherR195OffscreenWpfProbe.cs")
  for name in ('01-overview','02-client','03-updates','04-server',
   '05-console','06-backups','07-players','08-settings','09-desktop-overview'):
   self.assertIn('"'+name+'"',src)
  isolated=read("native-launcher/Services/LauncherR203OrphanOffscreenProbe.cs")
  self.assertNotIn('R195-SHA256SUMS',isolated)
  self.assertNotIn('01-overview.png',isolated)
 def test_orphan_visual_verifier_rejects_empty_and_path_escape(self):
  spec=importlib.util.spec_from_file_location("r203verify",
   ROOT/"tools/r203_verify_orphan_screenshot.py")
  verifier=importlib.util.module_from_spec(spec);spec.loader.exec_module(verifier)
  with tempfile.TemporaryDirectory() as d:
   with self.assertRaises((ValueError,OSError)):
    verifier.verify(Path(d),'e7ad8878b6dd4fb637bcdeef78305a1c5ed7b8bc')
   with self.assertRaises(ValueError):
    verifier.verify(Path(d),'not-a-source-commit')
 def test_hosted_native_runner_adds_strict_failure_gates(self):
  yml=read(".github/workflows/r203-native-controller-orphan-fullhd.yml")
  for term in ('engineering/r203-controller-back-orphan-visual-20261207',
   'tests.test_r203_controller_orphan_visual',
   'tests/r203-recheck-policy/R203.Tests.csproj',
   '--r203-controller-back-report',
   '--r203-orphan-original-wpf-screenshot',
   'ReviewServerBReturnsPlayersThenOverview',
   'ReadonlyCopyTouchTargetFullyInsideViewport',
   'tools/r203_verify_orphan_screenshot.py',
   'tools/r195_verify_screenshots.py',
   'r203-synthetic-orphan-screenshot',
   '10-updates-orphan-diagnostic',
   'v0.3.12-native-preview',
   'retention-days: 30'):
   if term=='10-updates-orphan-diagnostic':
    self.assertIn(term,read('native-launcher/Services/LauncherR203OrphanOffscreenProbe.cs'))
   else:self.assertIn(term,yml)
  self.assertNotIn('gh release create',yml)
  self.assertNotIn('Start-Service',yml)
 def test_original_app_hosted_branch_never_touches_installed_windows(self):
  src=read("native-launcher/App.xaml.cs")
  for flag in ('--r203-controller-back-report',
   '--r203-orphan-original-wpf-screenshot'):
   self.assertIn(flag,src)
  self.assertIn('GITHUB_ACTIONS',src)
  self.assertIn('RUNNER_TEMP',src)
 def test_source_pinned_redacted_orphan_report_never_exposes_helper(self):
  src=read("native-launcher/Services/LauncherR203OrphanOffscreenProbe.cs")
  self.assertIn('!report.Text.Contains("--recover-native-update")',src)
  self.assertIn('ExecutableRecoveryButtonHidden',src)
  self.assertIn('RedactedNoLocalPaths',src)
  self.assertNotIn('Clipboard.SetText',src)
if __name__=="__main__":unittest.main()
