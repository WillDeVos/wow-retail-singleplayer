"""R227 original WPF streaming navigation, not a provider mutation."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R227StreamingSetupNavigation(unittest.TestCase):
    def test_existing_overview_menu_and_keyboard_route(self):
        tree=ET.fromstring(src("native-launcher/MainWindow.xaml"))
        button=next(e for e in tree.iter() if e.get("Name")=="OverviewStreamingShortcut")
        self.assertEqual(button.get("Click"),"OpenQuickStreaming")
        self.assertGreaterEqual(int(button.get("MinHeight")),44)
        self.assertTrue(any(e.get("Header")=="Apollo / Sunshine setup" and e.get("Click")=="OpenQuickStreaming" for e in tree.iter()))
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("Key.D3 or Key.NumPad3",m)
        nav=m.split("private void OpenQuickStreaming(",1)[1].split("private Control StreamingSetupFocusTarget(",1)[0]
        self.assertIn("MainTabs.SelectedItem=SettingsTab;",nav)
        self.assertIn("FocusAndReveal(target)",nav)
        for forbidden in ("StartElevated(", "RegisterStreamingEntry(", "RestartStreamingHost(", "CheckStreamingEntries(", "BrowseStreamingAppList(", "ReadRemoteProfile("):
            self.assertNotIn(forbidden,nav)
    def test_missing_host_not_registration_ready(self):
        ready=src("native-launcher/Services/StreamingEntryReadiness.cs")
        self.assertIn('"NotFound" =>',ready)
        self.assertIn('"NeedsAppListDiscovery"',ready)
        self.assertIn("Host installation is not confirmed",ready)
        not_found=ready.split('"NotFound" =>',1)[1].split('"PathConflict" =>',1)[0]
        self.assertIn("false,true",not_found)
        m=src("native-launcher/MainWindow.xaml.cs")
        focus=m.split("private Control StreamingSetupFocusTarget()",1)[1].split("private void RefreshOverviewStreamingShortcut()",1)[0]
        self.assertIn('state.State=="Missing"&&RegisterStreamingButton.IsEnabled',focus)
        self.assertIn('state.State=="NotFound"||state.State=="Unavailable"',focus)
        self.assertIn("return BrowseStreamingAppListButton;",focus)
        self.assertIn("_streamingCustomReviewOnly.Contains(provider)",focus)
        self.assertIn("ManagementActionBusy",focus)
    def test_alt_left_back_does_not_interrupt_editors(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        back=m.split("// Never navigate behind an open task hub.",1)[1].split("if(!editingText && modifiers==ModifierKeys.Control",1)[0]
        self.assertIn("&& !editingText",back)
        probe=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        self.assertIn("altLeftPreservesEditor",probe)
        self.assertIn("ModifierKeys.Alt,editingText:true",probe)
    def test_workspace_shortcuts_yield_to_editable_fields(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        for key in ("D1 or Key.NumPad1","D2 or Key.NumPad2","D3 or Key.NumPad3"):
            self.assertIn(f"if(!editingText && modifiers==ModifierKeys.Control && key is Key.{key})",m)
        probe=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        self.assertIn("var editShortcutsPreserveOverview=true",probe)
        self.assertIn("ModifierKeys.Control,editingText:true",probe)
        self.assertIn("guided &= editShortcutsPreserveOverview",probe)
    def test_navigation_dispatcher_priority_is_fully_qualified(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        nav=m.split("private void OpenQuickStreaming(",1)[1].split("private Control StreamingSetupFocusTarget(",1)[0]
        self.assertIn("System.Windows.Threading.DispatcherPriority.Loaded",nav)
        self.assertNotIn("}),DispatcherPriority.Loaded);",nav)
    def test_original_controller_acceptance_and_ten_screenshot_gates(self):
        p=src("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("StreamingShortcutFocusesSafeNextStepAndReturns",p)
        self.assertIn("StreamingShortcutFocusesSafeNextStepAndReturns",w)
        self.assertIn("win.ControllerActionForQa(LauncherPadAction.Activate)",p)
        self.assertIn("win.ControllerActionForQa(LauncherPadAction.Back)",p)
        self.assertIn("tests.test_r227_streaming_setup_navigation",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
        self.assertNotIn("gh release create",w)
if __name__=="__main__":unittest.main()
