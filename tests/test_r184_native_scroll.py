"""Original R184 WPF nested focus and no-provider-write regression contracts."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
MAIN=read("native-launcher/MainWindow.xaml.cs")
XAML=read("native-launcher/MainWindow.xaml")
CONTROLLER=read("native-launcher/MainWindow.Controller.cs")
NAV=read("native-launcher/MainWindow.Navigation.cs")
SCROLL=read("native-launcher/Services/LauncherScrollPolicy.cs")
PROBE=read("native-launcher/Services/LauncherR184LayoutProbe.cs")
APP=read("native-launcher/App.xaml.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R184(unittest.TestCase):
    def test_controller_reveals_nested_original_wpf_controls(self):
        self.assertIn("control.BringIntoView()",CONTROLLER)
        self.assertIn("RevealInCompactWorkspace(control)",CONTROLLER)
        self.assertIn("target.TranslatePoint(new Point(0,0),viewport)",NAV)
        self.assertIn("LauncherScrollPolicy.RevealOffset(",NAV)
        self.assertIn("viewport.ScrollToVerticalOffset(next)",NAV)
        self.assertIn("ScrollViewer? CompactViewerForQa",NAV)
        self.assertIn("FocusMarginDip=12",SCROLL)
        self.assertIn("Math.Clamp",SCROLL)

    def test_native_assets_scroll_visible_and_disabled_options_skipped(self):
        root=ET.fromstring(XAML)
        assets=next(x for x in root.iter(NS+"ListView") if x.get("Name")=="AssetsList")
        self.assertEqual(assets.get("ScrollViewer.VerticalScrollBarVisibility"),"Hidden")
        self.assertEqual(assets.get("ScrollViewer.PanningMode"),"VerticalOnly")
        self.assertIn("list.ScrollIntoView(list.Items[index])",CONTROLLER)
        self.assertIn("LauncherSelectionPolicy.Move(list.SelectedIndex,enabled",CONTROLLER)
        self.assertIn("ItemContainerGenerator.ContainerFromIndex",CONTROLLER)

    def test_wizard_focus_recovery_never_invokes_privileged_operations(self):
        self.assertIn("ScheduleWizardFocusRecovery();",MAIN)
        self.assertIn("RestoreWizardFocusAfterLayout()",NAV)
        self.assertIn("if(IsUsableControllerControl(_controllerFocusedControl))return;",NAV)
        self.assertIn("WalkInteractiveControls(panel).FirstOrDefault(IsUsableControllerControl)",NAV)
        for forbidden in ("ConnectToAsync(", "Upload", "SaveSettings(", "File.WriteAll", "HttpClient("):
            self.assertNotIn(forbidden,NAV)

    def test_overlay_b_history_not_modified(self):
        self.assertIn("CloseTaskHubCore(deferWorkspaceFocus:false)",MAIN)
        self.assertIn("RestoreWorkspaceFocus(MainTabs.SelectedIndex)",MAIN)
        self.assertIn("ControllerBackHistoryDepthForQa",CONTROLLER)
        self.assertIn("CloseTaskHub(this,new RoutedEventArgs());",CONTROLLER)
        self.assertIn("OverlayBackRestoresFocus",PROBE)
        self.assertIn("OverlayKeepsHistory",PROBE)
        self.assertIn("RootBackSafe",PROBE)

    def test_real_native_four_viewport_offset_assertions(self):
        for needle in ('(1920,1080)','(1536,864)','(1280,720)','(910,512)',
                       "PlayerOffset","WizardOffset","AssetPageOffset",
                       "AssetItemsOffset","DpadScrollsAssetRows",
                       "WizardStepFocusRecovered","DisabledAssetSkipped",
                       "owner.ControllerActionForQa(LauncherPadAction.Down)",
                       "new MainWindow(skipStartup:true)"):
            self.assertIn(needle,PROBE)
        self.assertIn("--r184-nested-scroll-layout-report",APP)

if __name__=="__main__":unittest.main()
