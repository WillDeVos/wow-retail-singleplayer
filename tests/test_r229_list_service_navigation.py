"""R229 independent list-only navigation and original service next-step focus."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R229ListServiceNavigation(unittest.TestCase):
    def test_overview_plainly_reports_unverified_compatibility_and_keeps_server_setup(self):
        main=src("native-launcher/MainWindow.xaml.cs")
        refresh=main.split("private void RefreshSetupGuide()",1)[1].split(
            "private void RefreshFirstRunTaskGuidance()",1)[0]
        self.assertIn("SetupCompatibilityStatus.Text=LauncherCompatibilityStatus.Describe(",refresh)
        self.assertNotIn("var compatible=hasCopy",refresh)
        xaml=src("native-launcher/MainWindow.xaml")
        self.assertIn('Name="SetupCompatibilityStatus"',xaml)
        self.assertIn('Name="OverviewReadinessDetails"',xaml)
        status=src("native-launcher/Services/LauncherCompatibilityStatus.cs")
        self.assertIn("Client/server version unsupported",status)
        self.assertIn("Safe server preparation remains available",status)
        self.assertIn("gameplay is not verified",status)
        step=src("native-launcher/Services/SetupNextStepPolicy.cs")
        self.assertIn("bool hasVerifiedClientCopy",step)
        self.assertIn("Prepare your private server independently",step)
    def test_existing_list_action_independent_of_player_fields(self):
        p=src("native-launcher/MainWindow.PlayerUsability.cs")
        cue=p.split("private LauncherR198PlayerNextFieldPolicy.Cue CurrentPlayerListCue()",1)[1].split("private void OpenPlayerListReview()",1)[0]
        self.assertIn("ManagementLifecycleBlocked||ManagementActionBusy",cue)
        self.assertIn("!PlayerTransportVerifiedForAction()",cue)
        self.assertIn("CurrentPlayerFormReview().CanList",cue)
        self.assertNotIn("PlayerPassword.",cue)
        self.assertNotIn("PlayerUsername.",cue)
        nav=p.split("private void OpenPlayerListReview()",1)[1].split("private void JumpToPlayerDetails",1)[0]
        self.assertIn("if(!current.Enabled)return;",nav)
        self.assertIn("FocusAndReveal(target)",nav)
        self.assertNotIn("ListAccounts(",nav)
        self.assertNotIn("CreateAccount(",nav)
        self.assertIn('new LauncherTask("account-list","List player accounts"',src("native-launcher/Services/LauncherTaskCatalog.cs"))
        self.assertIn('if(task.Id=="account-list")',src("native-launcher/MainWindow.xaml.cs"))
    def test_service_guidance_only_targets_enabled_status(self):
        s=src("native-launcher/MainWindow.ServerGuidedFocus.cs")
        self.assertIn("_advancedServerOpen&&ServiceStatusButton is {IsEnabled:true}",s)
        self.assertIn("ServerAdvancedExpander is {IsExpanded:true}",s)
        self.assertIn("nameof(ServiceStatusButton)=>ServiceStatusButton",s)
        self.assertNotIn("ManageServiceAsync(",s)
        self.assertNotIn("ServerStatus(",s)
    def test_original_hosted_gate_preserves_all_existing_gates(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("ListOnlyAndServiceNextStepFocus",p)
        self.assertIn("ListOnlyAndServiceNextStepFocus",w)
        self.assertIn('OpenHub("list player accounts","account-list")',p)
        self.assertIn("!win.CreatePlayerAccountButton.IsEnabled",p)
        self.assertIn("tests.test_r229_list_service_navigation",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
