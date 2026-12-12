"""Original native WPF R181 approval / controller / provider source contracts."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
MAIN=read("native-launcher/MainWindow.xaml.cs")
CONTROLLER=read("native-launcher/MainWindow.Controller.cs")
TOUCH=read("native-launcher/MainWindow.Touch.cs")
DIALOG=read("native-launcher/LauncherApprovalDialog.xaml.cs")
DIALOG_UI=ET.fromstring(read("native-launcher/LauncherApprovalDialog.xaml"))
MAIN_UI=ET.fromstring(read("native-launcher/MainWindow.xaml"))
STYLES=ET.fromstring(read("native-launcher/App.xaml"))
APP=read("native-launcher/App.xaml.cs")
READER=read("native-launcher/Services/StreamingHostDiscovery.cs")
PROBE=read("native-launcher/Services/LauncherR181LayoutProbe.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

def button(name):
    return next(x for x in DIALOG_UI.iter(NS+"Button") if x.get("Name")==name)

class R181(unittest.TestCase):
    def test_all_13_yes_no_approvals_use_first_party_modal_and_keep_policy(self):
        # R236 adds one explicit opt-in before opening the official source.
        self.assertEqual(MAIN.count("MessageBoxButton.YesNo"),17)
        self.assertEqual(MAIN.count("ConfirmApproval(")-1,16)
        self.assertEqual(MAIN.count("ConfirmApproval("),17)
        acquisition=MAIN.split("private void OpenOfficialClientSource(",1)[1].split("private void RetrySavedCopy(",1)[0]
        self.assertIn("ConfirmApproval(",acquisition)
        self.assertIn("!=MessageBoxResult.Yes) return;",acquisition)
        self.assertLess(acquisition.index("ConfirmApproval("),acquisition.index("Process.Start("))
        self.assertIn("https://download.battle.net/en-us/desktop",acquisition)
        self.assertIn("return LauncherApprovalDialog.Ask(this,question,heading);",MAIN)
        self.assertIn("MessageBoxButton.YesNo",MAIN)
        self.assertIn("if(buttons!=MessageBoxButton.YesNo)",MAIN)
        self.assertIn("Confirm private server service operation",MAIN)
        self.assertIn("Confirm isolated server restore",MAIN)
        self.assertIn("Confirm player password reset",MAIN)
        self.assertIn("CurrentServiceActionReadiness();",MAIN)
        self.assertIn("CurrentStageDecision();",MAIN)
        self.assertIn("ServerBackupPreflight.Backup(",MAIN)

    def test_modal_defaults_no_and_xbox_b_never_confirms(self):
        cancel=button("RejectApprovalButton")
        approve=button("AcceptApprovalButton")
        self.assertEqual(cancel.get("IsDefault"),"True")
        self.assertEqual(cancel.get("IsCancel"),"True")
        self.assertEqual(cancel.get("Click"),"RejectClick")
        self.assertEqual(approve.get("Click"),"AcceptClick")
        self.assertGreaterEqual(int(cancel.get("MinHeight")),44)
        self.assertGreaterEqual(int(approve.get("MinHeight")),44)
        self.assertIn("LauncherApprovalPolicy.Apply(_yesSelected,action)",DIALOG)
        self.assertIn("Approved=approve",DIALOG)
        self.assertIn("DialogResult=approve",DIALOG)
        self.assertIn("if(!IsActive)",DIALOG)
        self.assertIn("LauncherPadPolicy",DIALOG)
        self.assertIn("TryReadDialogPad",DIALOG)
        self.assertIn("if(e.Key==Key.Escape){Complete(false)",DIALOG)
        self.assertIn("ShowDialog()",DIALOG)

    def test_controller_reaches_forms_menus_and_keyboard(self):
        for item in ("TextBox","PasswordBox","ComboBox","CheckBox","ListBox","ListView"):
            self.assertIn(item,CONTROLLER)
        self.assertIn("ApplyControllerMenu",CONTROLLER)
        self.assertIn("IsUsableControllerControl",CONTROLLER)
        self.assertIn("OpenNativeEntry(selected)",CONTROLLER)
        self.assertIn("ApplyNativeEntryAction(action)",CONTROLLER)
        self.assertIn("Keyboard.GotKeyboardFocusEvent",TOUCH)
        self.assertIn("Environment.SpecialFolder.Windows",TOUCH)
        self.assertIn('"osk.exe"',TOUCH)
        self.assertIn("UseShellExecute=false",TOUCH)
        self.assertIn("_lastEditableField.Focus()",TOUCH)
        self.assertNotIn(".Password",TOUCH)
        self.assertIn("TouchKeyboardButton",read("native-launcher/MainWindow.xaml"))
        self.assertIn("Click=\"OpenTouchKeyboard\"",read("native-launcher/MainWindow.xaml"))

    def test_readonly_provider_scans_are_explicit_and_bounded(self):
        self.assertIn('CheckStreamingEntries',MAIN)
        self.assertIn('BrowseStreamingAppList',MAIN)
        self.assertIn("StreamingHostDiscovery.ScanSelected(",MAIN)
        self.assertIn("Filter=\"Streaming app list (apps.json)|apps.json\"",MAIN)
        self.assertIn("new FileStream(",READER)
        self.assertIn("MaxJsonBytes+1",READER)
        self.assertIn('"detached"',READER)
        self.assertIn('"cmd"',READER)
        self.assertIn('OwnedAppName',READER)
        for forbidden in ("File.WriteAll", "File.Move(", "File.Delete(", "Directory.CreateDirectory(",
                          "HttpClient(", "Registry.", "Process.Start(", "ShellExecute(", "SftpClient("):
            self.assertNotIn(forbidden,READER)

    def test_real_native_wpf_three_density_acceptance_and_no_hardware(self):
        self.assertIn("new[] {100,125,150}",PROBE)
        self.assertIn("new MainWindow(skipStartup:true)",PROBE)
        self.assertIn("syntheticOnly:true",PROBE)
        self.assertIn("LauncherPadAction.Back",PROBE)
        self.assertIn("LauncherPadAction.Activate",PROBE)
        self.assertIn("SoapPassword",PROBE)
        self.assertIn("TouchKeyboardButton",PROBE)
        self.assertIn("--r181-approval-touch-layout-report",APP)
        for control in ("TextBox","PasswordBox","CheckBox"):
            style=next(x for x in STYLES.iter(NS+"Style") if x.get("TargetType")==control)
            self.assertEqual(next(x.get("Value") for x in style.findall(NS+"Setter")
                if x.get("Property")=="MinHeight"),"44")

if __name__=="__main__":
    unittest.main()
