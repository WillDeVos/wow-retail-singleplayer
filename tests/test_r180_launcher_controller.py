"""Original native launcher R180 input, touch and provider read-only wiring guards."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8")
XAML=read("native-launcher/MainWindow.xaml")
APP=read("native-launcher/App.xaml")
APP_CS=read("native-launcher/App.xaml.cs")
MAIN=read("native-launcher/MainWindow.xaml.cs")
CONTROLLER=read("native-launcher/MainWindow.Controller.cs")
POLICY=read("native-launcher/Services/LauncherPadPolicy.cs")
DISCOVERY=read("native-launcher/Services/StreamingHostDiscovery.cs")
UI=ET.fromstring(XAML)
STYLES=ET.fromstring(APP)
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R180NativeController(unittest.TestCase):
    def test_exact_native_shell_wired_to_original_click_handlers(self):
        self.assertIn("InitializeControllerNavigation(skipStartup);",MAIN)
        self.assertIn("XInputGetState",CONTROLLER)
        self.assertIn("ControllerActionForQa",CONTROLLER)
        self.assertIn("button",CONTROLLER.lower())
        self.assertIn("ButtonBase.ClickEvent",CONTROLLER)
        self.assertIn("IsUsableControllerButton(chosen)",CONTROLLER)
        self.assertIn("AllTasksOverlay.Visibility!=Visibility.Visible",CONTROLLER)
        self.assertIn("MainTabs.SelectionChanged+=RememberWorkspaceChange",CONTROLLER)
        self.assertIn("if(skipStartup) return",CONTROLLER)
        for keyword in ["ButtonA","ButtonB","DpadUp","DpadDown","DpadLeft","DpadRight"]:
            self.assertIn(keyword,POLICY)
        self.assertIn("170",POLICY)
        self.assertIn("340",POLICY)

    def test_no_direct_service_or_account_or_client_side_effects(self):
        for text in [POLICY,CONTROLLER,DISCOVERY]:
            for forbidden in ("File.Delete(", "File.WriteAll", "Directory.Delete(",
                "SshClient(", "SftpClient(", "ManageSystemServiceAsync(",
                "WorldSocket", "AuthCheckSeed", "build_auth_key",
                "Process.Start(", "Registry.", "HttpClient(", "File.Move("):
                self.assertNotIn(forbidden,text)
        self.assertIn("if(!IsActive)",CONTROLLER)
        self.assertIn("_padPolicy.Reset()",CONTROLLER)

    def test_wpf_touch_styles_and_focus_triggers(self):
        buttons=next(s for s in STYLES.iter(NS+"Style") if s.get("TargetType")=="Button")
        setters={s.get("Property"):s.get("Value") for s in buttons.findall(NS+"Setter")}
        self.assertEqual(setters["MinHeight"],"44")
        self.assertEqual(setters["MinWidth"],"44")
        self.assertIn("FocusVisualStyle",setters)
        self.assertIn("IsKeyboardFocused",APP)
        for tag in ["TextBox","ComboBox","ComboBoxItem","MenuItem"]:
            style=next(s for s in STYLES.iter(NS+"Style") if s.get("TargetType")==tag)
            self.assertEqual(
                next(s.get("Value") for s in style.findall(NS+"Setter")
                     if s.get("Property")=="MinHeight"),"44",tag)
        self.assertEqual(len(list(UI.iter(NS+"TabItem"))),8)

    def test_readonly_ui_optin_and_path_contract(self):
        button=next(e for e in UI.iter(NS+"Button") if e.get("Click")=="CheckStreamingEntries")
        self.assertIn("read-only",button.get("Content"))
        self.assertIn("Environment.ProcessPath",MAIN)
        self.assertIn("StreamingHostDiscovery.ScanDefaults",MAIN)
        self.assertIn("ProgramFiles",MAIN)
        self.assertIn("apps.json",DISCOVERY)
        self.assertIn('"Apollo"',DISCOVERY)
        self.assertIn('"Sunshine"',DISCOVERY)
        self.assertIn('OwnedAppName',DISCOVERY)
        self.assertIn("1024*1024",DISCOVERY)
        self.assertIn("new FileStream(",DISCOVERY)
        self.assertIn("MaxJsonBytes+1",DISCOVERY)
        self.assertIn("FileMode.Open",DISCOVERY)
        self.assertNotIn("File.WriteAll",DISCOVERY)
        self.assertNotIn("File.Copy(",DISCOVERY)
        self.assertNotIn("File.Replace(",DISCOVERY)
        self.assertIn("--controller-layout-report",APP_CS)
        self.assertIn("LauncherControllerLayoutProbe.Run()",APP_CS)

if __name__=="__main__":
    unittest.main()
