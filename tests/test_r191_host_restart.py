import pathlib
import unittest
import xml.etree.ElementTree as ET

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R191RestartHost(unittest.TestCase):
    def test_exact_native_win32_host_service_scope(self):
        src=read("native-launcher/Services/StreamingHostRestart.cs")
        for marker in ('"ApolloService"', '"SunshineService"',
                       'MatchesServiceExecutable(', 'ReadVerifiedBinary(',
                       'QueryServiceConfigW', 'QueryServiceStatusEx',
                       'ControlService(', 'StartService(',
                       'ServiceRunning', 'ServiceStopped',
                       'WindowsBuiltInRole.Administrator',
                       'StreamingRegistration.Inspect(provider',
                       'TimeSpan.FromSeconds(35)'):
            self.assertIn(marker,src)
        self.assertNotIn('sc.exe',src)
        self.assertNotIn('powershell.exe',src)
        self.assertNotIn('Process.Kill(',src)

    def test_uac_is_interactive_but_restart_never_automatic(self):
        src=read("native-launcher/Services/StreamingHostRestart.cs")
        self.assertIn('Verb = "runas"',src)
        self.assertIn('start.ArgumentList.Add("--restart-streaming-host")',src)
        self.assertIn('StartElevated(',src)
        self.assertIn('RestartElevated(',src)
        entry=read("native-launcher/App.xaml.cs")
        self.assertIn('e.Args[0]=="--restart-streaming-host"',entry)
        self.assertIn('e.Args.Length==2',entry)
        self.assertIn('StreamingHostRestart.RestartElevated(e.Args[1])',entry)
        ui=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn('private async void RestartStreamingHost(',ui)
        self.assertIn('StreamingHostRestart.StartElevated(provider)',ui)
        self.assertIn('await elevated.WaitForExitAsync()',ui)
        self.assertIn('ConfirmApproval(',ui)
        self.assertIn('THIS WILL INTERRUPT ANY ACTIVE',ui)
        startup=ui.split("private async Task FirstLaunchAsync()",1)[1].split(
            "private async Task InspectAsync()",1)[0]
        self.assertNotIn('StartElevated(',startup)
        self.assertNotIn('RestartElevated(',startup)
        registration=ui.split('private async void RegisterStreamingEntry(',1)[1].split(
            'private void RefreshStreamingRestartAvailability()',1)[0]
        self.assertNotIn('StreamingHostRestart.StartElevated',registration)
        self.assertIn('RefreshStreamingRestartAvailability();',registration)

    def test_real_wpf_restart_button_with_safe_default(self):
        tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        matches=[e for e in tree.iter() if e.attrib.get("Name")=="RestartStreamingHostButton"]
        self.assertEqual(len(matches),1)
        button=matches[0]
        self.assertEqual(button.attrib["IsEnabled"],"False")
        self.assertEqual(button.attrib["Click"],"RestartStreamingHost")
        self.assertGreaterEqual(int(button.attrib["MinHeight"]),44)
        self.assertEqual(button.attrib["HorizontalAlignment"],"Stretch")
        self.assertIn("Apollo",button.attrib["Content"])
        self.assertEqual(len([e for e in tree.iter() if e.attrib.get("Name")=="StreamingRestartStatus"]),1)
        ui=read("native-launcher/MainWindow.xaml.cs")
        # R213 retains exact-service readiness but also requires no pending
        # Apollo registration, restart or custom-file-only inspection.
        self.assertIn('RestartStreamingHostButton.IsEnabled=StreamingUiSafety.CanRestart(',ui)
        self.assertIn('check.CanRestart,!_streamingCustomReviewOnly.Contains(provider)',ui)
        self.assertIn('if(_streamingRestartBusy||_streamingRegistrationBusy)return;',ui)
        self.assertIn('StreamingHostRestart.Inspect(provider',ui)
        self.assertIn('StreamingRestartStatus.Text=',ui)

    def test_qa_isolated_and_real_version_newer(self):
        src=read("native-launcher/Services/StreamingHostRestart.cs")
        self.assertIn('LauncherRuntimeChannel.IsRp6PortableQa',src)
        self.assertIn('if (!OperatingSystem.IsWindows())',src)
        self.assertIn('return 8;',src)
        self.assertIn('<Version>0.3.15</Version>',read('native-launcher/WoWRetailLauncher.csproj'))
        self.assertIn('0.3.15-native-preview',read('native-launcher/Models/LauncherModels.cs'))

if __name__=="__main__":
    unittest.main()
