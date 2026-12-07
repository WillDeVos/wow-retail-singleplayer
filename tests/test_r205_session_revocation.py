"""R205 source-level SSH proof-revocation and original WPF regression contract."""
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class OriginalR205(unittest.TestCase):
 def test_epoch_rejects_late_ssh_results_and_failures(self):
  code=read("native-launcher/MainWindow.xaml.cs")
  for item in ("private long _serverVerificationEpoch;",
   "var attempt=++_serverVerificationEpoch;",
   "if(attempt!=_serverVerificationEpoch)",
   "if(attempt!=_serverVerificationEpoch)return;",
   "An older SSH result was ignored",
   "RevokeServerVerificationAfterIdentityEdit();",
   "private void RevokeServerVerificationAfterIdentityEdit()"):
   self.assertIn(item,code)
  self.assertLess(code.index("if(attempt!=_serverVerificationEpoch)"),
   code.index('ServerLog.Text="Authenticated remote server responded: "+result;'))
 def test_bootstrap_key_auth_never_rebinds_after_identity_change(self):
  src=read("native-launcher/MainWindow.xaml.cs")
  block=src.split("private async void BootstrapSshKey(",1)[1].split("private void BrowseSshKey(",1)[0]
  self.assertIn("var attempt=++_serverVerificationEpoch;",block)
  self.assertIn("if(attempt!=_serverVerificationEpoch)",block)
  self.assertIn("if(attempt!=_serverVerificationEpoch)return;",block)
  self.assertLess(block.index("if(attempt!=_serverVerificationEpoch)"),
   block.index("ServerKeyPath.Text=generated;"))
  self.assertIn("generated key was not selected",block)
  self.assertIn("ServerLoginPassword.Clear();",block)
 def test_session_change_is_revoked_without_saving_or_contacts(self):
  src=read("native-launcher/MainWindow.xaml.cs")
  part=src.split("private void RevokeServerVerificationAfterIdentityEdit()",1)[1].split("private void StageServerPlatformChanged",1)[0]
  for item in ("++_serverVerificationEpoch","_serverSessionVerified=false;",
   "_serverInspected=false;","_serverInventory=null;","RefreshPlayerFormReadiness();",
   "RefreshSetupGuide();"):
   self.assertIn(item,part)
  for forbidden in ("SaveSettings(","ReadRemoteProfile(","CommandAsync(","Process.Start("):
   self.assertNotIn(forbidden,part)
  self.assertIn("ReferenceEquals(sender,ServerFingerprint)",src)
  self.assertIn("ReferenceEquals(sender,ServerKeyPath)",src)
 def test_soap_gates_have_identity_binding(self):
  player=read("native-launcher/MainWindow.PlayerUsability.cs")
  self.assertIn("UseRemoteAccounts.IsChecked!=true || CurrentServerMatchesVerifiedSession();",player)
  self.assertIn("|| _serverSessionVerified && CurrentServerMatchesVerifiedSession()",player)
  self.assertIn("&& !CurrentServerMatchesVerifiedSession()",player)
  main=read("native-launcher/MainWindow.xaml.cs")
  self.assertIn("CurrentServerMatchesVerifiedSession(),UseRemoteAccounts.IsChecked==true",main)
 def test_real_original_wpf_three_dpi_synthetic_cases(self):
  probe=read("native-launcher/Services/LauncherR204LiveTaskWpfProbe.cs")
  for item in ("ServerHostEditRevokesVerifiedTransport",
   "ReenteringOldHostCannotReauthorize",
   "StagingDirectoryEditPreservesVerifiedTransport",
   "PlatformEditRevokesVerifiedTransport",
   "FingerprintEditRevokesVerifiedTransport",
   'new[]{100,125,150}',"SetSyntheticServerStageForQa(verified:false,authenticated:true)"):
   self.assertIn(item,probe)
  for forbidden in ("CommandAsync(","AccountConnection(","Process.Start(","SaveSettings("):
   self.assertNotIn(forbidden,probe)
 def test_existing_ten_true_wpf_pictures_and_provenance(self):
  yml=read(".github/workflows/r205-native-ssh-session-focus-fullhd.yml")
  for item in ("engineering/r205-native-ssh-session-focus-20261207",
   "tests.test_r205_session_revocation","tests/r205-controller/R205.Tests.csproj",
   "tools/r195_verify_screenshots.py","tools/r203_verify_orphan_screenshot.py",
   "--r204-live-task-report","ServerHostEditRevokesVerifiedTransport",
   "FingerprintEditRevokesVerifiedTransport"):
   self.assertIn(item,yml)
  self.assertNotIn("gh release create",yml)
if __name__=="__main__":unittest.main()
