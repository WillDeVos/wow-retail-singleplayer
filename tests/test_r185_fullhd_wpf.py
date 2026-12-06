"""R185 original WPF RP6 full-HD vs lower-res recording acceptance."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
XAML=read("native-launcher/MainWindow.xaml")
STREAM=read("native-launcher/MainWindow.Stream.cs")
CONTROLLER=read("native-launcher/MainWindow.Controller.cs")
POLICY=read("native-launcher/Services/LauncherStreamDisplayProfile.cs")
PROBE=read("native-launcher/Services/LauncherR185DisplayProbe.cs")
APP=read("native-launcher/App.xaml.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R185(unittest.TestCase):
    def test_rp6_native_1920_target_separate_from_recording(self):
        for phrase in ("Rp6OutputWidthPixels=1920","Rp6OutputHeightPixels=1080",
                       "CaptureStressWidthDip=910","CaptureStressHeightDip=512"):
            self.assertIn(phrase,POLICY)
        self.assertIn("windowsScalePercent is not (100 or 125 or 150)",POLICY)
        self.assertIn("44.0*windowsScalePercent/100.0",POLICY)
        self.assertIn("1920x1080",PROBE)
        self.assertIn("Secondary compact stress only",PROBE)

    def test_original_real_wpf_surface_measured_at_exact_logical_width(self):
        self.assertIn("WorkbenchRoot.Measure(new Size(widthDip,heightDip))",STREAM)
        self.assertIn("WorkbenchRoot.Arrange(new Rect(0,0,widthDip,heightDip))",STREAM)
        self.assertIn("WorkbenchRoot.UpdateLayout()",STREAM)
        for marker in ('Scale:100,Width:1920d,Height:1080d',
                       'Scale:125,Width:1536d,Height:864d',
                       'Scale:150,Width:1280d,Height:720d',
                       'Scale:0,Width:910d,Height:512d',
                       'Math.Abs(measuredRoot.ActualWidth-request.Width)<=1',
                       'ActualRootWidth','HostWindowWidth'):
            self.assertIn(marker,PROBE)
        self.assertIn('--r185-fullhd-display-layout-report',APP)

    def test_touch_focus_retained_for_gamepad_and_no_password_logging(self):
        self.assertIn("Keyboard.GotKeyboardFocusEvent",CONTROLLER)
        self.assertIn("TrackWorkspaceControlFocus(control)",CONTROLLER)
        self.assertIn("RememberFocus(control)",CONTROLLER)
        self.assertIn("RevealInCompactWorkspace(control)",CONTROLLER)
        self.assertIn("TrackWorkspaceFocusForQa(owner.PlayerPassword)",PROBE)
        for bad in (".Password","File.WriteAll","Process.Start("):
            self.assertNotIn(bad,CONTROLLER)

    def test_long_wizard_and_account_readability_wrapping(self):
        root=ET.fromstring(XAML)
        names={c.get('Name'):c for c in root.iter() if c.get('Name')}
        for name in ("ServerWizardTitle","WizardStepDescription","AccountsLog"):
            self.assertEqual(names[name].get("TextWrapping"),"Wrap")
        self.assertEqual(names["WizardStepDescription"].get("MaxWidth"),"440")
        self.assertIn("OriginalWizardReadability",PROBE)
        self.assertIn("WizardFocusRecovered",PROBE)
        self.assertIn("PlayerTouchFocusRetained",PROBE)
        self.assertIn("AssetDpadScrolled",PROBE)
        self.assertIn("OverlayBackPreserved",PROBE)

if __name__=="__main__":unittest.main()
