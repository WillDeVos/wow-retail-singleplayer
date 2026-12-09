"""R220 mutual exclusion between native update and streaming mutations."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R220UpdateStreamingInterlock(unittest.TestCase):
    def test_both_update_controls_and_real_handler_block_streaming_mutation(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        for marker in ("OverviewInstallUpdateButton.IsEnabled=canCheck&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ComponentTransferBusy&&!ManagementActionBusy;",
                       "SelfUpdateButton.IsEnabled=canCheck&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ComponentTransferBusy&&!ManagementActionBusy;",
                       "Finish streaming host action first"):
            self.assertIn(marker,m)
        update=m.split("private async void SelfUpdate(",1)[1]
        self.assertLess(update.index("if(StreamingMutationBusy)"),update.index("GetReleasesAsync("))
        self.assertIn("RefreshStreamingDuringNativeUpdate();",update)
    def test_real_mutation_handlers_block_before_uac_and_recheck_after_modal(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        for handler,next_marker,inspect in (
            ("RegisterStreamingEntry","private void RefreshStreamingRestartAvailability","StreamingRegistration.Inspect("),
            ("RestartStreamingHost","private void SaveSettings","StreamingHostRestart.Inspect(")):
            block=m.split("private async void "+handler+"(",1)[1].split(next_marker,1)[0]
            self.assertLess(block.index("if(_launcherUpdateBusy)"),block.index(inspect))
            self.assertGreater(block.rindex("if(_launcherUpdateBusy)"),block.index("ConfirmApproval("))
            self.assertLess(block.rindex("if(_launcherUpdateBusy)"),block.index("StartElevated("))
            self.assertGreaterEqual(block.count("RefreshNativeUpdateActionButtons();"),2)
        self.assertEqual(src("native-launcher/Services/StreamingUiSafety.cs").count("&& !launcherUpdateBusy"),2)
    def test_original_three_dpi_bidirectional_fixture_and_preserved_gates(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        for marker in ("StreamingActionsBlockBothUpdateButtons","UpdateBlocksBothProvidersAndRestores"):
            self.assertIn(marker,p)
            self.assertIn(marker,w)
        self.assertIn('new[]{"Apollo","Sunshine"}',p)
        self.assertIn("tests.test_r220_update_streaming_interlock",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("StartElevated(",p)
if __name__=="__main__":unittest.main()
