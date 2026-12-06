"""Original R183 WPF compact workspaces and provider metadata security regression."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
MAIN=read("native-launcher/MainWindow.xaml.cs")
XAML=read("native-launcher/MainWindow.xaml")
COMPACT=read("native-launcher/MainWindow.Compact.cs")
CONTROLLER=read("native-launcher/MainWindow.Controller.cs")
POLICY=read("native-launcher/Services/LauncherWorkspaceLayoutPolicy.cs")
IDENTITY=read("native-launcher/Services/StreamingProviderIdentity.cs")
READER=read("native-launcher/Services/StreamingHostDiscovery.cs")
READY=read("native-launcher/Services/StreamingEntryReadiness.cs")
APP=read("native-launcher/App.xaml.cs")
PROBE=read("native-launcher/Services/LauncherR183LayoutProbe.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R183(unittest.TestCase):
    def test_original_all_eight_workspaces_can_be_reached_in_compact_mode(self):
        tree=ET.fromstring(XAML)
        self.assertEqual(len(list(tree.iter(NS+"TabItem"))),8)
        self.assertIn("InitializeCompactWorkspaces();",MAIN)
        for name in ("ClientWorkspace","ReleasesWorkspace","BackupsWorkspace",
                     "PlayersWorkspace","SettingsWorkspace","OverviewWorkspace"):
            self.assertIn(name,COMPACT)
        self.assertIn("StackThresholdDip=1200",POLICY)
        self.assertIn("MinimumWidthDip=910",POLICY)
        self.assertIn("MinimumHeightDip=512",POLICY)
        self.assertIn("VerticalScrollBarVisibility=ScrollBarVisibility.Hidden",COMPACT)
        self.assertIn("HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled",COMPACT)
        self.assertIn("PanningMode=PanningMode.VerticalOnly",COMPACT)
        self.assertIn("tab.Content=viewer",COMPACT)
        self.assertIn("viewer.Content=null",COMPACT)
        self.assertIn("AreSplitPanelsOriginalForQa",COMPACT)

    def test_gamepad_focus_reveal_and_per_workspace_restoration_no_password_logging(self):
        self.assertIn("WeakReference<Control>",CONTROLLER)
        self.assertIn("RememberFocus(control)",CONTROLLER)
        self.assertIn("RestoreWorkspaceFocus(current)",CONTROLLER)
        self.assertIn("control.BringIntoView()",CONTROLLER)
        self.assertIn("FocusAndReveal(controls[next]);",CONTROLLER)
        self.assertIn("AllTasksOverlay.Visibility==Visibility.Visible",CONTROLLER)
        self.assertNotIn(".Password",CONTROLLER)
        self.assertNotIn("File.WriteAll",CONTROLLER)
        self.assertIn("HasSavedWorkspaceFocusForQa",CONTROLLER)

    def test_native_four_viewport_real_wpf_probe_is_independent_and_reversible(self):
        for needle in ('(1920,1080)','(1536,864)','(1280,720)','(910,512)',
                       'new MainWindow(skipStartup:true)','EightWorkspacesWrapped',
                       'SixPanelsStacked','ClientFocusRestored','ServerFocusRestored',
                       'WideSourceRestored','CompactRoundTrip','EachWorkspaceRealized'):
            self.assertIn(needle,PROBE)
        self.assertIn("--r183-workspace-layout-report",APP)
        self.assertIn("SetViewportWidthForQa(1400)",PROBE)
        self.assertIn("SetViewportWidthForQa(910)",PROBE)

    def test_provider_uuid_is_classified_never_asserted_as_ownership(self):
        self.assertIn("ProviderUuidPresentUnverified",IDENTITY)
        self.assertIn("CanInferOwnedRegistration",IDENTITY)
        self.assertIn("=>false;",IDENTITY)
        self.assertIn('TryGetProperty("uuid"',READER)
        self.assertIn("StreamingProviderIdentity.Classify",READER)
        self.assertIn("string IdentityStatus",READER)
        self.assertIn("NOT proof",READY)
        for content in (IDENTITY,READER,READY):
            for banned in ("File.WriteAll","File.Move(","File.Delete(",
                           "Directory.CreateDirectory(", "Process.Start(",
                           "HttpClient(", "Registry.", "SftpClient("):
                self.assertNotIn(banned,content)
        self.assertIn("ConfirmApproval(",MAIN)

if __name__=="__main__":unittest.main()
