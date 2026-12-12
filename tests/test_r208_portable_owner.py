"""R208 actual isolated original WPF candidate and owner-only Apollo handoff."""
import pathlib
import unittest

R=pathlib.Path(__file__).resolve().parents[1]
def read(path):return (R/path).read_text(encoding="utf-8")
class R208PortableOwner(unittest.TestCase):
    def test_isolated_compilation_and_explicit_provider_noninterference(self):
        channel=read("native-launcher/Services/LauncherRuntimeChannel.cs")
        source=read("native-launcher/MainWindow.xaml.cs")
        plan=read("native-launcher/Services/LauncherR208Rp6OwnerPlan.cs")
        self.assertIn("R208 RP6 PORTABLE QA",channel)
        self.assertIn("if(LauncherRuntimeChannel.IsRp6PortableQa)",source)
        self.assertIn("RegisterStreamingButton.IsEnabled=false;",source)
        # R213's common predicate now explicitly refuses portable QA and
        # unverified Apollo/Sunshine states rather than a single bool check.
        policy=read("native-launcher/Services/StreamingUiSafety.cs")
        self.assertIn("RegisterStreamingButton.IsEnabled=StreamingUiSafety.CanRegister(",source)
        self.assertIn("!portableQa && defaultReviewed",policy)
        self.assertIn('defaultState=="Missing"',policy)
        self.assertIn("never creates, replaces, registers or restarts",plan)
        self.assertIn("AutomaticRegistrationAllowed",plan)
        self.assertIn("OwnerManualOnly",plan)
        self.assertIn("SEPARATELY NAMED",plan)
        self.assertNotIn("Process.Start(",plan)
        self.assertNotIn("File.WriteAll",plan)
    def test_real_native_wpf_and_source_pinned_bundle(self):
        app=read("native-launcher/App.xaml.cs")
        wf=read(".github/workflows/r208-native-rp6-owner-qa-fullhd.yml")
        probe=read("native-launcher/Services/LauncherR208PortableOwnerWpfProbe.cs")
        self.assertIn("--r208-portable-owner-report",app)
        self.assertIn("LauncherR208PortableOwnerWpfProbe.Run()",app)
        self.assertIn("new MainWindow(skipStartup:true)",probe)
        self.assertIn("foreach(var dpi in new[]{100,125,150})",probe)
        self.assertIn("ControllerActionForQa(LauncherPadAction.Back)",probe)
        self.assertIn("ControllerActionForQa(LauncherPadAction.Activate)",probe)
        self.assertIn("-p:RP6PortableQa=true",wf)
        self.assertIn("tests.test_r208_portable_owner",wf)
        self.assertIn("--r208-portable-owner-report",wf)
        self.assertIn("tools/r208_verify_portable_candidate.py",wf)
        self.assertIn("r195_verify_screenshots.py",wf)
        self.assertIn("r203_verify_orphan_screenshot.py",wf)
        self.assertIn("sha256",read("tools/r208_verify_portable_candidate.py"))
        self.assertIn("source_commit",read("tools/r208_verify_portable_candidate.py"))
    def test_no_extra_quick_action_strips(self):
        ui=read("native-launcher/MainWindow.xaml")
        self.assertIn('Name="PortableOwnerGuidance" Visibility="Collapsed"',ui)
        self.assertIn("AutomationProperties.LiveSetting",ui)
        # R217 adds exactly ONE hidden-until-needed 44-DIP read-only recovery
        # recheck button inside existing Releases. Not a quick-action strip.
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
        self.assertIn('Name="NativeRecoveryRecheckButton" Visibility="Collapsed"',ui)
        self.assertIn('Click="RecheckNativeRecovery"',ui)

if __name__=="__main__":
    unittest.main()
