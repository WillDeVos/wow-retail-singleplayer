"""R172 one-window searchable task hub integration, source + accessibility guards."""
from pathlib import Path
import xml.etree.ElementTree as ET
import unittest

R=Path(__file__).resolve().parents[1]
UI=(R/"native-launcher/MainWindow.xaml").read_text("utf-8")
CODE=(R/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
CATALOG=(R/"native-launcher/Services/LauncherTaskCatalog.cs").read_text("utf-8")
PROBE=(R/"native-launcher/Services/LauncherTaskHubLayoutProbe.cs").read_text("utf-8")
APP=(R/"native-launcher/App.xaml.cs").read_text("utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
TREE=ET.fromstring(UI)
def named(tag,name):
    return next(x for x in TREE.iter(NS+tag) if x.get("Name")==name)

class R172AllTasks(unittest.TestCase):
    def test_control_center_is_inside_existing_wpf_window(self):
        overlay=named("Grid","AllTasksOverlay")
        self.assertEqual(overlay.get("Visibility"),"Collapsed")
        self.assertEqual(overlay.get("Grid.RowSpan"),"3")
        self.assertEqual(overlay.get("Grid.ColumnSpan"),"2")
        self.assertIsNotNone(named("Border","HubCard"))
        self.assertIsNotNone(named("Button","AllTasksButton"))
        self.assertEqual(len(list(TREE.iter(NS+"Window"))),1)

    def test_no_external_process_or_url_on_search(self):
        segment=CODE[CODE.index("    private void OpenTaskHub("):
                     CODE.index("    private void OpenContextActionMenu(")]
        for not_allowed in ("File.Delete(", "Directory.Delete(", "CopyAsync(",
                            "Process.Start(", "HttpClient(", "SaveSettings(",
                            "BackupAsync(", "RestoreServerBackup(", "BootstrapSshKey("):
            self.assertNotIn(not_allowed,segment)
        self.assertIn("LauncherTaskCatalog.Search(HubSearchBox.Text)",segment)
        self.assertIn("HubTaskItems.ItemsSource=filtered;",segment)

    def test_search_and_keyboard_are_discoverable(self):
        self.assertEqual(named("TextBox","HubSearchBox").get("KeyDown"),"HubSearchKeyDown")
        self.assertEqual(named("TextBox","HubSearchBox").get("TextChanged"),"HubSearchChanged")
        self.assertEqual(named("Button","AllTasksButton").get("Click"),"OpenTaskHub")
        self.assertEqual(named("Button","HubCloseButton").get("Click"),"CloseTaskHub")
        self.assertIn("Keyboard.Modifiers.HasFlag(ModifierKeys.Control)",CODE)
        self.assertIn("e.Key==Key.Escape && AllTasksOverlay.Visibility==Visibility.Visible",CODE)
        self.assertIn("if(e.Key==Key.Enter)",CODE)
        self.assertIn("Keyboard.Focus(HubSearchBox);",CODE)

    def test_existing_eight_workspaces_unchanged(self):
        tabs=list(TREE.iter(NS+"TabItem"))
        self.assertEqual(len(tabs),8)
        buttons=named("ItemsControl","HubTaskItems")
        self.assertIsNotNone(buttons)
        self.assertEqual(len(list(buttons.iter(NS+"UniformGrid"))),1)
        self.assertEqual([x.get("Name") for x in TREE.iter()
            if x.tag==NS+"ScrollViewer"],["WizardPanelViewport"])
        for key in ("NavOverview","NavClient","NavServers","NavReleases","NavTools"):
            self.assertIsNotNone(named("Button",key))

    def test_every_navigation_is_to_an_existing_workspace(self):
        self.assertIn("LauncherTaskCatalog.Find(id)",CODE)
        self.assertIn("MainTabs.SelectedIndex=task.PageIndex;",CODE)
        self.assertIn("if(task.PageIndex==4)",CODE)
        self.assertIn("OpenSshConsole(this,new RoutedEventArgs())",CODE)
        self.assertIn("Only navigate to existing UI",CODE)

    def test_task_selection_restores_focus_for_same_and_new_workspace(self):
        route=CODE[CODE.index("    private void NavigateToHubTask("):
                   CODE.index("    private void OpenContextActionMenu(")]
        self.assertIn("MainTabs.SelectedIndex=task.PageIndex;",route)
        self.assertIn("CloseTaskHubCore(deferWorkspaceFocus:true)",route)
        close=CODE[CODE.index("    private void CloseTaskHubCore("):
                   CODE.index("    private void HubSearchChanged(")]
        self.assertIn("CloseTaskHubCore(deferWorkspaceFocus:false)",CODE)
        self.assertIn("Dispatcher.BeginInvoke",close)
        self.assertIn("DispatcherPriority.Loaded",close)
        self.assertIn("RestoreWorkspaceFocus(workspace)",close)
        self.assertIn("internal Control? ControllerFocusedControlForQa",CODE)
        self.assertIn("NavigateToHubTaskForQa",PROBE)
        self.assertIn("NavigateToHubTaskForQa",PROBE)
        self.assertIn("SameWorkspaceFocusRestored",PROBE)
        self.assertIn("CrossWorkspaceFocusRestored",PROBE)
        self.assertIn("MissingFocusFallbackRestored",PROBE)
        controller=(R/"native-launcher/MainWindow.Controller.cs").read_text("utf-8")
        self.assertIn("WalkInteractiveControls(MainTabs)",controller)
        self.assertIn("FirstOrDefault(IsUsableControllerControl)",controller)
        self.assertIn("ForgetWorkspaceFocusForQa",PROBE)

    def test_preserve_old_tools_menu_and_no_scroll_needs(self):
        self.assertIn("private void OpenToolsMenu(",CODE)
        menu=named("Button","NavTools")
        headers={x.get("Header") for x in menu.iter(NS+"MenuItem")}
        self.assertTrue({"Player accounts","Backups and restore","SSH terminal"}.issubset(headers))
        self.assertEqual(UI.count("<ScrollViewer"),1)
        self.assertIn('Name="WizardPanelViewport"',UI)
        self.assertIn('VerticalScrollBarVisibility="Hidden"',UI)

    def test_native_100_125_150_percent_viewport_acceptance(self):
        self.assertIn("new[] {100,125,150}",PROBE)
        self.assertIn("new MainWindow(skipStartup:true)",PROBE)
        self.assertIn("window.UpdateLayout();",PROBE)
        self.assertIn("window.HubTaskItems.Items.Count",PROBE)
        self.assertIn("x.TaskButtonsVisible && x.CardFits",PROBE)
        self.assertIn("window.SearchTaskHubForQa(\"backup\")",PROBE)
        self.assertIn("window.SearchTaskHubForQa(\"this task absolutely does not exist\")",PROBE)
        self.assertIn("--task-hub-layout-report",APP)

    def test_catalogue_explicitly_defers_compatibility(self):
        self.assertIn("Do not advertise absent game features",CATALOG)
        self.assertIn("Open the protected in-app Linux console",CATALOG)
        for not_allowed in ("build_auth_key","WorldSocket","AuthCheckSeed",
                            "Directory.Delete(","File.WriteAllBytes(",
                            "Process.Start(","HttpClient("):
            self.assertNotIn(not_allowed,CATALOG)

    def test_accessibility_and_no_hidden_inert_command(self):
        self.assertEqual(named("Grid","AllTasksOverlay").get("KeyboardNavigation.TabNavigation"),"Cycle")
        button=named("Button","HubCloseButton")
        self.assertTrue(any("AutomationProperties.Name"==key for key in button.attrib))
        self.assertEqual(named("TextBlock","HubEmptyMessage").get("Visibility"),"Collapsed")
        self.assertIn("HubEmptyMessage.Visibility=filtered.Count==0",CODE)

if __name__=="__main__":
    unittest.main()
