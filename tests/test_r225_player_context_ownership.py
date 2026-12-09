"""R225 original WPF context ownership, no credentials retained in token."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R225PlayerContextOwnership(unittest.TestCase):
    def test_exact_approval_rechecked_before_original_mutation(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        for action,end,call in (("CreateAccount","ResetAccount","_accounts.CreateAsync("),("ResetAccount","ListAccounts","_accounts.ResetPasswordAsync(")):
            b=m.split("private async void "+action+"(",1)[1].split("private async void "+end+"(",1)[0]
            markers=("CapturePlayerRequestContext()","ConfirmApproval(","RecheckPlayerApproval(approved)","BeginPlayerAction(requiresPlayer:true)",call,"if(OwnsPlayerResponse(approved))","PlayerPassword.Clear();")
            self.assertEqual(sorted(b.index(x) for x in markers),[b.index(x) for x in markers])
            self.assertEqual(b.count("OwnsPlayerResponse(approved)"),2)
    def test_context_is_epoch_only_and_form_changes_invalidate(self):
        p=src("native-launcher/MainWindow.PlayerUsability.cs")
        self.assertIn("record struct PlayerRequestContext(long FormEpoch,",p)
        self.assertIn("bool Remote,long ServerEpoch);",p)
        self.assertEqual(p.count("++_playerFormEpoch;"),3)
        self.assertIn("context==CapturePlayerRequestContext() && PlayerTransportVerifiedForAction()",p)
        self.assertIn("UseRemoteAccounts.IsChecked==true?_serverVerificationEpoch:0",p)
        self.assertIn("No request was sent.",p)
        self.assertIn("Verify the original target before retrying.",p)
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("if(OwnsPlayerResponse(request))AccountsLog.Text=result;",m)
    def test_hosted_original_wpf_gate_and_historical_acceptance(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("PlayerApprovalAndLateResponseBoundToContext",p)
        self.assertIn("PlayerApprovalAndLateResponseBoundToContext",w)
        self.assertIn("VerifySyntheticPlayerContextOwnershipForQa()",p)
        self.assertIn("tests.test_r225_player_context_ownership",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
