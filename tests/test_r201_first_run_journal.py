"""R201 genuine WPF first-run task and externally terminated journal source guards."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class R201OriginalNative(unittest.TestCase):
 def test_candidate_exact_version_and_historical_verifiers(self):
  self.assertIn("<Version>0.3.15</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn('0.3.15-native-preview',read("native-launcher/Models/LauncherModels.cs"))
  self.assertIn('v0.3.10-native-preview',read("tools/r201_verify_candidate.py"))
  self.assertIn('v0.3.9-native-preview',read("tools/r200_verify_candidate.py"))
 def test_source_compiled_policy_separate_from_wpf_view(self):
  src=read("native-launcher/Services/LauncherR201FirstRunTaskGuidance.cs")
  for term in ('string? serverHost','sshSessionVerified','remoteAccounts',
   'adminUserPresent','adminPasswordPresent','playerNamePresent',
   'playerPasswordValid','playerActionBusy',
   'independently verify','restricted SOAP administrator',
   'separately approved','not prove original retail client compatibility'):
   self.assertIn(term,src)
  self.assertNotIn("HttpClient",src)
  self.assertNotIn("Process.Start(",src)
 def test_original_first_run_view_readonly_working_shortcuts(self):
  root=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  for name in ("FirstRunTaskSummary","FirstRunServerStep","FirstRunPlayerStep"):
   items=[e for e in root.iter() if e.attrib.get("Name")==name]
   self.assertEqual(len(items),1,name)
   self.assertEqual(items[0].attrib["TextWrapping"],"Wrap")
  for name,handler in (("OverviewServerShortcut","OpenQuickServer"),
                       ("OverviewPlayersShortcut","OpenQuickPlayers")):
   e=next(e for e in root.iter() if e.attrib.get("Name")==name)
   self.assertEqual(e.attrib["Click"],handler)
   self.assertGreaterEqual(int(e.attrib["MinHeight"]),44)
   self.assertGreaterEqual(int(e.attrib["MinWidth"]),190)
 def test_original_existing_navigation_no_network_extra_mode(self):
  src=read("native-launcher/MainWindow.xaml.cs")
  for term in ('RefreshFirstRunTaskGuidance()',
   'LauncherR201FirstRunTaskGuidance.Evaluate(',
   'FirstRunTaskSummary.Text=status.Summary',
   'FirstRunServerStep.Text=review.ServerNextStep',
   'FirstRunPlayerStep.Text=review.PlayerNextStep',
   'OverviewServerShortcut.Content=review.ServerButton',
   'OverviewServerShortcut.Content="Resume server setup"',
   'if(NeedsExistingServerDiscovery())',
   'OverviewPlayersShortcut.Content=review.PlayerButton',
   'RefreshFirstRunTasksForQa()'):
   self.assertIn(term,src)
 def test_durable_journal_temp_file_orphan_detected_and_blocked(self):
  src=read("native-launcher/Services/NativeUpdateRecovery.cs")
  for term in ('qaAfterFlushedTemporaryReceipt?.Invoke(temp)',
   '.writing-*','Directory.EnumerateFiles(',
   '"orphaned",false,false',
   'Cannot overwrite or forge an interrupted update receipt',
   'qaAfterFlushedTemporaryReceipt=null'):
   self.assertIn(term,src)
  self.assertLess(src.index('qaAfterFlushedTemporaryReceipt?.Invoke(temp)'),
   src.index('File.Move(temp,path,overwrite:false)'))
 def test_hosted_native_external_kill_bypasses_finally_and_no_recovery(self):
  src=read("native-launcher/Services/LauncherR201UncommittedJournalProbe.cs")
  for term in ('File.Copy(self,worker)','Process.Start(psi)',
   'child.Kill(entireProcessTree:true)','journal-temp-flushed',
   'Directory.GetFiles(install,Path.GetFileName(journal)+".writing-*")',
   'ReadonlyOrphanDiagnostic','NewUpdateFailsClosed',
   'NoRecoveryCommandAvailable','Directory.Delete(root,recursive:true)'):
   self.assertIn(term,src)
  self.assertIn('r201-disposable-updater',src)
  self.assertIn("OverviewReadinessDetails.Visibility==Visibility.Collapsed",
    read("native-launcher/Services/LauncherR201FirstRunWpfProbe.cs"))
  self.assertIn("OverviewReadinessDetails.Visibility=_rp6ReadableMode",
    read("native-launcher/MainWindow.Rp6Readability.cs"))
  self.assertNotIn('HttpClient',src)
 def test_native_first_run_real_wpf_controller_a_3dpi(self):
  src=read("native-launcher/Services/LauncherR201FirstRunWpfProbe.cs")
  for term in ('new[]{100,125,150}','MainWindow(skipStartup:true)',
   'SetRp6ReadableForQa','OverviewServerShortcut',
   'OverviewPlayersShortcut','LauncherPadAction.Activate',
   'ServerShortcutTouchSized','PlayerShortcutTouchSized',
   'ControllerAOpensServerWithoutNetwork',
   'ControllerAOpensPlayersWithoutNetwork','NoAccountAction'):
   self.assertIn(term,src)
 def test_r201_hosted_test_only_dispatch_and_explicit_recovery_policy(self):
  app=read("native-launcher/App.xaml.cs")
  for flag in ('--r201-journal-write-worker','--r201-journal-write-report',
   '--r201-first-run-report'):
   self.assertIn(flag,app)
  updater=read("native-launcher/Services/SelfUpdater.cs")
  self.assertIn('"journal-temp-flushed"',updater)
  self.assertIn('r201-disposable-updater',updater)
  self.assertIn('pauseMarker:pauseMarker,pausePhase:pausePhase',updater)
  self.assertIn('public static int Apply(string[] arguments)',updater)
  self.assertIn('relaunch:true);',updater)
 def test_policy_compiles_original_source_in_net8_qa(self):
  for project,source in (("tests/r201-first-run/R201.Tests.csproj",
    "native-launcher/Services/LauncherR201FirstRunTaskGuidance.cs"),
    ("tests/r201-uncommitted-journal/R201.Tests.csproj",
    "native-launcher/Services/NativeUpdateRecovery.cs")):
   self.assertIn(Path(source).name,read(project))
 def test_exact_source_hosted_windows_fullhd_candidate_not_deployed(self):
  yml=read(".github/workflows/r201-native-first-run-journal-fullhd.yml")
  for term in ('engineering/r201-first-run-native-journal-20261207',
   'tests.test_r201_first_run_journal',
   'tests/r201-first-run/R201.Tests.csproj',
   'tests/r201-uncommitted-journal/R201.Tests.csproj',
   '--r201-first-run-report','--r201-journal-write-report',
   'OriginalNativeWpfProcessKilled','NewUpdateFailsClosed',
   '--r195-offscreen-original-wpf-screenshots',
   'tools/r195_verify_screenshots.py','tools/r201_verify_candidate.py',
   'v0.3.10-native-preview','retention-days: 30'):
   self.assertIn(term,yml)
  self.assertNotIn("gh release create",yml)
  self.assertNotIn("Start-Service",yml)
if __name__=="__main__":unittest.main()
