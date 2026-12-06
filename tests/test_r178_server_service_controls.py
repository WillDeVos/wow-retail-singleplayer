"""R178: original WPF status-first service management without remote operations."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
XAML=(ROOT/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
MAIN=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
POLICY=(ROOT/"native-launcher/Services/ServerServiceActionPolicy.cs").read_text(encoding="utf-8")
REMOTE=(ROOT/"native-launcher/Services/RemoteServer.cs").read_text(encoding="utf-8")
PROBE=(ROOT/"native-launcher/Services/ServerServiceControlsLayoutProbe.cs").read_text(encoding="utf-8")
APP=(ROOT/"native-launcher/App.xaml.cs").read_text(encoding="utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
UI=ET.fromstring(XAML)
def named(tag,name):
    return next(e for e in UI.iter(NS+tag) if e.get("Name")==name)

class R178OriginalServiceControls(unittest.TestCase):
    def test_exact_existing_buttons_become_status_first(self):
        for name,handler in (("ServiceStatusButton","ServerStatus"),
                             ("ServiceStartButton","ServerStart"),
                             ("ServiceStopButton","ServerStop"),
                             ("ServiceRestartButton","ServerRestart")):
            button=named("Button",name)
            self.assertEqual(button.get("Click"),handler)
            self.assertEqual(button.get("IsEnabled"),"False")
        status=named("TextBlock","ServiceActionReadinessText")
        self.assertEqual(status.get("TextWrapping"),"Wrap")
        self.assertEqual(status.get("AutomationProperties.LiveSetting"),"Polite")

    def test_real_native_identity_change_invalidates_prior_state(self):
        for name in ("ServerHost","ServerUser","ServerPort","ServerFingerprint","ServerKeyPath"):
            self.assertEqual(named("TextBox",name).get("TextChanged"),"StageServerIdentityChanged")
        self.assertEqual(named("ComboBox","ServerPlatform").get("SelectionChanged"),
                         "StageServerPlatformChanged")
        self.assertEqual(named("ComboBox","ServerService").get("SelectionChanged"),
                         "ServiceSelectionChanged")
        for event in ("Checked","Unchecked"):
            self.assertEqual(named("CheckBox","UseSystemSudo").get(event),"ServiceScopeChanged")
        self.assertIn("InvalidateServiceObservation();",MAIN)
        self.assertIn("if (!sameSession) InvalidateServiceObservation();",MAIN)

    def test_policy_requires_recent_exact_observation_and_verified_ssh(self):
        for marker in ("!identicalSavedSshIdentity", "!authenticated",
                       "TimeSpan.FromMinutes(2)","CheckedAtUtc>now",
                       "lastRead.Value.Service!=service",
                       "lastRead.Value.Platform!=platform",
                       "lastRead.Value.SystemScope!=systemScope",
                       'service is not ("worldserver" or "bnetserver")',
                       "systemScope && platform!=\"Linux\""):
            self.assertIn(marker,POLICY)
        self.assertIn("Service is running",POLICY)
        self.assertIn("Service is stopped",POLICY)
        self.assertIn("status succeeds",POLICY)

    def test_systemd_stopped_is_valid_only_if_unit_loaded(self):
        self.assertIn("LoadState=loaded",POLICY)
        self.assertIn("ActiveState=inactive",POLICY)
        self.assertIn("ActiveState=failed",POLICY)
        self.assertIn("fields.Length!=2",POLICY)
        self.assertIn("systemctl --user show -p LoadState -p ActiveState",REMOTE)
        self.assertIn("systemctl show -p LoadState -p ActiveState",REMOTE)
        self.assertIn('if (action is not ("status" or "start" or "stop" or "restart"))',REMOTE)
        self.assertIn("Only explicit start, stop and restart are allowed.",REMOTE)

    def test_remote_mutation_remains_explicitly_approved_and_rechecked(self):
        body=MAIN[MAIN.index("    private async Task ManageServiceAsync("):
                  MAIN.index("    private void BrowseLocalServer(")]
        self.assertGreaterEqual(body.count("CurrentServiceActionReadiness();"),2)
        self.assertIn("MessageBoxButton.YesNo",body)
        self.assertIn("_serviceActionBusy=true;",body)
        self.assertIn("SetServiceObservation(null); // Never reuse state after an operation starts.",body)
        self.assertLess(body.index("MessageBoxButton.YesNo"),body.index(
            "_remote.ManageSystemServiceAsync("))
        self.assertIn("ServerServiceActionPolicy.ReadServiceState(",body)
        self.assertIn("SshFailureSummary.Describe(ex)",body)
        self.assertNotIn("Fail(\"Remote service action refused\",ex)",body)
        self.assertNotIn("ex.Message",body)
        self.assertIn("NOT verified",body)
        self.assertIn("ServerSudoPassword.Clear();",body)
        self.assertIn("RefreshServiceActionReadiness();",body)

    def test_status_not_conflated_with_installation_or_game_client(self):
        for forbidden in ("File.Delete(", "Directory.Delete(", "Process.Start(",
                          "new SshClient(", "new SftpClient(", "CopyAsync(",
                          "WorldSocket", "AuthCheckSeed", "build_auth_key",
                          "File.Move(", "File.Copy("):
            self.assertNotIn(forbidden,POLICY)
        self.assertEqual(len(list(UI.iter(NS+"TabItem"))),8)
        self.assertNotIn("<ScrollViewer",XAML)

    def test_native_test_uses_production_policy_and_offline_fixtures(self):
        project=(ROOT/"tests/r178-service-controls/ServiceControls.Tests.csproj").read_text(encoding="utf-8")
        tests=(ROOT/"tests/r178-service-controls/Program.cs").read_text(encoding="utf-8")
        self.assertIn("../../native-launcher/Services/ServerServiceActionPolicy.cs",project)
        self.assertIn("synthetic=true network=false client_io=false",tests)
        self.assertIn("future observation refused",tests)
        self.assertIn("missing Linux unit cannot be treated as installed",tests)

    def test_real_wpf_window_tests_all_three_densities_and_invalidation(self):
        for phrase in ("new[] {100,125,150}","new MainWindow(skipStartup:true)",
                       "SetSyntheticServerStageForQa(verified:false,authenticated:true)",
                       "SetSyntheticServiceObservationForQa(\"running\")",
                       "SetSyntheticServiceObservationForQa(\"stopped\")",
                       "window.ServerHost.Text=", "window.UpdateLayout();",
                       "x.VisibleAndInsideWindow", "x.NoPageScrollbars"):
            self.assertIn(phrase,PROBE)
        self.assertIn("--service-controls-layout-report",APP)

    def test_r179_expiry_refreshes_visible_controls_without_remote_work(self):
        for marker in ("using System.Windows.Threading;",
                       "DispatcherTimer _serviceStatusExpiryTimer",
                       "_serviceStatusExpiryTimer.Tick",
                       "_serviceStatusExpiryTimer.Stop();",
                       "_serviceStatusExpiryTimer.Start();",
                       "ServerServiceActionPolicy.StatusLifetime"):
            self.assertIn(marker,MAIN)
        self.assertIn('"Status expired"',POLICY)
        self.assertIn("Select Check status again; service actions are disabled.",POLICY)
        self.assertIn("RefreshServiceActionReadinessForQa(",PROBE)
        self.assertIn("checkedAt.Add(ServerServiceActionPolicy.StatusLifetime).AddSeconds(1)",PROBE)
        self.assertIn("bool ExpiredStatusBlocks",PROBE)
        self.assertIn("x.ExpiredStatusBlocks",PROBE)
        native=(ROOT/"tests/r178-service-controls/Program.cs").read_text(encoding="utf-8")
        self.assertIn("expired snapshot keeps read-only refresh",native)
        self.assertIn("expired snapshot gives an explicit refresh next step",native)
        self.assertIn("No connections",PROBE)

if __name__=="__main__":
    unittest.main()
