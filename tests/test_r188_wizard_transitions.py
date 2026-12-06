"""R188 source-backed original WPF wizard page and controller safety guards."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
XAML=read("native-launcher/MainWindow.xaml")
SOURCE=read("native-launcher/MainWindow.xaml.cs")
FOCUS=read("native-launcher/MainWindow.Navigation.cs")
POLICY=read("native-launcher/Services/LauncherWizardTransitionPolicy.cs")
APP=read("native-launcher/App.xaml.cs")
PROBE=read("native-launcher/Services/LauncherR188WizardProbe.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R188(unittest.TestCase):
    def test_exact_orig_six_steps_are_source_only(self):
        for phrase in ("previousStep=_wizardStep","wasAdvanced=_advancedServerOpen",
            "wasFingerprint=_fingerprintPanelOpen",
            "LauncherWizardTransitionPolicy.ResetViewport(",
            "WizardPanelViewport.ScrollToVerticalOffset(0)"):
            self.assertIn(phrase,SOURCE)
        for phrase in ("FirstStep=0","LastStep=5","previousStep!=nextStep",
            "wasAdvanced || wasFingerprint"):
            self.assertIn(phrase,POLICY)
        self.assertIn("generation!=_wizardFocusRecoveryGeneration",FOCUS)
        # Never force an unverified Continue in original step 3.
        self.assertIn("WizardReconnectButton",PROBE)
        self.assertIn("WizardNextButton.IsVisible",PROBE)
        self.assertIn("WizardAvailableActionReachable",PROBE)
        self.assertIn('WizardNextButton.Visibility=Visibility.Collapsed',SOURCE)
        self.assertIn("AllTasksOverlay.Visibility==Visibility.Visible",FOCUS)

    def test_original_real_wpf_wizard_and_long_client_status(self):
        root=ET.fromstring(XAML)
        names={c.get("Name"):c for c in root.iter() if c.get("Name")}
        self.assertEqual(len(list(root.iter(NS+"TabItem"))),8)
        for name in ("ClientInspectionLabel","DiskInfo","CopyProgressLabel",
                     "NextStepExplanation","SetupClientStatus","SetupServerStatus",
                     "SetupCompatibilityStatus","BackupLog","AccountsLog",
                     "SettingsVersionLabel"):
            self.assertEqual(names[name].get("TextWrapping"),"Wrap")
        self.assertEqual(names["WizardPanelViewport"].get(
            "PanningMode"),"VerticalOnly")
        for name,cap in (("WorkspaceTitle","45"),("WorkspaceSubtitle","36")):
            self.assertEqual(names[name].get("TextWrapping"),"Wrap")
            self.assertEqual(names[name].get("TextTrimming"),"CharacterEllipsis")
            self.assertEqual(names[name].get("MaxHeight"),cap)
            self.assertEqual(names[name].get("ToolTip"),
                             "{Binding Text, RelativeSource={RelativeSource Self}}")

    def test_original_wpf_live_transition_acceptance(self):
        self.assertIn("--r188-wizard-transition-layout-report",APP)
        for phrase in ("MainWindow(skipStartup:true)",
                       "SetWizardStepForQa(step)","ControllerActionForQa(LauncherPadAction.Back)",
                       "ControllerActionForQa(LauncherPadAction.Activate)",
                       "LauncherR187ResizePolicy.Primary[2]",
                       "SecondaryCompact","wizard.VerticalOffset",
                       "NoPrivilegedActivation","SixWizardStepsVisited"):
            self.assertIn(phrase,PROBE)

    def test_never_invoke_real_ssh_actions_from_test(self):
        for forbidden in ("ConnectToAsync(","CreateAccount(","StartProcess(",
                          "File.WriteAll","HttpClient(","SaveSettings(",
                          "Process.Start(","ReadHostFingerprint("):
            self.assertNotIn(forbidden,PROBE)
if __name__=="__main__":unittest.main()
