"""R219 late recovery after verified download, before native helper handoff."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R219LateUpdateRecovery(unittest.TestCase):
    def test_postdownload_recheck_precedes_handoff_and_success_message(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        start=m.index("var downloaded=await _releasesClient.DownloadVerifiedAsync(")
        gate=m.index("if(RoutePendingNativeRecoveryBeforeHandoff())return;",start)
        self.assertLess(gate,m.index("SelfUpdater.Begin(downloaded",start))
        self.assertLess(gate,m.index('DownloadsLog.Text="SHA-256 verified.',start))
        self.assertIn("if(RoutePendingNativeRecoveryBeforeHandoff())return;",m[gate+1:])
    def test_common_route_never_executes_recovery_or_helper(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        block=m.split("private bool RoutePendingNativeRecoveryBeforeHandoff()",1)[1].split("// Hosted-only fixture",1)[0]
        self.assertIn("NativeUpdateRecovery.ReviewBeforeNewUpdate(NativeUpdateInstalledExe)",block)
        self.assertIn("PresentBlockedNativeRecovery(readiness,false);",block)
        for marker in ("SelfUpdater.Begin(","Process.Start(","Recover(","DownloadVerifiedAsync("):
            self.assertNotIn(marker,block)
    def test_compiled_three_dpi_fixture_and_historical_gates(self):
        p=src("native-launcher/Services/LauncherR217RecoveryRecheckWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        for marker in ("CleanHandoffAllowed","LateReceiptRoutesRecovery","RouteSyntheticNativeHandoffForQa()","writing-r219-late"):
            self.assertIn(marker,p)
        for marker in ("CleanHandoffAllowed","LateReceiptRoutesRecovery","tests.test_r219_late_update_recovery","Genuine built standard WPF in-place update","Render nine TRUE original WPF synthetic","Upload one independent original-WPF orphan-status"):
            self.assertIn(marker,w)
if __name__=="__main__":unittest.main()
