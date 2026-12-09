"""R224 original native WPF server-player versus updater/streaming interlock."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R224ManagementLifecycleInterlock(unittest.TestCase):
    def test_actual_lifecycle_handlers_refuse_management_overlap(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("ManagementActionBusy=>_serviceActionBusy||_playerActionBusy",m)
        self.assertIn("ManagementLifecycleBlocked=>_launcherUpdateBusy||StreamingMutationBusy",m)
        u=m.split("private async void SelfUpdate(",1)[1]
        self.assertLess(u.index("if(ManagementActionBusy)"),u.index("GetReleasesAsync("))
        for handler,stop in (("RegisterStreamingEntry","private void RefreshStreamingRestartAvailability"),("RestartStreamingHost","private void SaveSettings")):
            b=m.split("private async void "+handler+"(",1)[1].split(stop,1)[0]
            self.assertLess(b.index("if(ManagementActionBusy)"),b.index("ConfirmApproval("))
            self.assertGreater(b.rindex("if(ManagementActionBusy)"),b.index("ConfirmApproval("))
            self.assertLess(b.rindex("if(ManagementActionBusy)"),b.index("StartElevated("))
    def test_actual_service_and_player_guards_retain_positive_transport(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        p=src("native-launcher/MainWindow.PlayerUsability.cs")
        self.assertIn("ManagementLifecycleBlocked||_playerActionBusy",m)
        self.assertIn("|| ManagementLifecycleBlocked || _serviceActionBusy",m)
        self.assertIn("_playerActionBusy||_serviceActionBusy||ManagementLifecycleBlocked",p)
        self.assertIn("result.CanList&&transportReady",p)
        self.assertIn("result.CanMutate&&transportReady",p)
        self.assertIn("RefreshManagementLifecycleControls();",m)
    def test_hosted_positive_original_controls_and_preserved_gates(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        for marker in ("ManagementRequestsBlockUpdateAndStreaming","LifecycleBlocksEligibleManagementAndRestores"):
            self.assertIn(marker,p)
            self.assertIn(marker,w)
        self.assertIn("ManagementReady()",p)
        self.assertIn("ManagementBlocked()",p)
        self.assertIn("SetSyntheticManagementBusyForQa(",p)
        self.assertIn("tests.test_r224_management_lifecycle_interlock",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
