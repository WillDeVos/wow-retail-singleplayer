"""R232 source integration and native isolated installation-bundle acceptance."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[1]
def read(p):return (R/p).read_text(encoding="utf-8")
class R232(unittest.TestCase):
    def test_real_extraction_and_no_overwrite(self):
        s=read("native-launcher/Services/ServerInstallBundle.cs")
        for needle in ("SHA256.HashData(source)","FileMode.CreateNew","TarReader","ZipArchive","MaxExpandedBytes","Directory.Move(pending,final)","Directory.Delete(pending,true)","FileAttributes.ReparsePoint"):
            self.assertIn(needle,s)
        for forbidden in ("Process.Start","RemoteServer","SftpClient","MySqlConnection","DROP DATABASE"):
            self.assertNotIn(forbidden,s)
    def test_ui_gate_and_isolated_fixture(self):
        s=read("native-launcher/MainWindow.ServerInstallBundle.cs")
        self.assertIn("CurrentStageDecision().CanStage",s)
        self.assertIn("LauncherApprovalDialog.Ask",s)
        self.assertIn("epoch!=_serverVerificationEpoch",s)
        self.assertIn("ServerInstallBundle.Prepare",s)
        self.assertNotIn("_selectedCopy",s)
        xaml=read("native-launcher/MainWindow.xaml")
        self.assertIn('Name="PrepareInstallBundleButton"',xaml)
        self.assertGreater(xaml.index('Name="PrepareInstallBundleButton"'),xaml.index('Name="ServiceRestartButton"'))
        self.assertIn('Visibility="Collapsed"',xaml.split('Name="PrepareInstallBundleButton"',1)[1].split('/>',1)[0])
        self.assertIn("PrepareInstallBundleButton.Visibility=HasEligibleInstallBundle()",read("native-launcher/MainWindow.xaml.cs"))
        self.assertIn("ServerInstallBundleSelfTest.Run()",read("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs"))
        self.assertIn("IsolatedServerInstallBundle",read(".github/workflows/r209-native-standard-self-update-fullhd.yml"))
        self.assertIn("OwnsPreparedInstall(context)",s)
        self.assertIn("ServerInstallBundle.CreateTransport(context.Bundle",s)
        self.assertIn("_remote.StageVerifiedPackageAsync(profile,transport.FilePath,transport.Sha256",s)
        self.assertIn('Name="StagePreparedInstallButton"',xaml)
if __name__=="__main__":unittest.main()
