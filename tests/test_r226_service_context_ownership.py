"""R226 original WPF service context ownership and status proof."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R226ServiceContextOwnership(unittest.TestCase):
    def test_handler_rechecks_revision_before_remote_command(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        b=m.split("private async Task ManageServiceAsync(",1)[1].split("private void BrowseLocalServer(",1)[0]
        markers=("CaptureServiceRequestContext()","ConfirmApproval(","!ServiceRequestContextCurrent(request)","_serviceActionBusy=true;","ReadRemoteProfile()","if(!OwnsServiceResponse(request))return;","AcceptServiceStatus(request,name,platform,systemScope,result)")
        self.assertEqual(sorted(b.index(x) for x in markers),[b.index(x) for x in markers])
        self.assertIn("if(OwnsServiceResponse(request))",b)
        self.assertIn("ClearServicePasswordIfOwned(request);",b)
    def test_revision_and_status_proof_bound_to_verified_session(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("record struct ServiceRequestContext(long ServerEpoch,",m)
        self.assertIn("long SelectionEpoch,long PasswordEpoch);",m)
        self.assertIn("request==CaptureServiceRequestContext() && CurrentServerMatchesVerifiedSession()",m)
        self.assertIn("++_serviceSelectionEpoch;",m)
        self.assertIn("++_servicePasswordEpoch;",m)
        self.assertEqual(m.count("_serverSessionVerified=false; // Previous proof cannot authorize requests during re-verification."),2)
        for handler in ("BootstrapSshKey","TestRemote"):
            block=m.split("private async void "+handler+"(",1)[1]
            self.assertLess(block.index("_serverSessionVerified=false;"),block.index("try"))
        self.assertIn("_serviceObservationServerEpoch==_serverVerificationEpoch",m)
        self.assertIn("_serviceObservationServerEpoch=request.ServerEpoch;",m)
        self.assertIn("if(ServiceRequestContextCurrent(request))ServerSudoPassword.Clear();",m)
        self.assertIn('PasswordChanged="ServicePasswordChanged"',src("native-launcher/MainWindow.xaml"))
    def test_hosted_original_wpf_positive_and_reverted_fields(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("ServiceApprovalAndLateResponseBoundToContext",p)
        self.assertIn("ServiceApprovalAndLateResponseBoundToContext",w)
        self.assertIn("VerifySyntheticServiceContextOwnershipForQa()",p)
        self.assertIn("tests.test_r226_service_context_ownership",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
