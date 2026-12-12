"""R182 original WPF controller notices, combo safety and provider-no-write gates."""
import re
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
MAIN=read("native-launcher/MainWindow.xaml.cs")
WPF=read("native-launcher/MainWindow.xaml")
NOTICE=read("native-launcher/LauncherNoticeDialog.xaml.cs")
NOTICE_XML=ET.fromstring(read("native-launcher/LauncherNoticeDialog.xaml"))
APPROVAL_XML=ET.fromstring(read("native-launcher/LauncherApprovalDialog.xaml"))
CONTROLLER=read("native-launcher/MainWindow.Controller.cs")
COMPACT=read("native-launcher/MainWindow.Compact.cs")
SELECTION=read("native-launcher/Services/LauncherSelectionPolicy.cs")
PLAN=read("native-launcher/Services/StreamingEntryReadiness.cs")
DISCOVERY=read("native-launcher/Services/StreamingHostDiscovery.cs")
PROBE=read("native-launcher/Services/LauncherR182LayoutProbe.cs")
APP=read("native-launcher/App.xaml.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R182(unittest.TestCase):
    def test_real_five_information_dialogs_now_first_party(self):
        self.assertNotIn("MessageBox.Show(this,",MAIN)
        # R214 adds exactly one read-only pending-recovery warning before
        # any GitHub download, helper launch or native process shutdown.
        # R236 adds one informational notice when the exact historical build is absent.
        # R242 adds a cache-selection rejection notice, still using the first-party dialog.
        self.assertEqual(MAIN.count("ShowLauncherNotice("),12)
        self.assertIn('"Cache storage unchanged",MessageBoxButton.OK',MAIN)
        self.assertIn('"Required client not found",MessageBoxButton.OK',MAIN)
        self.assertIn("Review native launcher recovery first",MAIN)
        self.assertIn("if(!starting.CanBegin)",MAIN)
        self.assertIn("if(!LauncherRuntimeChannel.AllowInPlaceUpdate)",MAIN)
        self.assertIn("RP6 portable QA: updates disabled",MAIN)
        self.assertIn("LauncherNoticeDialog.Show(this,message,heading)",MAIN)
        self.assertIn("if(buttons!=MessageBoxButton.OK)",MAIN)
        self.assertEqual(MAIN.count("ConfirmApproval(")-1,16)
        self.assertIn("LauncherApprovalDialog.Ask(this,question,heading)",MAIN)
    def test_modal_notice_controller_back_and_no_controller_hotplug_test(self):
        self.assertIn("LauncherPadAction.Back or LauncherPadAction.Activate",NOTICE)
        self.assertIn("TryReadDialogPad",NOTICE)
        self.assertIn("if(!IsActive)",NOTICE)
        self.assertIn("_pad.Reset()",NOTICE)
        self.assertIn("ShowDialog()",NOTICE)
        self.assertIn("syntheticOnly=false",NOTICE)
        close=next(x for x in NOTICE_XML.iter(NS+"Button")
                if x.get("Name")=="NoticeDismissButton")
        self.assertEqual(close.get("IsCancel"),"True")
        self.assertEqual(close.get("IsDefault"),"True")
        self.assertGreaterEqual(int(close.get("MinHeight")),44)
        self.assertLessEqual(int(NOTICE_XML.get("MaxHeight")),512)
        self.assertLessEqual(int(APPROVAL_XML.get("MaxHeight")),512)
    def test_controller_selection_skips_disabled_and_is_independent_of_wpf_popup(self):
        self.assertIn("LauncherSelectionPolicy.Move(",CONTROLLER)
        self.assertIn("ReferenceEquals(_controllerOpenedCombo,combo)",CONTROLLER)
        self.assertIn("item.IsEnabled",CONTROLLER)
        self.assertIn("if(_controllerOpenedCombo is { } dropdown)",CONTROLLER)
        self.assertIn("direction is not (-1 or 1)",SELECTION)
        self.assertNotIn("Process.Start(",SELECTION)
    def test_compact_streamed_viewport_and_tap_targets(self):
        self.assertIn('MinWidth="910"',WPF)
        self.assertIn('MinHeight="512"',WPF)
        self.assertIn('SizeChanged="WorkbenchSizeChanged"',WPF)
        self.assertIn("LauncherWorkspaceLayoutPolicy.ForWidth",COMPACT)
        policy=read("native-launcher/Services/LauncherWorkspaceLayoutPolicy.cs")
        self.assertIn("availableWidth<NarrowSidebarThresholdDip?162:190",policy)
        self.assertIn("NarrowSidebarThresholdDip=1050",policy)
        self.assertIn("StackThresholdDip=1200",policy)
        for marker in ('(1920,1080)','(1536,864)','(1280,720)','(910,512)',
                       'new MainWindow(skipStartup:true)','NoticeFits',
                       'ApprovalFits','ComboSkipsDisabled','TouchTargets'):
            self.assertIn(marker,PROBE)
        self.assertIn("--r182-notice-combo-layout-report",APP)
    def test_registration_plan_is_read_only_and_never_approved_implicitly(self):
        # R215 renders the original policy through one pure per-provider
        # presenter rather than allowing Apollo advice in Sunshine's view.
        self.assertIn("StreamingProviderPresentation.Describe(",MAIN)
        presentation=read("native-launcher/Services/StreamingProviderPresentation.cs")
        self.assertIn("StreamingEntryReadiness.Review(state).NextStep",presentation)
        self.assertIn("StreamingHostStatusText.Describe(state)",presentation)
        self.assertIn('state.Provider.Equals(provider,',presentation)
        for f in (PLAN,DISCOVERY):
            for bad in ("File.WriteAll", "File.Move(", "File.Delete(",
                        "Directory.CreateDirectory(", "HttpClient(", "Registry.",
                        "Process.Start(", "SftpClient("):
                self.assertNotIn(bad,f)
        self.assertIn("false,true",PLAN)
        self.assertIn("CanWriteProviderConfiguration",PLAN)
        self.assertIn("CandidateMatch",PLAN)
        self.assertIn("Ambiguous",PLAN)

if __name__=="__main__":unittest.main()
