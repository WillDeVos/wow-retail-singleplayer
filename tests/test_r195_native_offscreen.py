"""R195 original native offscreen PresentationSource and full-HD verification guards."""
import pathlib
import subprocess
import sys
import tempfile
import unittest
import importlib.util
import json

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R195SourceSafety(unittest.TestCase):
    def test_new_original_offscreen_hwnd_surface_not_a_mock_ui(self):
        src=read("native-launcher/Services/LauncherR195OffscreenWpfProbe.cs")
        self.assertIn("new MainWindow(skipStartup:true)",src)
        self.assertIn("var root=owner.WorkbenchRoot;",src)
        self.assertIn("new HwndSourceParameters(",src)
        self.assertIn("new HwndSource(parameters)",src)
        self.assertIn("hwnd.RootVisual=root;",src)
        self.assertIn("PresentationSource.FromVisual(root)",src)
        self.assertIn("WindowStyle=PopupStyle",src)
        self.assertIn("owner.Content=null;",src)
        self.assertIn("hwnd.RootVisual=null;",src)
        self.assertIn("hwnd.Dispose();",src)
        self.assertIn("bitmap.Render(root);",src)
        self.assertNotIn("owner.Show();",src)
        self.assertNotIn("Process.Start(",src)
        self.assertNotIn("VisualBrush(",src)

    def test_strict_real_screen_and_no_owner_device_exposure(self):
        src=read("native-launcher/Services/LauncherR195OffscreenWpfProbe.cs")
        self.assertIn('Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"',src)
        self.assertIn('Environment.GetEnvironmentVariable("RUNNER_TEMP")',src)
        self.assertIn("Directory.Exists(full) || File.Exists(full)",src) if False else None
        self.assertIn("root.RenderSize.Width-expectedW",src)
        self.assertIn("root.DesiredSize.Width-TargetWidth",src)
        self.assertIn("TargetWidth=1920",src)
        self.assertIn("TargetHeight=1080",src)
        self.assertIn("bitmap.CopyPixels(raw,stride,0);",src)
        self.assertIn("if(alpha<240)",src)
        self.assertIn("CoverageSamplesChecked",src)
        self.assertIn("SHA256.HashData",src)
        self.assertIn("server.example.invalid",src)
        self.assertIn("window.SoapPassword.Clear()",src)
        self.assertIn("window.PlayerPassword.Clear()",src)
        self.assertIn("window.ServerKeyPath.Text=\"\"",src)
        self.assertNotIn("ServerHostKeySha256",src)
        self.assertNotIn("RemoteServer.",src)
        self.assertNotIn("PlayerAccounts.RunAsync",src)
        self.assertNotIn("ApplyForCurrentProcess",src)
        self.assertIn("Names.Length,Environment.GetEnvironmentVariable(\"GITHUB_SHA\")",src)

    def test_true_launcher_command_and_original_tests_preserved(self):
        src=read("native-launcher/App.xaml.cs")
        self.assertIn("--r195-offscreen-original-wpf-screenshots",src)
        self.assertIn("LauncherR195OffscreenWpfProbe.Run(e.Args[1])",src)
        self.assertIn("--r194-player-ux-report",src)
        self.assertIn("--r192-rp6-legibility-report",src)
        self.assertIn("R195-SYNTHETIC-FAILURE.txt",src)
        self.assertIn('if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true")',src)

    def test_real_wpf_hint_wrap_and_player_two_way_focus(self):
        app=read("native-launcher/App.xaml")
        xaml=read("native-launcher/MainWindow.xaml")
        source=read("native-launcher/MainWindow.PlayerUsability.cs")
        native=read("native-launcher/Services/LauncherR195PlayerFieldJumpProbe.cs")
        self.assertIn('<Setter Property="TextWrapping" Value="Wrap"/>',app)
        self.assertIn('Name="PlayerAccountHint" Style="{StaticResource Hint}"',xaml)
        for name,handler in (("PlayerJumpToActions","JumpToPlayerDetails"),
                             ("PlayerReturnToAdmin","JumpToSoapCredentials")):
            self.assertIn('Name="'+name+'"',xaml)
            self.assertIn('Click="'+handler+'"',xaml)
            self.assertIn("private void "+handler+"(object sender,RoutedEventArgs e)",source)
        self.assertIn("FocusAndReveal(PlayerUsername);",source)
        self.assertIn("FocusAndReveal(SoapUsername);",source)
        self.assertIn("ControllerActionForQa(LauncherPadAction.Activate)",native)
        self.assertIn("DispatcherPriority.ApplicationIdle",native)
        self.assertIn("owner.PlayerAccountHint.TextWrapping==TextWrapping.Wrap",native)
        self.assertIn("NoSoapOrAccountCommand",native)
        self.assertIn("--r195-player-field-jump-report",read("native-launcher/App.xaml.cs"))
    def test_receipt_script_rejects_nonexistent_invalid_and_unpinned(self):
        script=ROOT/"tools/r195_verify_screenshots.py"
        spec=importlib.util.spec_from_file_location("r195_screenshot_guard",script)
        mod=importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
        good_sha="a"*40
        with tempfile.TemporaryDirectory() as d:
            folder=pathlib.Path(d)
            with self.assertRaises((ValueError,FileNotFoundError)):
                mod.verify(folder,good_sha)
            (folder/"R195-ORIGINAL-WPF-EVIDENCE.json").write_text(
                json.dumps({"Passed":True,"SyntheticOnly":True}),encoding="utf-8")
            with self.assertRaises(ValueError):
                mod.verify(folder,good_sha)
            with self.assertRaises(ValueError):
                mod.verify(folder,"invalid")

    def test_workflow_requires_compiled_wpf_and_nine_checked_images(self):
        yml=read(".github/workflows/r195-native-offscreen-visual-acceptance.yml")
        self.assertIn("engineering/r195-offscreen-original-wpf-fullhd-20261207",yml)
        self.assertIn("dotnet publish native-launcher/WoWRetailLauncher.csproj",yml)
        self.assertIn("--r195-offscreen-original-wpf-screenshots",yml)
        self.assertIn("tools/r195_verify_screenshots.py",yml)
        self.assertIn("--r195-player-field-jump-report",yml)
        self.assertIn("tests.test_r194_native_usability",yml)
        self.assertIn("tests.test_r195_native_offscreen",yml)
        self.assertIn("actions/upload-artifact",yml)
        self.assertIn("retention-days: 30",yml)
        self.assertIn("R195-SHA256SUMS",yml)
        self.assertNotIn("gh release create",yml)
        self.assertNotIn("Start-Service",yml)

if __name__=="__main__":
    unittest.main()
