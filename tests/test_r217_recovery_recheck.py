"""R217 original WPF RP6 recovery recheck via controller A/B only."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R217ReadOnlyRecheck(unittest.TestCase):
    def test_exactly_one_new_native_wpf_recovery_control_readonly(self):
        x=src("native-launcher/MainWindow.xaml")
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertEqual(x.count('Name="NativeRecoveryRecheckButton"'),1)
        self.assertIn('Click="RecheckNativeRecovery"',x)
        self.assertIn('MinHeight="44" MinWidth="250"',x)
        self.assertIn("private void RecheckNativeRecovery(",m)
        # Exact right-column placement preserves the ORIGINAL left-side
        # orphaned recovery diagnostic's FullHD viewport containment.
        right=x.index('Grid.Column="1" VerticalAlignment="Top"><StackPanel VerticalAlignment="Top">',x.index('Name="ReleasesWorkspace"'))
        self.assertGreater(x.index('Name="NativeRecoveryRecheckButton"'),right)
        self.assertLess(x.index('Name="NativeRecoveryRecheckButton"'),x.index('Name="AssetsList"'))
        self.assertLess(x.index('Name="NativeOrphanCopyDiagnostic"'),right)
        self.assertIn("NativeRecoveryRecheckButton.Visibility=review.State",m)
        block=m.split("private void RecheckNativeRecovery(",1)[1].split(
            "// Route a blocked in-place update",1)[0]
        self.assertIn("NativeUpdateRecovery.ReviewBeforeNewUpdate(",block)
        self.assertIn("PresentRuntimeUpdates();",block)
        for forbidden in ("SelfUpdater.Begin(", "Recover(", "DownloadVerifiedAsync(",
                          "StartElevated(", "Process.Start("):
            self.assertNotIn(forbidden,block)
    def test_modal_focus_after_warning_never_activates_helper(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        block=m.split("private void PresentBlockedNativeRecovery(",1)[1].split(
            "// Only the hosted synthetic acceptance",1)[0]
        self.assertLess(block.index("ShowLauncherNotice(blocked.Guidance,"),
                        block.index("Dispatcher.BeginInvoke(new Action("))
        self.assertIn("NativeRecoveryRecheckButton.IsVisible",block)
        self.assertIn("NativeRecoveryRecheckButton.IsEnabled",block)
        self.assertIn("FocusAndReveal(NativeRecoveryRecheckButton);",block)
        self.assertNotIn("SelfUpdater.Begin(",block)
    def test_source_pinned_hosted_wpf_3dpi_10_fullhd_inplace_rollback(self):
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        app=src("native-launcher/App.xaml.cs")
        probe=src("native-launcher/Services/LauncherR217RecoveryRecheckWpfProbe.cs")
        for marker in ("foreach(var dpi in new[]{100,125,150})",
                       "new MainWindow(skipStartup:true)",
                       "ControllerActionForQa(LauncherPadAction.Activate)",
                       "ControllerActionForQa(LauncherPadAction.Back)",
                       "ControllerFocusedControlNameForQa",
                       "NativeUpdateRecovery.Prepare(exe,backup"):
            self.assertIn(marker,probe)
        self.assertIn("--r217-rp6-recovery-recheck-wpf-report",app)
        self.assertIn("--r217-rp6-recovery-recheck-wpf-report",w)
        self.assertIn("tests.test_r217_recovery_recheck",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("SelfUpdater.Begin(",probe)
        self.assertNotIn("NativeUpdateRecovery.Recover(",probe)
if __name__=="__main__":unittest.main()
