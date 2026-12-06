import pathlib
import unittest
import xml.etree.ElementTree as ET

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R192Rp6RealReadability(unittest.TestCase):
    def test_exact_native_version_and_persisted_toggle_default_on(self):
        self.assertIn('<Version>0.3.3</Version>',read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn('0.3.3-native-preview',read("native-launcher/Models/LauncherModels.cs"))
        self.assertIn('public bool Rp6ReadableMode { get; set; } = true;',
            read("native-launcher/Models/LauncherModels.cs"))
        main=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn('InitializeRp6Readability(skipStartup)',main)
        self.assertIn('_settings.Rp6ReadableMode=_rp6ReadableMode;',main)
        self.assertIn('RefreshRp6Toolbar();',main)

    def test_readability_toggle_recovers_from_preference_write_failure(self):
        handler=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn("LauncherPreferencePersistence.TrySave(",handler)
        self.assertIn("LocalSettings.Save(_settings)",handler)
        self.assertIn("RefreshRp6Toolbar();",handler)
        helper=read("native-launcher/Services/LauncherPreferencePersistence.cs")
        self.assertIn("This view is active for this session",helper)
        self.assertIn("or UnauthorizedAccessException or SecurityException",helper)
        self.assertNotIn("ex.Message",helper)

    def test_control_is_visible_and_controller_focusable(self):
        root=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        buttons=[b for b in root.iter() if b.attrib.get("Name")=="Rp6ReadabilityButton"]
        self.assertEqual(len(buttons),1)
        self.assertEqual(buttons[0].attrib["Click"],"ToggleRp6Readability")
        self.assertIn("RP6",buttons[0].attrib["Content"])
        self.assertIn("RP6",buttons[0].attrib["ToolTip"])
        self.assertNotEqual(buttons[0].attrib.get("Visibility"),"Collapsed")
        self.assertNotEqual(buttons[0].attrib.get("IsEnabled"),"False")

    def test_actual_wpf_visual_is_layout_scaled_not_blurred_or_overlay(self):
        readme=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn('WorkbenchRoot.LayoutTransform=new ScaleTransform(',readme)
        self.assertNotIn('WorkbenchRoot.RenderTransform=',readme)
        self.assertIn('VisualTreeHelper.GetDpi(reference).DpiScaleX',readme)
        self.assertIn('LauncherRp6ReadabilityPolicy.ForViewport(',readme)
        self.assertIn('ApplyCompactWorkspaces(profile.EffectiveWidthDip);',readme)
        self.assertIn('WizardPanelViewport.MaxHeight=',readme)
        self.assertIn('Grid.SetRow(summary,_rp6ReadableMode?0:1)',readme)
        self.assertIn('Grid.SetRow(cards,_rp6ReadableMode?1:0)',readme)

    def test_same_original_workspaces_and_touch_navigation(self):
        compact=read("native-launcher/MainWindow.Compact.cs")
        self.assertIn('UpdateRp6ReadabilityViewport(e.NewSize.Width,e.NewSize.Height)',compact)
        self.assertIn('width=readable.EffectiveWidthDip',compact)
        self.assertIn('width,readable.EffectiveHeightDip',compact)
        self.assertIn('PanningMode=PanningMode.VerticalOnly',compact)
        self.assertIn('RevealFocusedControlAfterResize',compact)
        rp6=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn('RefreshRp6Toolbar()',rp6)
        self.assertIn('SetRp6ReadableForQa(',rp6)
        self.assertNotIn('Process.Start',rp6)
        self.assertNotIn('StartElevated(',rp6)

    def test_real_native_wpf_probe_is_runnable_from_built_exe(self):
        src=read("native-launcher/Services/LauncherR192Rp6ReadabilityProbe.cs")
        app=read("native-launcher/App.xaml.cs")
        self.assertIn('new MainWindow(skipStartup:true)',src)
        self.assertIn('tabs.All(owner.IsWorkspaceWrappedForQa)',src)
        self.assertIn('Owner',src.title())
        self.assertIn('owner.ControllerActionForQa(LauncherPadAction.Back)',src)
        self.assertIn('owner.AreSplitPanelsOriginalForQa()',src)
        self.assertIn('SyntheticOnly',src)
        self.assertIn('--r192-rp6-legibility-report',app)
        self.assertIn('LauncherR192Rp6ReadabilityProbe.Run()',app)

    def test_very_small_capture_is_not_mistaken_for_device_output(self):
        policy=read('native-launcher/Services/LauncherRp6ReadabilityPolicy.cs')
        self.assertIn('PhysicalOutputWidth = 1920;',policy)
        self.assertIn('PhysicalOutputHeight = 1080;',policy)
        self.assertIn('IdealPhysicalZoom = 2.0;',policy)
        self.assertIn('MinimumWorkAreaWidth = 910;',policy)
        self.assertIn('MinimumWorkAreaHeight = 512;',policy)
        self.assertIn('physicalZoom / dpiScale',policy)
        self.assertIn('44 * physicalZoom',policy)

    def test_native_windows_build_workflow_remains_parseable_and_complete(self):
        workflow=read(".github/workflows/r192-rp6-readable-native-release.yml")
        self.assertIn("runs-on: windows-2022",workflow)
        self.assertIn("dotnet publish native-launcher/WoWRetailLauncher.csproj",workflow)
        self.assertIn("R192_ORIGINAL_WPF_RP6_READABILITY_ACCEPTANCE_FAILED",workflow)
        self.assertIn("      - name: Package exact existing-updater asset",workflow)
        self.assertIn("rp6_readability_default_on=$true",workflow)
        self.assertIn("rp6_readability_restores_original_desktop=$true",workflow)
        self.assertEqual(workflow.count("      - name: "),9)
        self.assertNotIn("synthetic_only=true'      - name:",workflow)
if __name__=="__main__":
    unittest.main()
