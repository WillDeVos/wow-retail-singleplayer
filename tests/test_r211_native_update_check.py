"""R211 original native WPF: keep a user-accessible self-update check even offline."""
import pathlib
import unittest

R=pathlib.Path(__file__).resolve().parents[1]
def src(name): return (R/name).read_text(encoding="utf-8")

class NativeUpdateRetry(unittest.TestCase):
    def test_existing_native_buttons_do_not_disappear_when_no_update(self):
        code=src("native-launcher/MainWindow.xaml.cs")
        ui=src("native-launcher/MainWindow.xaml")
        self.assertIn("RefreshNativeUpdateActionButtons();",code)
        self.assertIn("OverviewInstallUpdateButton.Visibility=canCheck?Visibility.Visible:Visibility.Collapsed;",code)
        self.assertIn("SelfUpdateButton.Visibility=canCheck?Visibility.Visible:Visibility.Collapsed;",code)
        self.assertIn("LauncherRuntimeChannel.AllowInPlaceUpdate",code)
        self.assertIn("have not been verified. Use Check for launcher updates to retry.",code)
        self.assertIn('MinHeight="44"',ui)
        self.assertIn('Name="SelfUpdateButton"',ui)
        self.assertIn('Name="OverviewInstallUpdateButton"',ui)
        # Exactly one new original 44-DIP recheck button, hidden absent recovery.
        self.assertEqual(ui.count("<Button"),110)
        for action in ("BrowseCacheFolder","ApplyCacheFolder","RestoreDefaultCache"):
            self.assertIn('Click="'+action+'"',ui)
        self.assertIn('Name="WizardReadyToolsButton"',ui)
        self.assertIn('Name="WizardToolsReturnButton"',ui)
        self.assertIn('Name="OverviewStreamingShortcut"',ui)
        self.assertIn('Click="OpenQuickStreaming"',ui)
        import xml.etree.ElementTree as ET
        tree=ET.fromstring(ui)
        ns="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
        # R236 adds four contextual controls, never an Overview quick-action strip.
        advanced=next(e for e in tree.iter(ns+"StackPanel") if e.get("Name")=="WizardAdvancedPanel")
        panel=next(e for e in advanced.iter(ns+"StackPanel") if e.get("Name")=="InstanceReadinessPanel")
        entry=next(e for e in advanced.iter(ns+"Button") if e.get("Name")=="InstanceReadinessButton")
        self.assertEqual(advanced.get("Visibility"),"Collapsed")
        self.assertEqual(panel.get("Visibility"),"Collapsed")
        self.assertEqual(entry.get("Visibility"),"Collapsed")
        self.assertEqual(entry.get("MinHeight"),"44")
        self.assertEqual({e.get("Name") for e in panel.iter(ns+"Button")},
            {"InstanceReadinessRefreshButton","InstanceReadinessCopyButton","InstanceReadinessBackButton"})
        self.assertTrue(all(e.get("MinHeight")=="44" for e in panel.iter(ns+"Button")))
        overview=next(e for e in tree.iter(ns+"TabItem") if e.get("Name")=="OverviewTab")
        matches=[e for e in overview.iter(ns+"Button") if e.get("Name")=="OverviewStreamingShortcut"]
        self.assertEqual(len(matches),1)
        self.assertEqual(matches[0].get("Click"),"OpenQuickStreaming")
        self.assertGreaterEqual(int(matches[0].get("MinHeight")),44)
        self.assertIn('Name="NativeRecoveryRecheckButton"',ui)
        self.assertIn('Click="RecheckNativeRecovery"',ui)
    def test_fresh_release_required_before_install_label_and_refresh(self):
        code=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("_latestNativeUpdate=_releaseMetadataFresh",code)
        self.assertIn("RefreshNativeUpdateActionButtons();",code)
        # R213 accepts only the latest authoritative async feed before
        # setting fresh metadata; a delayed response must not re-enable Install.
        self.assertIn('if(!AcceptReleaseMetadata(request,freshReleases))',code)
        self.assertIn('if(request!=_releaseCheckEpoch)return false;',code)
        self.assertIn('_releaseMetadataFresh=true;',code)
        self.assertIn('_latestNativeUpdate=null;\n            PresentRuntimeUpdates();',code)
        self.assertIn("GetReleasesAsync(CancellationToken.None)",code)
        self.assertIn("SelfUpdater.Begin(downloaded,update.Asset.Sha256!)",code)
    def test_actual_compiled_hosted_wpf_at_three_dpi_without_network(self):
        probe=src("native-launcher/Services/LauncherR211NativeUpdateCheckWpfProbe.cs")
        app=src("native-launcher/App.xaml.cs")
        wf=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("new MainWindow(skipStartup:true)",probe)
        self.assertIn("foreach(var dpi in new[]{100,125,150})",probe)
        self.assertIn("SetControllerFocusForQa(owner.SelfUpdateButton)",probe)
        self.assertIn("SetSyntheticNativeUpdateForQa(true,fresh:false)",probe)
        self.assertIn("NoServerOrPlayerAction",probe)
        self.assertNotIn("HttpClient",probe)
        self.assertNotIn("Process.Start(",probe)
        self.assertIn("--r211-update-check-wpf-report",app)
        self.assertIn("LauncherR211NativeUpdateCheckWpfProbe.Run()",app)
        self.assertIn("tests.test_r211_native_update_check",wf)
        self.assertIn("--r211-update-check-wpf-report",wf)
        self.assertNotIn("gh release create",wf)

if __name__=="__main__":unittest.main()
