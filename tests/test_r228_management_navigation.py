"""R228 original WPF task hub routes to actionable but non-executing controls."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R228ManagementNavigation(unittest.TestCase):
    def test_hub_routes_existing_management_tasks(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        nav=m.split("private void NavigateToHubTask(",1)[1].split("internal void OpenTaskHubForQa(",1)[0]
        self.assertIn('if(task.Id=="services")',nav)
        self.assertIn("OpenServerManagement(this,new RoutedEventArgs());",nav)
        self.assertIn('if(task.Id=="accounts")',nav)
        self.assertIn("OpenPlayers(this,new RoutedEventArgs());",nav)
        self.assertIn('if(task.Id=="server")',nav)
        self.assertIn("OpenQuickServer(this,new RoutedEventArgs());",nav)
    def test_service_navigation_never_sends_command_and_requires_verified_identity(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        nav=m.split("private void OpenServerManagement(",1)[1].split("private async void BootstrapSshKey(",1)[0]
        self.assertIn("if(!CurrentServerMatchesVerifiedSession())",nav)
        self.assertIn("OpenQuickServer(sender,e);",nav)
        self.assertIn("MainTabs.SelectedItem=ServersTab;",nav)
        self.assertIn("if(!_advancedServerOpen)",nav)
        self.assertIn("ServiceStatusButton.IsEnabled",nav)
        self.assertIn("FocusAndReveal(target)",nav)
        for forbidden in ("ManageServiceAsync(", "TestRemote(", "BootstrapSshKey(", "CommandAsync(", "ConfirmApproval("):
            self.assertNotIn(forbidden,nav)
    def test_player_deferred_focus_rechecks_eligibility(self):
        m=src("native-launcher/MainWindow.PlayerUsability.cs")
        nav=m.split("private void FocusNextRequiredPlayerField(",1)[1].split("internal string PlayerNextCueTargetForQa",1)[0]
        self.assertIn("if(!current.Enabled)return;",nav)
        self.assertIn("AllTasksOverlay.Visibility==Visibility.Visible",nav)
        self.assertIn("PlayerNextControl(current.TargetName)",nav)
    def test_hosted_native_controller_gate_and_existing_screenshots(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("HubManagementNavigationFocusOnly",p)
        self.assertIn("HubManagementNavigationFocusOnly",w)
        self.assertIn('OpenHub("manage server services","services")',p)
        self.assertIn('OpenHub("player accounts","accounts")',p)
        self.assertIn("ActivateHubTaskForQa(id)",p)
        self.assertIn("tests.test_r228_management_navigation",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
