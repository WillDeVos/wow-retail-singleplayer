"""Original R186 WPF eight-workspace full-HD and localized wizard regressions."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
XAML=read("native-launcher/MainWindow.xaml")
COMPACT=read("native-launcher/MainWindow.Compact.cs")
STREAM=read("native-launcher/MainWindow.Stream.cs")
POLICY=read("native-launcher/Services/LauncherWizardViewportPolicy.cs")
PROBE=read("native-launcher/Services/LauncherR186AllWorkspaceProbe.cs")
APP=read("native-launcher/App.xaml.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class R186(unittest.TestCase):
    def test_exact_native_eight_original_workspaces_in_four_logical_profiles(self):
        tree=ET.fromstring(XAML)
        self.assertEqual(len(list(tree.iter(NS+"TabItem"))),8)
        for marker in ('(Scale:100,Width:1920d,Height:1080d)',
                       '(Scale:125,Width:1536d,Height:864d)',
                       '(Scale:150,Width:1280d,Height:720d)',
                       '(Scale:0,Width:910d,Height:512d)',
                       'owner.MainTabs.Items.OfType<TabItem>().ToArray()',
                       'owner.MainTabs.SelectedItem=tab',
                       'VisibleOriginalWorkspaceContents==8',
                       'SafeOverlayBackWorkspaces==8',
                       'owner.ControllerActionForQa(LauncherPadAction.Back)'):
            self.assertIn(marker,PROBE)
        self.assertIn("--r186-all-workspaces-layout-report",APP)

    def test_actual_production_localized_wizard_scroll_keeps_actions_in_view(self):
        tree=ET.fromstring(XAML)
        names={c.get("Name"):c for c in tree.iter() if c.get("Name")}
        wizard=names["WizardPanelViewport"]
        self.assertEqual(wizard.tag,NS+"ScrollViewer")
        self.assertEqual(wizard.get("VerticalScrollBarVisibility"),"Hidden")
        self.assertEqual(wizard.get("PanningMode"),"VerticalOnly")
        self.assertEqual(names["WizardStepLabel"].get("TextWrapping"),"Wrap")
        self.assertEqual(names["WizardStepDescription"].get("TextWrapping"),"Wrap")
        self.assertEqual(names["WizardStepLabel"].get("Grid.Column"),"0")
        self.assertEqual(names["WizardStepDescription"].get("Grid.Column"),"1")
        self.assertIn("WizardPanelViewport.MaxHeight=LauncherWizardViewportPolicy.MaximumContentHeightDip",STREAM)
        self.assertIn("LauncherWizardViewportPolicy.MaximumContentHeightDip(",COMPACT)
        self.assertIn("WideContentHeightFraction=0.8",POLICY)
        self.assertIn("ReservedHeaderAndActionSpaceDip=346",POLICY)
        self.assertIn("WizardInnerScrollOffset>0",PROBE)
        self.assertIn("WizardActionStillReachable",PROBE)

    def test_long_workspace_texts_and_accessible_asset_names(self):
        tree=ET.fromstring(XAML)
        names={c.get("Name"):c for c in tree.iter() if c.get("Name")}
        for name in ("OverviewClient","OverviewServer","OverviewRelease",
                     "BackupLog","AccountsLog","SettingsVersionLabel"):
            self.assertEqual(names[name].get("TextWrapping"),"Wrap")
        column=next(c for c in tree.iter(NS+"GridViewColumn")
                    if c.get("Header")=="Asset")
        self.assertIsNone(column.get("DisplayMemberBinding"))
        template=next(column.iter(NS+"DataTemplate"))
        text=next(template.iter(NS+"TextBlock"))
        self.assertEqual(text.get("ToolTip"),"{Binding Name}")
        self.assertEqual(text.get("AutomationProperties.Name"),"{Binding Name}")
        self.assertEqual(text.get("TextTrimming"),"CharacterEllipsis")
        for marker in ("ReleaseListDpadScroll","ReleaseListDisabledSkipped",
                       "PlayerFocusRestored","LongSettingsWrapped"):
            self.assertIn(marker,PROBE)

    def test_no_privileged_shortcuts_or_provider_writes_in_r186_probe(self):
        for forbidden in ("ConnectToAsync(","CreateAccount(","StartProcess(",
                          "File.WriteAll","HttpClient(","SaveSettings(",
                          "Process.Start(","OpenSshConsole("):
            self.assertNotIn(forbidden,PROBE)
        self.assertIn("PrivilegedButtonsRemainDisabled",PROBE)
        self.assertIn("SyntheticOnly",PROBE)

if __name__=="__main__":unittest.main()
