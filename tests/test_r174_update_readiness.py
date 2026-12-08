"""R174: actual WPF release-readiness integration and immutable update safety gate."""
from pathlib import Path
import xml.etree.ElementTree as ET
import unittest

R=Path(__file__).resolve().parents[1]
UI=(R/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
CODE=(R/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
POLICY=(R/"native-launcher/Services/ReleaseStagePolicy.cs").read_text(encoding="utf-8")
RECOVERY=(R/"native-launcher/Services/LauncherRollbackInspector.cs").read_text(encoding="utf-8")
DOWNLOADER=(R/"native-launcher/Services/ReleaseClient.cs").read_text(encoding="utf-8")
PROBE=(R/"native-launcher/Services/ReleaseReadinessLayoutProbe.cs").read_text(encoding="utf-8")
APP=(R/"native-launcher/App.xaml.cs").read_text(encoding="utf-8")
TREE=ET.fromstring(UI)
N="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

def named(tag,name):
    return next(x for x in TREE.iter(N+tag) if x.get("Name")==name)

class R174UpdateReadiness(unittest.TestCase):
    def test_in_window_release_stage_guidance(self):
        for name in ("ReleaseStageReadinessText","LauncherRecoveryStatus"):
            self.assertEqual(named("TextBlock",name).get("TextWrapping"),"Wrap")
        self.assertEqual(named("TextBlock","ReleaseStageReadinessText").get(
            "AutomationProperties.LiveSetting"),"Polite")
        self.assertEqual(named("ListView","AssetsList").get("SelectionChanged"),
                         "ReviewReleaseAsset")
        self.assertEqual(named("Button","DownloadVerifiedAssetButton").get("Click"),
                         "DownloadAsset")
        self.assertEqual(len(list(TREE.iter(N+"TabItem"))),8)

    def test_release_metadata_freshness_fails_closed(self):
        self.assertIn("private bool _releaseMetadataFresh;",CODE)
        method=CODE[CODE.index("    private async Task RefreshReleaseListAsync("):
                    CODE.index("    private void FilterReleases(")]
        self.assertIn("_releaseMetadataFresh=false;",method)
        # R213 moves the true assignment into a shared epoch-gated helper:
        # only a still-current request can declare the release feed fresh.
        gate=CODE[CODE.index("    private bool AcceptReleaseMetadata("):
                  CODE.index("    internal bool VerifySyntheticReleaseOrderForQa()")]
        self.assertIn("if(request!=_releaseCheckEpoch)return false;",gate)
        self.assertIn("_releaseMetadataFresh=true;",gate)
        self.assertIn("if(!AcceptReleaseMetadata(request,releases))return;",method)
        self.assertIn("if(request!=_releaseCheckEpoch)return;",method)
        self.assertIn("RefreshReleaseStageReview();",method)

    def test_real_download_handler_rechecks_before_network(self):
        code=CODE[CODE.index("    private async void DownloadAsset("):
                  CODE.index("    private void OpenGitHubReleases(")]
        self.assertIn("ReleaseStagePolicy.Inspect(release,asset,",code)
        self.assertIn("if (!review.CanStage || release is null || asset is null)",code)
        self.assertLess(code.index("if (!review.CanStage"),code.index("DownloadVerifiedAsync("))
        self.assertIn("DownloadsLog.Text=review.Heading",code)
        self.assertIn("_releasesClient.DownloadVerifiedAsync",code)

    def test_rollback_inspection_is_read_only_and_in_existing_menu(self):
        menu={e.get("Header"):e for e in TREE.iter(N+"MenuItem")}
        self.assertEqual(menu["Review previous launcher recovery"].get("Click"),
                         "InspectLauncherRollback")
        self.assertIn("LauncherRollbackInspector.Inspect(Environment.ProcessPath)",CODE)
        for forbidden in ("File.Delete(", "Directory.Delete(", "File.Copy(",
                          "File.Move(", "Process.Start(", "CopyAsync(",
                          "HttpClient(", "SHA256.HashData("):
            self.assertNotIn(forbidden,RECOVERY)
        self.assertIn("AutomaticRollbackReady",RECOVERY)
        self.assertIn("false);",RECOVERY)

    def test_provenance_preview_never_claims_verified_bytes(self):
        self.assertIn("NOT yet verified against downloaded bytes",POLICY)
        self.assertIn("Back up files and databases separately",POLICY)
        self.assertIn("no automatic addon installation",POLICY)
        self.assertIn("release.Tag.Contains(\"..\"",POLICY)
        self.assertIn("asset.Name.Contains(\"..\"",POLICY)
        self.assertIn("release.Tag)+\"/\"",POLICY)

    def test_actual_download_url_security_strengthened(self):
        source=DOWNLOADER[DOWNLOADER.index("    public async Task<string> DownloadVerifiedAsync("):]
        self.assertIn("asset.Name.Contains(\"..\"",source)
        self.assertIn("releaseTag.Contains(\"..\"",source)
        self.assertIn("uri.AbsolutePath.Equals(",source)
        self.assertIn("Uri.EscapeDataString(asset.Name)",source)
        self.assertIn("SHA256",source)
        self.assertIn("File.Move(temp,final)",source)

    def test_releases_are_still_staged_only(self):
        self.assertIn("No live server files changed.",CODE)
        self.assertIn("SelfUpdater.Begin(downloaded,update.Asset.Sha256!);",CODE)
        self.assertIn("MessageBoxButton.YesNo",CODE)
        self.assertIn("LauncherRecoveryStatus.Text=report.Explanation;",CODE)

    def test_real_wpf_scaled_layout_and_rejected_assets(self):
        for marker in ("new[] {100,125,150}", "new MainWindow(skipStartup:true)",
                       "SetSyntheticReleaseForQa(validDigest:true)",
                       "SetSyntheticReleaseForQa(validDigest:false)",
                       "SetSyntheticReleaseForQa(validDigest:true,fresh:false)",
                       "window.UpdateLayout();", "c.BothPanelsFit",
                       "c.StaleMetadataBlocked"):
            self.assertIn(marker,PROBE)
        self.assertIn("--release-readiness-layout-report",APP)
        self.assertEqual(UI.count("<ScrollViewer"),1)
        self.assertIn('Name="WizardPanelViewport"',UI)
        self.assertIn('VerticalScrollBarVisibility="Hidden"',UI)

if __name__=="__main__":
    unittest.main()
