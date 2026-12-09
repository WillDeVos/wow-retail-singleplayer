"""R221 original WPF transfer ownership and visible update phases."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R221TransferInterlock(unittest.TestCase):
    def test_component_download_owns_busy_state_until_finally(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        d=m.split("private async void DownloadAsset(",1)[1].split("private void OpenGitHubReleases",1)[0]
        self.assertLess(d.index("if(_launcherUpdateBusy||ComponentTransferBusy)"),d.index("DownloadVerifiedAsync("))
        self.assertLess(d.index("_componentDownloadBusy=true;"),d.index("DownloadVerifiedAsync("))
        self.assertIn("finally\n        {\n            _componentDownloadBusy=false;\n            RefreshTransferControls();",d)
    def test_update_and_private_stage_refuse_overlap_before_side_effects(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        u=m.split("private async void SelfUpdate(",1)[1].split("// Hosted original WPF only: release selection",1)[0]
        self.assertLess(u.index("if(ComponentTransferBusy)"),u.index("GetReleasesAsync("))
        for phase in ("Checking launcher update…","Waiting for update approval…","Downloading and verifying…","Verified — restarting launcher…"):
            self.assertIn('SetNativeUpdatePhase("'+phase+'");',u)
        self.assertLess(u.index("if(RoutePendingNativeRecoveryBeforeHandoff())return;"),u.index("SelfUpdater.Begin("))
        a=m.split("private async void UploadServerPackage(",1)[1].split("private string SelectedService",1)[0]
        self.assertLess(a.index("if(_componentDownloadBusy||_launcherUpdateBusy)"),a.index("ConfirmApproval("))
        self.assertLess(a.index("if(ComponentTransferBusy||_launcherUpdateBusy)"),a.index("StageVerifiedPackageAsync("))
        self.assertGreater(a.index("if(ComponentTransferBusy||_launcherUpdateBusy)"),a.index("ConfirmApproval("))
        self.assertIn("&& !_componentDownloadBusy && !_launcherUpdateBusy;",m)
    def test_real_native_fixture_and_preserved_gates(self):
        p=src("native-launcher/Services/LauncherR211NativeUpdateCheckWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        for marker in ("ComponentTransfersBlockBothUpdateControls","NativeUpdatePhasesAndTransferControlsRestore"):
            self.assertIn(marker,p)
            self.assertIn(marker,w)
        self.assertIn("tests.test_r221_transfer_interlock",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
if __name__=="__main__":unittest.main()
