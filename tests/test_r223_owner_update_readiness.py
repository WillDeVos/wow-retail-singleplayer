"""R223 old installed launcher eligibility and honest current update guidance."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R223OwnerUpdateReadiness(unittest.TestCase):
    def test_no_false_up_to_date_when_unavailable(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        r=src("native-launcher/Services/ReleaseClient.cs")
        self.assertIn("DescribeUnavailableNativeUpdate(_releases,LauncherConstants.AppVersion)",m)
        self.assertIn('ShowLauncherNotice(unavailable,"No verified launcher update available",',m)
        self.assertNotIn('"Launcher is up to date"',m)
        self.assertIn("release feed is empty",r)
        self.assertIn("A newer native release",r)
        self.assertIn("No installation is permitted",r)
    def test_exact_legacy_source_compiled_and_only_selector_invoked(self):
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        p=src("tools/r223-legacy-update-contract/Program.cs")
        proj=src("tools/r223-legacy-update-contract/R223LegacyUpdateContract.csproj")
        self.assertIn("ref: 6b44fa35c7c07570c1f3f6f7de143b90ff1b5877",w)
        self.assertIn("r223-legacy-source/native-launcher/WoWRetailLauncher.csproj",proj)
        self.assertIn("<SelfContained>true</SelfContained>",proj)
        self.assertIn("SelfContained=true;PublishSingleFile=false;RuntimeIdentifier=win-x64",proj)
        self.assertIn("ReleaseClient.FindLatestNativeUpdate(",p)
        self.assertIn("SHA256.HashData(file)",p)
        self.assertIn("LegacyUpdaterExecuted=false",p)
        self.assertNotIn("SelfUpdater.Begin(",p)
        self.assertNotIn("SelfUpdater.Apply(",p)
        self.assertNotIn("DownloadVerifiedAsync(",p)
        self.assertNotIn("GetReleasesAsync(",p)
        self.assertIn("R223_LEGACY_RECEIPT_REFUSED",w)
    def test_hosted_original_wpf_rechecks_and_existing_gates(self):
        p=src("native-launcher/Services/LauncherR211NativeUpdateCheckWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("MissingMetadataAndEmptyFeedNotCurrent",p)
        self.assertIn("MissingMetadataAndEmptyFeedNotCurrent",w)
        self.assertIn("SetSyntheticEmptyNativeFeedForQa()",p)
        self.assertIn("tests.test_r223_owner_update_readiness",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
