"""Native R209: standard installed launcher self-updater ONLY; source safety guards."""
import pathlib
import unittest

R=pathlib.Path(__file__).resolve().parents[1]
def read(path):return (R/path).read_text(encoding="utf-8")
class R209OriginalInPlaceUpgrade(unittest.TestCase):
    def test_strict_newer_native_014_with_original_download_path(self):
        self.assertIn('<Version>0.3.14</Version>',read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn('AppVersion = "0.3.14-native-preview"',read("native-launcher/Models/LauncherModels.cs"))
        self.assertIn('v0.3.14-native-preview',read("tools/r209_verify_candidate.py"))
        c=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn('GetReleasesAsync(CancellationToken.None)',c)
        self.assertIn('SelfUpdater.Begin(downloaded,update.Asset.Sha256!)',c)
        self.assertIn('IsExactNativeUpdateAsset',
                      read("native-launcher/Services/ReleaseClient.cs"))
        self.assertIn('at its EXISTING Windows path',c)
        self.assertIn('Apollo/Sunshine registrations and services remain unchanged',c)
    def test_real_original_updater_not_fake_copy_or_apollo_reinstall(self):
        src=read("native-launcher/Services/LauncherR209RealInPlaceUpgradeProbe.cs")
        updater=read("native-launcher/Services/SelfUpdater.cs")
        for value in ('SelfUpdater.ApplyDisposableForQa','relaunchAck:ack',
                      'failAfterCopy:true','Hash(backups[0])==oldHash',
                      'StreamingHostDiscovery.ReadAppList',
                      'StreamingRegistration.ReviewJson',
                      'ReleaseClient.FindLatestNativeUpdate'):
            self.assertIn(value,src)
        self.assertIn('r209-disposable-updater',updater)
        self.assertIn('--r209-disposable-relaunch-ack',updater)
        self.assertIn('NativeUpdateRecovery.Prepare(',updater)
        self.assertIn("Existing launcher EXE remains unchanged",updater)
        self.assertIn('NativeUpdateRecovery.ClearAfterVerifiedSuccess',updater)
        self.assertIn('NativeUpdateRecovery.ClearAfterManagedRollback',updater)
    def test_exact_previous_source_rebuild_and_genuine_native_relaunch(self):
        wf=read(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        app=read("native-launcher/App.xaml.cs")
        self.assertIn("ref: 29279c7e2704757e46c4b90e8a778eff4737b2c0",wf)
        self.assertIn('r209-prior-source/native-launcher/WoWRetailLauncher.csproj',wf)
        self.assertIn('--r209-standard-upgrade-report',app)
        self.assertIn('LauncherR209RealInPlaceUpgradeProbe.Run(old)',app)
        self.assertIn('tests.test_r209_native_update',wf)
        self.assertIn("workflow_dispatch:",wf)
        self.assertIn('tools/r209_verify_candidate.py',wf)
        self.assertIn('r195_verify_screenshots.py',wf)
        self.assertIn('r203_verify_orphan_screenshot.py',wf)
        self.assertIn('wowrs-r209-original-wpf-synthetic-1920x1080',wf)
        self.assertNotIn('-p:RP6PortableQa=true',wf)
        self.assertNotIn('RUN-R209',wf)
    def test_sha256_metadata_preview_not_published_or_installed(self):
        vf=read("tools/r209_verify_candidate.py")
        wf=read(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn('publish_authorized',vf)
        self.assertIn('github_release_created',vf)
        self.assertIn('sha256:',vf)
        self.assertIn('RELEASE-METADATA-PREVIEW.json',wf)
        self.assertIn('publish_authorized=$false',wf)
        self.assertIn('github_release_created=$false',wf)
        self.assertNotIn('gh release create',wf)
        self.assertNotIn('actions/create-release',wf)
if __name__=="__main__":unittest.main()
