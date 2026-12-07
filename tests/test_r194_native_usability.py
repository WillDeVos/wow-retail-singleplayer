"""R194: original WPF server/player usability and strictly synthetic imagery."""
import pathlib
import unittest
import xml.etree.ElementTree as ET

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R194NativeUsability(unittest.TestCase):
    def test_exact_native_version(self):
        self.assertIn("<Version>0.3.4</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn("0.3.4-native-preview",read("native-launcher/Models/LauncherModels.cs"))

    def test_workspaces_preserved_and_quick_actions_safe(self):
        root=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        for name,handler in (("OverviewServerShortcut","OpenQuickServer"),
                             ("OverviewPlayersShortcut","OpenQuickPlayers")):
            matches=[x for x in root.iter() if x.attrib.get("Name")==name]
            self.assertEqual(len(matches),1)
            self.assertEqual(matches[0].attrib["Click"],handler)
        src=read("native-launcher/MainWindow.PlayerUsability.cs")
        self.assertIn("MainTabs.SelectedItem=ServersTab;",src)
        self.assertIn("MainTabs.SelectedItem=AccountsTab;",src)
        self.assertIn("FocusAndReveal(SoapUsername)",src)
        self.assertIn("FocusAndReveal(ServerHost)",src)
        self.assertNotIn("RunAsync(",src)
        self.assertNotIn("CreateAsync(",src)
        self.assertNotIn("ResetPasswordAsync(",src)
        self.assertNotIn("Process.Start(",src)

    def test_player_fields_have_live_nonsecret_guidance(self):
        root=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        expected={"SoapUsername":"TextChanged","SoapPassword":"PasswordChanged",
                  "PlayerUsername":"TextChanged","PlayerPassword":"PasswordChanged"}
        for name,evt in expected.items():
            items=[x for x in root.iter() if x.attrib.get("Name")==name]
            self.assertEqual(len(items),1)
            self.assertEqual(items[0].attrib[evt],
                "AdminUsernameChanged" if name=="SoapUsername" else
                "AdminPasswordChanged" if name=="SoapPassword" else
                "PlayerCredentialsChanged" if evt=="TextChanged" else "PlayerPasswordChanged")
        for name in ("PlayerAdminReadiness","PlayerActionReadiness",
                     "PlayerTransportReadiness"):
            self.assertEqual(len([x for x in root.iter() if x.attrib.get("Name")==name]),1)
        for name in ("CreatePlayerAccountButton","ResetPlayerPasswordButton",
                     "ListPlayerAccountsButton"):
            items=[x for x in root.iter() if x.attrib.get("Name")==name]
            self.assertEqual(len(items),1)
            self.assertEqual(items[0].attrib["IsEnabled"],"False")
        source=read("native-launcher/MainWindow.PlayerUsability.cs")
        self.assertIn("AdminUsernameChanged",source)
        self.assertIn("AdminPasswordChanged",source)
        self.assertIn("InvalidatePlayerListVerification();",source)
        self.assertIn("ReadOnlyListLifetime=TimeSpan.FromMinutes(2)",read("native-launcher/Services/LauncherPlayerReadinessPolicy.cs"))
        self.assertIn("RecordPlayerListVerification(reviewedBinding)",read("native-launcher/MainWindow.xaml.cs"))
        self.assertIn("Use List accounts (read-only) first",read("native-launcher/MainWindow.xaml.cs"))
        self.assertIn("PlayerAccounts.ValidatePlayer(",source)
        self.assertIn("CurrentPlayerFormReview()",source)
        self.assertIn("!string.IsNullOrEmpty(SoapPassword.Password)",source)
        self.assertIn("ListPlayerAccountsButton.IsEnabled=result.CanList;",source)
        self.assertIn("CreatePlayerAccountButton.IsEnabled=result.CanMutate;",source)
        self.assertIn("Interval=TimeSpan.FromSeconds(1)",source)
        self.assertIn("ReadOnlyListExpiryGuidance(",source)
        self.assertIn("Read-only review expires in ",read("native-launcher/Services/LauncherPlayerReadinessPolicy.cs"))

    def test_all_async_soap_actions_are_single_flight_and_approval_preserved(self):
        src=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn("private bool BeginPlayerAction(bool requiresPlayer)",src)
        self.assertIn("if(_playerActionBusy)return false;",src)
        self.assertIn("private void FinishPlayerAction()",src)
        self.assertIn("if(!BeginPlayerAction(requiresPlayer:true))return;",src)
        self.assertIn("if(!BeginPlayerAction(requiresPlayer:false))return;",src)
        self.assertEqual(src.count("finally { FinishPlayerAction(); }"),3)
        self.assertIn('"Create player account",MessageBoxButton.YesNo',src)
        self.assertIn('"Confirm player password reset",MessageBoxButton.YesNo',src)
        self.assertIn("AccountConnection()",src)
        self.assertIn("PlayerPassword.Clear();",src)
        self.assertNotIn("SoapPassword.Clear()",src)

    def test_mutations_require_fresh_readonly_account_list(self):
        policy=read("native-launcher/Services/LauncherPlayerReadinessPolicy.cs")
        self.assertIn("readOnlyListCurrent && !busy",policy)
        self.assertIn("ReadOnlyListLifetime=TimeSpan.FromMinutes(2)",policy)
        self.assertIn("No connection has been made.",policy)
        self.assertIn("IsReadOnlyListFresh",policy)
        xaml=read("native-launcher/MainWindow.xaml")
        self.assertLess(xaml.index('Name="ListPlayerAccountsButton"'),
                        xaml.index('Name="CreatePlayerAccountButton"'))
        self.assertLess(xaml.index('Name="ListPlayerAccountsButton"'),
                        xaml.index('Name="ResetPlayerPasswordButton"'))
        main=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn("CurrentPlayerListBinding()",main)
        self.assertIn("Use List accounts (read-only) first",main)
        self.assertIn("credentialRevision!=_playerCredentialRevision",main)
        source=read("native-launcher/MainWindow.PlayerUsability.cs")
        self.assertIn("HostKeyFingerprint",source)
        self.assertIn("AdminUsernameChanged",source)
        self.assertIn("AdminPasswordChanged",source)

    def test_player_account_failures_use_fixed_nonsecret_guidance(self):
        main=read("native-launcher/MainWindow.xaml.cs")
        for marker in ('FailPlayerAccount("Player account creation",ex)',
                       'FailPlayerAccount("Player password reset",ex)',
                       'FailPlayerAccount("Read-only account listing",ex)'):
            self.assertIn(marker,main)
        source=read("native-launcher/MainWindow.PlayerUsability.cs")
        self.assertIn("PlayerAccountFailureSummary.Describe(error)",source)
        self.assertIn("AccountsLog.Text=message;",source)
        self.assertNotIn('Fail("Account',main)
        failure=read("native-launcher/Services/PlayerAccountFailureSummary.cs")
        self.assertNotIn("error.Message",failure)
        self.assertNotIn("error.ToString()",failure)
        self.assertNotIn("StackTrace",failure)
        self.assertIn("Sensitive technical details were withheld",failure)
        self.assertIn("SetPlayerAccountFailureForQa",source)
        self.assertLess(failure.index("is TimeoutException"),
                        failure.index("is OperationCanceledException"))
        self.assertIn("ACCOUNT_REQUEST_TIMEOUT",failure)
        self.assertIn("StatusCode==HttpStatusCode.TooManyRequests",failure)
        self.assertLess(failure.index("StatusCode==HttpStatusCode.TooManyRequests"),
                        failure.index("StatusCode is not null"))
        self.assertIn("ACCOUNT_RATE_LIMITED",failure)
        self.assertIn("StatusCode==HttpStatusCode.ServiceUnavailable",failure)
        self.assertLess(failure.index("StatusCode==HttpStatusCode.ServiceUnavailable"),
                        failure.index("StatusCode is not null"))
        self.assertIn("ACCOUNT_SERVICE_UNAVAILABLE",failure)
        self.assertIn("HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout",failure)
        self.assertIn("ACCOUNT_GATEWAY_TEMPORARY_FAILURE",failure)
        self.assertLess(failure.index("HttpStatusCode.GatewayTimeout"),
                        failure.index("StatusCode is not null"))
        probe=read("native-launcher/Services/LauncherR194PlayerUxProbe.cs")
        self.assertIn("AccountGatewayErrorsStayNonsecret",probe)
        self.assertIn("AccountErrorsStayNonsecret",probe)
        self.assertIn("synthetic-admin-password-and-key-path-7841",probe)

    def test_synthetic_screenshot_gate_never_reads_owner_device(self):
        src=read("native-launcher/Services/LauncherR194SyntheticScreenshotProbe.cs")
        self.assertIn('Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"',src)
        self.assertIn('Environment.GetEnvironmentVariable("RUNNER_TEMP")',src)
        self.assertIn("Width=1200,Height=720",src)
        self.assertIn("captureWindowWidthDip=owner.ActualWidth;",src)
        self.assertIn("captureWindowHeightDip=owner.ActualHeight;",src)
        self.assertIn("captureWindowWidthDip<984 || captureWindowHeightDip<564",src)
        self.assertIn("HostedWindowWidthDip",src)
        self.assertIn("HostedWindowHeightDip",src)
        self.assertIn("new MainWindow(skipStartup:true)",src)
        self.assertIn("RenderTargetBitmap",src)
        self.assertNotIn("owner.Content=null;",src)
        self.assertIn("Keep the original root attached",src)
        self.assertIn("root.Background??owner.Background??Brushes.Transparent",src)
        self.assertIn("bitmap.Render(drawing);",src)
        self.assertIn("root.LayoutTransform=Transform.Identity;",src)
        self.assertIn("Viewbox=new Rect(0,0,logicalWidth,logicalHeight)",src)
        self.assertIn("if(alpha<200)",src)
        self.assertIn("Synthetic WPF alpha coverage refused:",src)
        self.assertNotIn("VisualBrush(owner.WorkbenchRoot)",src)
        self.assertIn("new PngBitmapEncoder()",src)
        self.assertIn("WidthPixels=1920",src)
        self.assertIn("HeightPixels=1080",src)
        self.assertIn("results.Count==9",src)
        self.assertIn("PhysicalRp6Accepted",src)
        self.assertIn("owner.ServerKeyPath.Text=\"\";",src)
        self.assertIn("owner.SoapPassword.Clear();",src)
        self.assertIn("owner.PlayerPassword.Clear();",src)
        self.assertNotIn("Download",src)

    def test_rp6_header_actions_wrap_and_desktop_layout_restores(self):
        tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        for name in ("HeaderLayoutGrid","HeaderActionsPanel","HeaderRow"):
            self.assertEqual(len([x for x in tree.iter()
                                  if x.attrib.get("Name")==name]),1)
        code=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn("AdjustRp6Header();",code)
        self.assertIn("Grid.SetRow(HeaderActionsPanel,_rp6ReadableMode?1:0)",code)
        self.assertIn("HeaderRow.Height=new GridLength(_rp6ReadableMode?122:68",code)
        self.assertIn("Grid.SetColumnSpan(HeaderActionsPanel,_rp6ReadableMode?2:1)",code)
        desktop=read("native-launcher/Services/LauncherR192Rp6ReadabilityProbe.cs")
        self.assertIn("Grid.GetRow(owner.HeaderActionsPanel)==0",desktop)
        self.assertIn("owner.HeaderRow.Height.Value-68",desktop)
    def test_native_test_entrypoints_real_wpf_and_controller(self):
        src=read("native-launcher/Services/LauncherR194PlayerUxProbe.cs")
        app=read("native-launcher/App.xaml.cs")
        self.assertIn("new MainWindow(skipStartup:true)",src)
        self.assertIn("SetControllerFocusForQa(owner.OverviewServerShortcut)",src)
        self.assertIn("SetControllerFocusForQa(owner.OverviewPlayersShortcut)",src)
        self.assertIn("ControllerActionForQa(LauncherPadAction.Activate)",src)
        self.assertIn("ControllerActionForQa(LauncherPadAction.Back)",src)
        self.assertIn("SetPlayerBusyForQa(true)",src)
        self.assertIn("HandheldHeaderActionsOnSeparateRow",src)
        self.assertIn("PlayerListEnabledForQa",src)
        self.assertIn("PlayerMutationsEnabledForQa",src)
        self.assertIn("--r194-player-ux-report",app)
        self.assertIn("--r194-synthetic-screenshots",app)

if __name__=="__main__":
    unittest.main()
