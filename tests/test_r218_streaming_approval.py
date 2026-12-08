"""R218 native original RP6 WPF Apollo/Sunshine post-owner-approval UAC recheck."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R218PreUacRecheck(unittest.TestCase):
    def test_registration_rechecks_exact_default_provider_after_owner_approval(self):
        main=src("native-launcher/MainWindow.xaml.cs")
        safety=src("native-launcher/Services/StreamingApprovalRecheck.cs")
        start=main.index('var afterApproval=StreamingRegistration.Inspect(provider,executable);')
        safetyCheck=main.index('var preUac=StreamingApprovalRecheck.Registration(',start)
        refused=main.index('if(!preUac.Allowed)',safetyCheck)
        elevated=main.index('using var elevated=StreamingRegistration.StartElevated(provider);',refused)
        self.assertLess(start,safetyCheck)
        self.assertLess(safetyCheck,refused)
        self.assertLess(refused,elevated)
        self.assertIn('if(approved.Decision!="Missing" || now.Decision!="Missing")',safety)
        self.assertIn('No Windows UAC requested',safety)
        self.assertIn('IsSelectedStreamingProvider(provider)',main)
    def test_restart_rechecks_original_verified_exact_service_after_modal(self):
        main=src("native-launcher/MainWindow.xaml.cs")
        safety=src("native-launcher/Services/StreamingApprovalRecheck.cs")
        start=main.index('var restartAfterApproval=StreamingHostRestart.Inspect(provider,')
        recheck=main.index('var preRestartUac=StreamingApprovalRecheck.Restart(',start)
        refused=main.index('if(!preRestartUac.Allowed)',recheck)
        elevated=main.index('using var elevated=StreamingHostRestart.StartElevated(provider);',refused)
        self.assertLess(start,recheck)
        self.assertLess(recheck,refused)
        self.assertLess(refused,elevated)
        self.assertIn('if(!approved.CanRestart || !now.CanRestart)',safety)
        self.assertIn('No Windows UAC restart requested',safety)
        self.assertIn('PresentRestartApprovalRefusal(provider,preRestartUac.Guidance);',main)
    def test_genuine_original_3dpi_wpf_and_all_10_fullhd_preserved(self):
        app=src("native-launcher/App.xaml.cs")
        probe=src("native-launcher/Services/LauncherR218StreamingApprovalWpfProbe.cs")
        workflow=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        for marker in ('foreach(var dpi in new[]{100,125,150})',
                       'new MainWindow(skipStartup:true)',
                       'PresentSyntheticStreamingApprovalRecheckForQa(',
                       'win.StreamingProvider.SelectedIndex=1',
                       'win.RegisterStreamingButton.MinHeight>=44'):
            self.assertIn(marker,probe)
        self.assertIn('--r218-streaming-approval-recheck-wpf-report',app)
        self.assertIn('--r218-streaming-approval-recheck-wpf-report',workflow)
        self.assertIn('tests.test_r218_streaming_approval',workflow)
        self.assertIn('Render nine TRUE original WPF synthetic',workflow)
        self.assertIn('Upload one independent original-WPF orphan-status',workflow)
        self.assertIn('Genuine built standard WPF in-place update',workflow)
        for prohibited in ('StartElevated(', 'ApplyForCurrentProcess(', 'RestartElevated(', 'Process.Start('):
            self.assertNotIn(prohibited,probe)
if __name__=="__main__":unittest.main()
