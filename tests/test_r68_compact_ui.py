"""R68 redesign safety: fewer visible actions, same capabilities, no scrollbars."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text("utf-8")
APP=(ROOT/"native-launcher/App.xaml").read_text("utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
PROBE=(ROOT/"native-launcher/Services/UxDensityProbe.cs").read_text("utf-8")
LAYOUT=(ROOT/"native-launcher/Services/WorkbenchLayoutProbe.cs").read_text("utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
TREE=ET.fromstring(UI)
def named(tag,name):
 return next(x for x in TREE.iter(NS+tag) if x.get("Name")==name)
class R68CompactUI(unittest.TestCase):
 def test_primary_sidebar_five_choices_and_all_tools_reachable(self):
  for key in ("NavOverview","NavClient","NavServers","NavReleases","NavTools"):
   self.assertNotEqual(named("Button",key).get("Visibility"),"Collapsed")
  for key in ("NavConsole","NavBackups","NavPlayers","NavSettings"):
   self.assertEqual(named("Button",key).get("Visibility"),"Collapsed")
  tools=named("Button","NavTools")
  actions={x.get("Header") for x in tools.iter(NS+"MenuItem")}
  self.assertGreaterEqual(len(actions),6)
  self.assertTrue({"SSH terminal","Backups and restore","Player accounts",
                   "Settings and source","Rescan saved game and setup"}.issubset(actions))
  # R206 retains Ctrl+K through the same actual WPF key handler, using
  # exact modifiers to avoid treating Shift+Ctrl+K as an unsafe shortcut.
  self.assertIn('KeyDown="MainWindowKeyDown"',UI)
  self.assertIn("private bool ProcessWorkbenchShortcut(Key key, ModifierKeys modifiers,bool editingText)",CODE)
  self.assertIn("if(key==Key.K && modifiers==ModifierKeys.Control)",CODE)
  self.assertIn("OpenTaskHub(this,new RoutedEventArgs())",CODE)
  self.assertIn("CloseTaskHub(this,new RoutedEventArgs())",CODE)
 def test_overview_has_one_clear_next_action(self):
  overview=named("TabItem","OverviewTab")
  self.assertIn("NextStepButton",{x.get("Name") for x in overview.iter(NS+"Button")})
  self.assertNotIn("QUICK ACTIONS",UI)
  self.assertNotIn("Open next step",UI)
  self.assertEqual(named("Button","OverviewInstallUpdateButton").get("Visibility"),"Collapsed")
  # R211: the native self-updater is a single explicit user action, not an
  # extra quick-action strip. Its Check control must remain reachable even
  # while up to date or when the network is unavailable.
  self.assertIn("OverviewInstallUpdateButton.Visibility=canCheck?Visibility.Visible:Visibility.Collapsed;",CODE)
  self.assertIn("OverviewInstallUpdateButton.IsEnabled=canCheck&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ComponentTransferBusy&&!ManagementActionBusy;",CODE)
  self.assertIn("SelfUpdateButton.IsEnabled=canCheck&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ComponentTransferBusy&&!ManagementActionBusy;",CODE)
  self.assertIn("RefreshNativeUpdateActionButtons();",CODE)
  self.assertIn("LauncherRuntimeChannel.AllowInPlaceUpdate",CODE)
 def test_connected_server_one_step_at_a_time_not_dropdown(self):
  panel=named("StackPanel","WizardVerifyPanel")
  server_buttons={x.get("Name") for x in panel.iter(NS+"Button")}
  self.assertTrue({"WizardReconnectButton","WizardRetryInspectionButton",
                   "WizardSkipInspectionButton"}.issubset(server_buttons))
  self.assertEqual(named("Button","ServerMoreActionsButton").get("Visibility"),"Collapsed")
  self.assertIn("SetWizardStep(4)",CODE)
  self.assertIn("SetWizardStep(5)",CODE)
  self.assertIn("CheckWizardStagingAsync",CODE)
  self.assertIn("SkipServerInspection",CODE)
  self.assertIn("Save SSH connection and finish",CODE)
  self.assertIn("WizardScanFailureActions.Visibility=Visibility.Visible",CODE)
  self.assertIn("WizardNextButton.Visibility=Visibility.Collapsed",CODE)
  self.assertIn("if(!_serverSessionVerified)",CODE)
 def test_copy_and_release_secondary_actions_not_deleted(self):
  client=named("TabItem","ClientTab")
  release=named("TabItem","ReleasesTab")
  copyactions={x.get("Click") for x in client.iter(NS+"MenuItem")}
  releaseactions={x.get("Click") for x in release.iter(NS+"MenuItem")}
  self.assertTrue({"DiscoverClient","FindExistingCopy","RefreshCopies",
                   "CheckCompatibility"}.issubset(copyactions))
  self.assertTrue({"SelfUpdate","OpenGitHubReleases","OpenPackageFolder"}.issubset(releaseactions))
  for key in ("PreviousCopyPageButton","NextCopyPageButton",
              "PreviousDestinationPageButton","NextDestinationPageButton",
              "PreviousAssetPageButton","NextAssetPageButton"):
   self.assertIsNotNone(named("Button",key))
   self.assertIn(key+".Visibility",CODE)
  self.assertIn("ResumeCopyButton.Visibility=entries.Any",CODE)
  self.assertIn("PauseCopyButton.Visibility=Visibility.Collapsed",CODE)
 def test_compact_panels_but_no_page_scrollbars(self):
  tabs=list(TREE.iter(NS+"TabItem"))
  self.assertEqual(len(tabs),8)
  for tab in tabs:
   self.assertEqual([x.get("Name") for x in tab.iter()
     if x.tag==NS+"ScrollViewer"],
     ["WizardPanelViewport"] if tab.get("Name")=="ServersTab" else [],
     tab.get("Header"))
  # R181 adds an explicit touch keyboard and selected read-only apps.json
  # inspection; existing eight-panel no-page-scroll constraint remains; one bounded server wizard scroller is permitted.
  # R207 adds only three contextual task controls, all attached to existing
  # eight workspaces. They are never a ninth page or an always-visible
  # quick-action strip: guided Linux releases and custom SSH discovery start
  # collapsed and require deliberate user navigation.
  # R217 adds one hidden read-only action inside existing Releases, not a
  # ninth workspace, a new quick-action strip or page-level scrollbar.
  # R236 adds a collapsed entry and three controls inside the existing
  # advanced server tools, not a new workspace or permanent action strip.
  self.assertEqual(UI.count("<Button"),110)
  client=named("TabItem","ClientTab")
  self.assertEqual({e.get("Click") for e in client.iter(NS+"Button")}.intersection({"BrowseCacheFolder","ApplyCacheFolder","RestoreDefaultCache"}),{"BrowseCacheFolder","ApplyCacheFolder","RestoreDefaultCache"})
  advanced=named("StackPanel","WizardAdvancedPanel")
  panel=named("StackPanel","InstanceReadinessPanel")
  entry=named("Button","InstanceReadinessButton")
  self.assertEqual(advanced.get("Visibility"),"Collapsed")
  self.assertEqual(panel.get("Visibility"),"Collapsed")
  self.assertEqual(entry.get("Visibility"),"Collapsed")
  self.assertIn(panel,list(advanced.iter()))
  self.assertIn(entry,list(advanced.iter()))
  self.assertEqual({e.get("Name") for e in panel.iter(NS+"Button")},
   {"InstanceReadinessRefreshButton","InstanceReadinessCopyButton","InstanceReadinessBackButton"})
  self.assertTrue(all(e.get("MinHeight")=="44" for e in [entry,*panel.iter(NS+"Button")]))
  self.assertEqual(named("Button","WizardReadyToolsButton").get("Click"),"OpenReadyServerTools")
  self.assertEqual(named("Button","WizardToolsReturnButton").get("Click"),"ToggleServerAdvanced")
  self.assertEqual(named("Button","NativeRecoveryRecheckButton").get("Visibility"),"Collapsed")
  self.assertEqual(named("Button","NativeRecoveryRecheckButton").get("MinHeight"),"44")
  self.assertEqual(named("StackPanel","ServerReleaseContextPanel").get("Visibility"),"Collapsed")
  self.assertEqual(named("StackPanel","WizardCustomInstallPanel").get("Visibility"),"Collapsed")
  for required in ("RegisterStreamingButton","RestartStreamingHostButton","Rp6ReadabilityButton","OverviewServerShortcut","OverviewPlayersShortcut","OverviewStreamingShortcut","PlayerJumpToActions","PlayerReturnToAdmin"):
   self.assertIsNotNone(named("Button",required))
  self.assertIn('Name="TouchKeyboardButton"',UI)
  self.assertIn('Click="BrowseStreamingAppList"',UI)
  self.assertIn('Name="OverviewWorkspace"',UI)
  self.assertIn('borderBottom<=grid.ActualHeight+1',LAYOUT)
 def test_menus_use_actual_dark_popup_theme(self):
  self.assertIn('<Style TargetType="MenuItem">',APP)
  self.assertIn('IsHighlighted',APP)
  self.assertIn("tools.IsOpen=true",PROBE)
  self.assertIn("Contrast(fg.Color,bg.Color)>=4.5",PROBE)
  self.assertIn("pagesReachable",PROBE)
  self.assertIn("adaptive=firstStep&&emptyFolderStep&&existingFolderStep",PROBE)
 def test_native_ux_density_report_exposed(self):
  self.assertIn('--ux-density-report',(ROOT/"native-launcher/App.xaml.cs").read_text("utf-8"))
  self.assertIn("SetSyntheticConnectedServerForQa",CODE)
  self.assertIn("VisiblePrimaryNavigation",PROBE)
  self.assertIn("ConnectedServerDirectActions",PROBE)
if __name__=="__main__":unittest.main()
