"""R207: source-only Linux setup video defect regression. No remote contact."""
import pathlib
import unittest

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path): return (ROOT/path).read_text(encoding="utf-8")

class R207LinuxSetupDeadEnd(unittest.TestCase):
    def test_video_reproduced_release_router_is_linux_only(self):
        src=read("native-launcher/MainWindow.xaml.cs")
        xaml=read("native-launcher/MainWindow.xaml")
        self.assertIn('OpenLinuxServerReleases',src)
        self.assertIn('DownloadPlatform.SelectedIndex=1',src)
        self.assertIn('ServerLinuxReleasePolicy.IsLinux71240Candidate',src)
        self.assertIn('DownloadVerifiedAssetButton.IsEnabled=false;',src)
        self.assertIn('Click="OpenLinuxServerReleases"',xaml)
        self.assertIn('Click="ReturnFromServerReleases"',xaml)
        self.assertIn('MainTabs.SelectedItem==ReleasesTab && _serverReleaseContext',
                      read("native-launcher/MainWindow.Controller.cs"))
        self.assertIn('ReturnFromServerReleases(this,new RoutedEventArgs())',
                      read("native-launcher/MainWindow.Controller.cs"))

    def test_readonly_path_discovery_and_stale_identity_gate(self):
        src=read("native-launcher/Services/ServerCustomInstallProbe.cs")
        ui=read("native-launcher/MainWindow.xaml.cs")
        for token in ('test -x','test -d','TryCommand','Parse(',
                      'RequestedOriginalBuild="12.1.7.71240"',
                      'NOT verified'):
            self.assertIn(token,src)
        for token in ('CurrentServerMatchesVerifiedSession()',
                      'identityEpoch!=_serverVerificationEpoch',
                      'pathEpoch!=_customInstallEpoch',
                      'ServerCustomInstallProbe.Parse(response)',
                      '_customInstallFinding=null;'):
            self.assertIn(token,ui)
        self.assertNotIn('sudo ',src)
        self.assertNotIn('find /',src)

    def test_actual_hosted_wpf_acceptance_not_visual_mock(self):
        probe=read("native-launcher/Services/LauncherR207LinuxWizardWpfProbe.cs")
        app=read("native-launcher/App.xaml.cs")
        workflow=read(".github/workflows/r207-native-linux-setup-fullhd.yml")
        self.assertIn('new MainWindow(skipStartup:true)',probe)
        self.assertIn('foreach(var dpi in new[]{100,125,150})',probe)
        self.assertIn('ControllerActionForQa(LauncherPadAction.Back)',probe)
        self.assertIn('ControllerActionForQa(LauncherPadAction.Activate)',probe)
        self.assertIn('--r207-linux-server-wizard-report',app)
        self.assertIn('LauncherR207LinuxWizardWpfProbe.Run()',app)
        self.assertIn('tests.test_r207_linux_setup_deadend',workflow)
        self.assertIn('--r207-linux-server-wizard-report',workflow)
        self.assertIn('r195_verify_screenshots.py',workflow)
        self.assertIn('r203_verify_orphan_screenshot.py',workflow)

if __name__=="__main__":
    unittest.main()
