"""Native R209: standard installed launcher self-updater ONLY; source safety guards."""
import pathlib
import unittest

R=pathlib.Path(__file__).resolve().parents[1]
def read(path):return (R/path).read_text(encoding="utf-8")
class R209OriginalInPlaceUpgrade(unittest.TestCase):
    def test_strict_newer_native_015_with_original_download_path(self):
        self.assertIn('<Version>0.3.15</Version>',read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn('AppVersion = "0.3.15-native-preview"',read("native-launcher/Models/LauncherModels.cs"))
        self.assertIn('v0.3.15-native-preview',read("tools/r209_verify_candidate.py"))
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
        self.assertIn("ref: 89a32e2ee7875d3384e02bc831b29e9f42635d05",wf)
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
    def test_owner_preview_uses_published_source_baseline_and_strict_recovery(self):
        w=read(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        probe=read("native-launcher/Services/LauncherR209RealInPlaceUpgradeProbe.cs")
        app=read("native-launcher/App.xaml.cs")
        self.assertIn("ref: 89a32e2ee7875d3384e02bc831b29e9f42635d05",w)
        self.assertIn("from 0.3.14 to 0.3.15",w)
        self.assertIn('oldVersion.StartsWith("0.3.14"',probe)
        self.assertIn('newVersion.StartsWith("0.3.15"',probe)
        self.assertIn("R209_ORIGINAL_STANDARD_0.3.15_RELAUNCH_OK",app)
        self.assertIn("R199_ORIGINAL_NATIVE_ABRUPT_RECOVERY_REPORT_MISSING",w)
        self.assertIn("ChildWasActuallyKilled",w)
        self.assertIn("TamperedBackupRefused",w)
        self.assertIn("ReceiptRemovedAfterRecovery",w)
        self.assertIn("FailureStage=LauncherR199AbruptUpdateProbe.DiagnosticStage",app)
        self.assertIn("Passed=false,SyntheticOnly=true",app)
    def test_future_feed_and_recovery_probe_versions_agree(self):
        main=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn('const string tag="v0.3.16-native-preview";',main)
        for probe in ("LauncherR211NativeUpdateCheckWpfProbe",
                      "LauncherR214NativeRecoveryPreflightWpfProbe",
                      "LauncherR216UpdaterRecoveryRouteWpfProbe"):
            code=read("native-launcher/Services/"+probe+".cs")
            self.assertIn("Install v0.3.16-native-preview",code)
            self.assertNotIn("Install v0.3.15-native-preview",code)
        # Do not let a stale same-version assertion silently negate
        # the positive clean-offer or post-recovery eligibility checks.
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
