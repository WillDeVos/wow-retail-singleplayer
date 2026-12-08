"""R216 original WPF owner-facing interrupted update guidance with no helper."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R216UpdaterRecoveryRoute(unittest.TestCase):
    def test_owner_block_not_false_latest_after_github_check(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("private void PresentBlockedNativeRecovery(",m)
        self.assertIn('var afterFeed=NativeUpdateRecovery.ReviewBeforeNewUpdate(',m)
        self.assertIn("if(!afterFeed.CanBegin)",m)
        self.assertIn("PresentBlockedNativeRecovery(afterFeed,false);",m)
        self.assertLess(m.index('if(!afterFeed.CanBegin)'),m.index('var update=_latestNativeUpdate;'))
        self.assertIn("PresentBlockedNativeRecovery(starting,true);",m)
        self.assertIn("PresentBlockedNativeRecovery(recheck,false);",m)
        self.assertLess(m.index("PresentBlockedNativeRecovery(recheck,false);"),
                        m.index("var downloaded=await"))
    def test_direct_existing_controller_touch_recovery_review_not_executable(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        block=m.split("private void PresentBlockedNativeRecovery(",1)[1].split(
            "// Only the hosted synthetic acceptance",1)[0]
        self.assertIn("MainTabs.SelectedItem=ReleasesTab;",block)
        self.assertIn("RefreshNativeRecoveryDiagnostics(",block)
        # R217's read-only recheck is always safe to focus, including when
        # the previous original helper is absent and no command may be copied.
        self.assertIn("NativeRecoveryRecheckButton.IsVisible",block)
        self.assertIn("NativeRecoveryRecheckButton.IsEnabled",block)
        self.assertIn("FocusAndReveal(NativeRecoveryRecheckButton);",block)
        self.assertLess(block.index("ShowLauncherNotice(blocked.Guidance,"),
                        block.index("Dispatcher.BeginInvoke(new Action("))
        self.assertIn("DownloadsLog.Text=message;",block)
        self.assertIn("ReleaseUpdateSummary.Text=message;",block)
        self.assertNotIn("SelfUpdater.Begin(",block)
        self.assertNotIn("Process.Start(",block)
        self.assertNotIn("Recover(",block)
        self.assertNotIn("DownloadVerifiedAsync(",block)
    def test_native_three_dpi_gates_preserve_real_update_and_all_ten_fullhd(self):
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        app=src("native-launcher/App.xaml.cs")
        p=src("native-launcher/Services/LauncherR216UpdaterRecoveryRouteWpfProbe.cs")
        self.assertIn("--r216-updater-recovery-route-wpf-report",w)
        self.assertIn("--r216-updater-recovery-route-wpf-report",app)
        self.assertIn("foreach(var dpi in new[]{100,125,150})",p)
        self.assertIn("new MainWindow(skipStartup:true)",p)
        self.assertIn("RouteSyntheticBlockedNativeRecoveryForQa(exe)",p)
        self.assertIn("tests.test_r216_updater_recovery_route",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("SelfUpdater.Begin(",p)
        self.assertNotIn("NativeUpdateRecovery.Recover(",p)
if __name__=="__main__":unittest.main()
