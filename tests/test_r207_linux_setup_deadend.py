"""R207: source-only Linux setup video defect regression. No remote contact."""
import pathlib
import unittest

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path): return (ROOT/path).read_text(encoding="utf-8")

class R207LinuxSetupDeadEnd(unittest.TestCase):
    def test_video_reproduced_release_router_is_linux_only(self):
        src=read("native-launcher/MainWindow.xaml.cs")
        xaml=read("native-launcher/MainWindow.xaml")
        self.assertIn('OpenLinuxServerReleases',src)
        self.assertIn('DownloadPlatform.SelectedIndex=1',src)
        self.assertIn('ServerLinuxReleasePolicy.IsLinux71240Candidate',src)
        self.assertIn('DownloadVerifiedAssetButton.IsEnabled=false;',src)
        self.assertIn('Click="OpenLinuxServerReleases"',xaml)
        self.assertIn('Click="ReturnFromServerReleases"',xaml)
        self.assertIn('MainTabs.SelectedItem==ReleasesTab && _serverReleaseContext',
                      read("native-launcher/MainWindow.Controller.cs"))
        self.assertIn('ReturnFromServerReleases(this,new RoutedEventArgs())',
                      read("native-launcher/MainWindow.Controller.cs"))

    def test_owner_advanced_package_route_and_contextual_empty_state(self):
        import xml.etree.ElementTree as ET
        tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        named=lambda name: next(e for e in tree.iter() if e.get("Name")==name)
        route=named("FindServerPackagesButton")
        self.assertEqual(route.get("Click"),"OpenLinuxServerReleases")
        self.assertEqual(route.get("MinHeight"),"44")
        discovery=named("DiscoverExistingFromPackagesButton")
        self.assertIn(discovery,list(named("ServerReleaseContextPanel").iter()))
        self.assertEqual(discovery.get("MinHeight"),"44")
        self.assertEqual(named("ServerReleaseContextPanel").get("Visibility"),"Collapsed")
        main=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn("GeneralReleaseAssetsPanel.Visibility=general",main)
        self.assertIn("GeneralReleaseDetails.Visibility=general",main)
        self.assertIn("GuidedPackageStatus(_assetFiltered.Length,_releaseMetadataFresh)",main)
        self.assertIn("DownloadPlatform.SelectedIndex=_serverReleasePreviousPlatform",main)
        self.assertIn("NeedsExistingServerDiscovery()",main)
        self.assertIn("Find your server installation",main)
        probe=read("native-launcher/Services/LauncherR207LinuxWizardWpfProbe.cs")
        for token in ("AdvancedPackageRouteHasNoGenericControls","MissingAndStaleAvailabilityDistinct",
                      "DirectExistingDiscoveryAndGeneralViewRestored",
                      "owner.SetControllerFocusForQa(owner.FindServerPackagesButton)"):
            self.assertIn(token,probe)

    def test_readiness_evidence_is_current_and_not_service_authority(self):
        main=read("native-launcher/MainWindow.xaml.cs")
        inventory=main.split("private async Task InspectExistingServerAsync()",1)[1].split("private void SkipServerInspection",1)[0]
        self.assertEqual(inventory.count("if(!InventoryReadCurrent(identityEpoch))return;"),2)
        self.assertLess(inventory.index("if(!InventoryReadCurrent(identityEpoch))return;"),inventory.index("_serverInventory=inventory;"))
        folder=main.split("private async Task CheckWizardStagingAsync()",1)[1].split("private async void PrepareServerWorkspace",1)[0]
        self.assertEqual(folder.count("if(!StagingReadCurrent(identityEpoch,folderEpoch,folder))return;"),2)
        self.assertLess(folder.index("if(!StagingReadCurrent(identityEpoch,folderEpoch,folder))return;"),folder.index("_stagingReady=found;"))
        self.assertIn("++_stagingSelectionEpoch;",main)
        self.assertIn("ClearSetupEvidenceForNewVerification();",main)
        self.assertIn("else if(_serverInventoryBusy)",main)
        policy=read("native-launcher/Services/ServerCustomInstallProbe.cs").split("internal static class ServerSetupReadinessPresentation",1)[1]
        for marker in ("Connection: verify SSH","Schemas and migrations: not verified","Game services: instance readiness not verified"):
            self.assertIn(marker,policy)
        self.assertIn("ReadinessEvidenceRejectsChangedConnectionAndFolder",read("native-launcher/Services/LauncherR207LinuxWizardWpfProbe.cs"))

    def test_linux_setup_choices_do_not_require_staging(self):
        import xml.etree.ElementTree as ET
        tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        named=lambda name: next(e for e in tree.iter() if e.get("Name")==name)
        entry=named("WizardReadyPrepareFolderButton")
        self.assertIn(entry,list(named("WizardReadyPanel").iter()))
        self.assertEqual(entry.get("Click"),"OpenOptionalStagingFromReady")
        self.assertEqual(entry.get("MinHeight"),"44")
        code=read("native-launcher/MainWindow.xaml.cs")
        choices=code.split("private void ReviewLinuxSetupChoices(",1)[1].split("private void OpenOptionalStagingFromReady",1)[0]
        optional=code.split("private void OpenOptionalStagingFromReady(",1)[1].split("private string? _observedEndpoint",1)[0]
        for body in (choices,optional):
            self.assertNotIn("CheckWizardStagingAsync(",body)
            self.assertNotIn("PrepareServerWorkspace(",body)
            self.assertNotIn("SaveSettings(",body)
        self.assertIn("SetWizardStep(5)",choices)
        self.assertIn("SetWizardStep(4)",optional)
        self.assertIn("CurrentServerMatchesVerifiedSession()",optional)
        self.assertIn("ReviewLinuxSetupChoices",code.split("private void SkipServerInspection(",1)[1].split("private void StagingFolderChanged",1)[0])
        probe=read("native-launcher/Services/LauncherR207LinuxWizardWpfProbe.cs")
        for marker in ("InspectionReviewsChoicesWithoutStaging","OptionalFolderNavigationDoesNotContactServer","SkippedInspectionStillOffersExistingDiscovery"):
            self.assertIn(marker,probe)

    def test_readonly_path_discovery_and_stale_identity_gate(self):
        src=read("native-launcher/Services/ServerCustomInstallProbe.cs")
        ui=read("native-launcher/MainWindow.xaml.cs")
        for token in ('test -x','test -d','TryCommand','Parse(',
                      'RequestedOriginalBuild="12.1.7.71240"',
                      'NOT verified'):
            self.assertIn(token,src)
        for token in ('CurrentServerMatchesVerifiedSession()',
                      'identityEpoch!=_serverVerificationEpoch',
                      'pathEpoch!=_customInstallEpoch',
                      'ServerCustomInstallProbe.Parse(response)',
                      '_customInstallFinding=null;'):
            self.assertIn(token,ui)
        self.assertNotIn('sudo ',src)
        self.assertNotIn('find /',src)

    def test_actual_hosted_wpf_acceptance_not_visual_mock(self):
        probe=read("native-launcher/Services/LauncherR207LinuxWizardWpfProbe.cs")
        app=read("native-launcher/App.xaml.cs")
        workflow=read(".github/workflows/r207-native-linux-setup-fullhd.yml")
        self.assertIn('new MainWindow(skipStartup:true)',probe)
        self.assertIn('foreach(var dpi in new[]{100,125,150})',probe)
        self.assertIn('ControllerActionForQa(LauncherPadAction.Back)',probe)
        self.assertIn('ControllerActionForQa(LauncherPadAction.Activate)',probe)
        self.assertIn('--r207-linux-server-wizard-report',app)
        self.assertIn('LauncherR207LinuxWizardWpfProbe.Run()',app)
        self.assertIn('tests.test_r207_linux_setup_deadend',workflow)
        self.assertIn('--r207-linux-server-wizard-report',workflow)
        self.assertIn('r195_verify_screenshots.py',workflow)
        self.assertIn('r203_verify_orphan_screenshot.py',workflow)

if __name__=="__main__":
    unittest.main()
