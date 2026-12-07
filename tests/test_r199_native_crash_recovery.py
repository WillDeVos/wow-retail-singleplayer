"""R199 real abrupt update termination, bounded recovery and original WPF UI."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(p):return (ROOT/p).read_text(encoding="utf-8-sig")

class R199NativeSafety(unittest.TestCase):
 def test_candidate_current_version_not_release(self):
  self.assertIn("<Version>0.3.8</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn("0.3.8-native-preview",read("native-launcher/Models/LauncherModels.cs"))
  self.assertIn('v0.3.7-native-preview',read("tools/r198_verify_candidate.py"))
  self.assertIn('v0.3.8-native-preview',read("tools/r199_verify_candidate.py"))
 def test_source_durable_record_written_before_old_exe_move(self):
  src=read("native-launcher/Services/SelfUpdater.cs")
  self.assertLess(src.index("NativeUpdateRecovery.Prepare("),src.index("File.Move(dest,backup);"))
  self.assertIn("ClearAfterManagedRollback(journal,dest,oldSha)",src)
  self.assertIn("ClearAfterVerifiedSuccess(journal,dest,arguments[4])",src)
  self.assertIn("Path.Combine(LocalSettings.Home",src)
  self.assertIn("PauseForCrashAcceptance(pauseMarker,pausePhase",src)
  self.assertIn('Thread.Sleep(TimeSpan.FromMinutes(2));',src)
  self.assertIn('resolved.Equals(r199,StringComparison.OrdinalIgnoreCase)',src)
  self.assertIn('Inside(pauseMarker,resolved)',src)
 def test_record_exact_backup_hash_and_no_automatic_restore(self):
  code=read("native-launcher/Services/NativeUpdateRecovery.cs")
  for token in ("FileOptions.WriteThrough","file.Flush(flushToDisk:true)",
    "File.Move(temp,path,overwrite:false)","JournalFor(dest)",
    "Digest(r.Backup)","PreviousSha256","IncomingSha256",
    '"missing"','"partial"','"refused"','"complete"','"prepared"',
    "Path.GetFileName(helper).Equals","WoWRS-update-helper.exe",
    "Digest(helper)!=receipt.PreviousSha256","File.Move(receipt.Destination,quarantined",
    "File.Move(receipt.Backup,receipt.Destination",
    'Path.Combine(runner,"r199-disposable-updater")'):
   self.assertIn(token,code)
 def test_explicit_helper_command_no_silent_recovery(self):
  app=read("native-launcher/App.xaml.cs")
  self.assertIn('e.Args[0]=="--recover-native-update"',app)
  self.assertIn("NativeUpdateRecovery.Recover(e.Args[1],helper,",app)
  self.assertIn('e.Args[0]=="--r199-abrupt-update-worker"',app)
  self.assertIn('e.Args[0]=="--r199-abrupt-recovery-report"',app)
  ui=read("native-launcher/MainWindow.xaml.cs")
  self.assertIn("NativeUpdateRecovery.Inspect(",ui)
  self.assertIn("NativeRecoveryGuidance.Visibility",ui)
  self.assertNotIn('NativeUpdateRecovery.Recover(',ui)
 def test_two_real_original_wpf_child_kills_with_post_kill_recovery(self):
  code=read("native-launcher/Services/LauncherR199AbruptUpdateProbe.cs")
  for token in ('new[]{"after-backup","after-partial-copy"}',
    "File.Copy(self,worker)","Process.Start(psi)",
    "process.Kill(entireProcessTree:true)",
    "NativeUpdateRecovery.Inspect(journal)",
    "NativeUpdateRecovery.Recover(journal,worker,true)",
    "UnauthorizedHelperRefused","TamperedBackupRefused",
    "IncompleteFileQuarantined","ReceiptRemovedAfterRecovery",
    "Directory.Delete(root,recursive:true)"):
   self.assertIn(token,code)
  self.assertNotIn("PSSession",code)
  self.assertNotIn("HttpClient",code)
 def test_original_player_wpf_44dip_touch_and_strict_native_visibility(self):
  x=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  button=next(el for el in x.iter()
    if el.attrib.get("Name")=="PlayerNextRequiredField")
  self.assertEqual(button.attrib["MinHeight"],"44")
  self.assertEqual(button.attrib["MinWidth"],"250")
  diag=next(el for el in x.iter()
    if el.attrib.get("Name")=="NativeRecoveryGuidance")
  self.assertEqual(diag.attrib["Visibility"],"Collapsed")
  native=read("native-launcher/Services/LauncherR198PlayerTaskFlowProbe.cs")
  self.assertIn("GuidedTouchTargetMeets44Dip",native)
  self.assertIn("GuidedButtonInsideOriginalViewport",native)
  self.assertIn("button.MinHeight>=44",native)
  self.assertIn("owner.WorkbenchRoot.RenderSize.Height+2",native)
 def test_compiled_pure_original_native_recovery_model(self):
  cs=read("tests/r199-native-recovery/R199.Tests.csproj")
  code=read("tests/r199-native-recovery/Program.cs")
  self.assertIn("native-launcher/Services/NativeUpdateRecovery.cs",cs)
  for token in ('"prepared","missing","partial","complete","restored","tamper"',
    "NativeUpdateRecovery.Prepare(","NativeUpdateRecovery.Inspect(",
    "NativeUpdateRecovery.Recover(","MZ-UNTRUSTED-BACKUP",
    "ORIGINAL"):
   self.assertIn(token,code)
 def test_hosted_ci_original_wpf_recovery_and_source_pinned_images(self):
  yml=read(".github/workflows/r199-native-crash-recovery-fullhd.yml")
  for token in ("engineering/r199-original-wpf-recovery-20261207",
    "tests.test_r199_native_crash_recovery",
    "tests/r199-native-recovery/R199.Tests.csproj",
    "--r199-abrupt-recovery-report",
    "ChildWasActuallyKilled","TamperedBackupRefused",
    "GuidedTouchTargetMeets44Dip",
    "--r195-offscreen-original-wpf-screenshots",
    "tools/r195_verify_screenshots.py",
    "tools/r199_verify_candidate.py","retention-days: 30"):
   self.assertIn(token,yml)
  self.assertNotIn("gh release create",yml)
  self.assertNotIn("Start-Service",yml)

if __name__=="__main__":unittest.main()
