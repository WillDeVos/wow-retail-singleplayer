"""R177: real native server-wizard stage guidance and protected transfer gating."""
from pathlib import Path
import xml.etree.ElementTree as ET
import unittest

R=Path(__file__).resolve().parents[1]
UI=(R/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
CODE=(R/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
POLICY=(R/"native-launcher/Services/ServerStagePolicy.cs").read_text(encoding="utf-8")
REMOTE=(R/"native-launcher/Services/RemoteServer.cs").read_text(encoding="utf-8")
PROBE=(R/"native-launcher/Services/ServerStageLayoutProbe.cs").read_text(encoding="utf-8")
APP=(R/"native-launcher/App.xaml.cs").read_text(encoding="utf-8")
TREE=ET.fromstring(UI)
N="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

def named(tag,name):
    return next(e for e in TREE.iter(N+tag) if e.attrib.get("Name")==name)

class R177Source(unittest.TestCase):
    def test_existing_server_stage_action_has_visible_next_step(self):
        self.assertEqual(named("Button","StagePackageButton").get("Click"),"UploadServerPackage")
        self.assertEqual(named("Button","StagePackageButton").get("IsEnabled"),"False")
        status=named("TextBlock","StagePackageReadinessText")
        self.assertEqual(status.get("TextWrapping"),"Wrap")
        self.assertEqual(status.get("AutomationProperties.LiveSetting"),"Polite")
        self.assertIsNotNone(named("StackPanel","WizardAdvancedPanel"))

    def test_authentication_and_server_identity_are_checked(self):
        code=CODE[CODE.index("    private bool CurrentServerMatchesVerifiedSession()"):
                  CODE.index("    private void FilterReleaseAssets()")]
        self.assertIn("_serverSessionVerified",code)
        for setting in ("ServerHost","ServerSshUser","ServerSshPort","ServerPlatform",
                        "ServerSshKeyPath","ServerHostKeySha256"):
            self.assertIn("_settings."+setting,code)
        self.assertIn("ServerStagePolicy.Review(",code)
        self.assertIn("StagePackageButton.IsEnabled=decision.CanStage",code)

    def test_path_and_receipt_metadata_fail_closed(self):
        for text in ("Path.IsPathFullyQualified(fullPath)",
                     "Path.IsPathFullyQualified(packageRoot)",
                     "Path.GetFullPath(fullPath)",
                     "Path.Combine(packageRoot,tag,fileName)",
                     "DigestPattern.IsMatch(asset.Sha256)",
                     "asset.Component is not",
                     "remoteFolder.Contains(\"..\""):
            self.assertIn(text,POLICY)
        self.assertIn("NOT a server installation",POLICY)
        for forbidden in ("File.Delete(", "Directory.Delete(", "Process.Start(",
                          "File.Copy(", "File.Move(", "HttpClient(", "SftpClient("):
            self.assertNotIn(forbidden,POLICY)

    def test_no_stale_download_survives_failed_new_download(self):
        code=CODE[CODE.index("    private async void DownloadAsset("):
                  CODE.index("    private void OpenGitHubReleases(")]
        self.assertIn("_stagedVerifiedThisSession=false;",code)
        self.assertIn("_stagedFile=null;",code)
        self.assertIn("_stagedAsset=null;",code)
        self.assertIn("_stagedReleaseTag=null;",code)
        self.assertLess(code.index("_stagedVerifiedThisSession=false"),
                        code.index("_releasesClient.DownloadVerifiedAsync("))
        self.assertGreater(code.index("_stagedVerifiedThisSession=true"),
                           code.index("await _releasesClient.DownloadVerifiedAsync("))
        self.assertIn("RefreshStagePackageReadiness();",code)

    def test_server_stage_click_has_double_gate_and_confirmation(self):
        code=CODE[CODE.index("    private async void UploadServerPackage("):
                  CODE.index("    private string SelectedService()")]
        self.assertEqual(code.count("decision=CurrentStageDecision();"),2)
        self.assertIn("if (!decision.CanStage",code)
        self.assertIn("MessageBoxButton.YesNo",code)
        self.assertLess(code.index("MessageBoxButton.YesNo"),code.index(
            "_remote.StageVerifiedPackageAsync("))
        self.assertIn("_stagePackageBusy=true;",code)
        self.assertIn("SshFailureSummary.Describe(ex)",code)
        self.assertNotIn("Fail(\"Remote staging refused\",ex)",code)
        self.assertIn("_stagePackageBusy=false;",code)

    def test_remote_does_recheck_sha_and_refuse_overwrite(self):
        remote=REMOTE[REMOTE.index("    public async Task<string> StageVerifiedPackageAsync("):
                      REMOTE.index("    public async Task<string> BackupLinuxDatabasesAsync(")]
        self.assertIn("SHA256.HashData(local)",remote)
        self.assertIn("Pin(sftp,profile);",remote)
        self.assertIn("SHA256.HashData(verify)",remote)
        self.assertIn('if (sftp.Exists(destination))',remote)
        self.assertIn('if (sftp.Exists(temp))',remote)
        self.assertIn("sftp.RenameFile(temp,destination)",remote)

    def test_ui_state_refreshes_on_platform_and_identity_changes(self):
        for tag,name,event in (("ComboBox","ServerPlatform","StageServerPlatformChanged"),
                               ("TextBox","ServerHost","StageServerIdentityChanged"),
                               ("TextBox","ServerPort","StageServerIdentityChanged"),
                               ("TextBox","ServerFingerprint","StageServerIdentityChanged")):
            key="SelectionChanged" if tag=="ComboBox" else "TextChanged"
            self.assertEqual(named(tag,name).get(key),event)
        tab_route=CODE[CODE.index("    private void TabsChanged("):
                       CODE.index("    private async void RefreshReleases(")]
        self.assertIn("if (MainTabs.SelectedItem==ServersTab)",tab_route)
        self.assertIn("RefreshStagePackageReadiness();",tab_route)
        self.assertIn("RefreshServiceActionReadiness();",tab_route)

    def test_wpf_density_probe_uses_offline_synthetic_state(self):
        for m in ("new[] {100,125,150}", "new MainWindow(skipStartup:true)",
                  "SetSyntheticServerStageForQa(verified:true,authenticated:true)",
                  "SetSyntheticServerStageForQa(verified:false,authenticated:true)",
                  "SetSyntheticServerStageForQa(verified:true,authenticated:false)",
                  "window.UpdateLayout();"):
            self.assertIn(m,PROBE)
        self.assertIn("--server-stage-layout-report",APP)
        self.assertEqual(UI.count("<ScrollViewer"),1)
        self.assertIn('Name="WizardPanelViewport"',UI)
        self.assertIn('VerticalScrollBarVisibility="Hidden"',UI)

    def test_trinitycore_compatibility_and_client_writes_absent(self):
        for forbidden in ("WorldSocket","AuthCheckSeed","build_auth_key",
                          "ClientManager","CopyAsync(", "Directory.Delete("):
            self.assertNotIn(forbidden,POLICY)
        self.assertEqual(len(list(TREE.iter(N+"TabItem"))),8)
    def test_compact_server_page_has_hidden_touch_viewport(self):
        for marker in ("private static bool NoVisiblePageScrollbars(TabItem tab)",
                       "VerticalScrollBarVisibility==ScrollBarVisibility.Hidden",
                       "HorizontalScrollBarVisibility==ScrollBarVisibility.Disabled",
                       "PanningMode==PanningMode.VerticalOnly",
                       "NoVisiblePageScrollbars(window.ServersTab)"):
            self.assertIn(marker,PROBE)
        self.assertNotIn("window.ServersTab.Content is Grid root",PROBE)

if __name__=="__main__":
    unittest.main()
