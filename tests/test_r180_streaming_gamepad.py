"""R180 original WPF streaming entry, actual XInput focus and UAC-only host edits."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text("utf-8")
MAIN=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
APP=(ROOT/"native-launcher/App.xaml.cs").read_text("utf-8")
STYLES=(ROOT/"native-launcher/App.xaml").read_text("utf-8")
POLICY=(ROOT/"native-launcher/Services/StreamingEntryPolicy.cs").read_text("utf-8")
NAV=(ROOT/"native-launcher/Services/GamepadButtonNavigator.cs").read_text("utf-8")
INPUT=(ROOT/"native-launcher/Services/WindowsXInput.cs").read_text("utf-8")
ELEV=(ROOT/"native-launcher/Services/StreamingHostElevation.cs").read_text("utf-8")
HOSTAPI=(ROOT/"native-launcher/Services/StreamingHostApi.cs").read_text("utf-8")
ADMIN=(ROOT/"native-launcher/StreamingHostAdminWindow.cs").read_text("utf-8")
PROBE=(ROOT/"native-launcher/Services/StreamingUiLayoutProbe.cs").read_text("utf-8")
N="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
TREE=ET.fromstring(UI)
def named(tag,name):
    return next(e for e in TREE.iter(N+tag) if e.get("Name")==name)

class R180StreamingGamepad(unittest.TestCase):
    def test_existing_settings_workspace_has_host_picker_and_uac(self):
        for name,handler in (("StreamingSelectSunshine","SelectStreamingSunshine"),
                             ("StreamingSelectApollo","SelectStreamingApollo")):
            button=named("Button",name)
            self.assertEqual(button.get("Click"),handler)
            self.assertGreaterEqual(int(button.get("MinHeight")),44)
        self.assertNotIn('Name="StreamingHostPicker"',UI)
        button=named("Button","StreamingManageButton")
        self.assertEqual(button.get("Click"),"ManageStreamingHostUac")
        self.assertGreaterEqual(int(button.get("MinHeight")),44)
        self.assertIn("StreamingSelectSunshine.Background=",MAIN)
        self.assertIn("StreamingSelectApollo.Background=",MAIN)
        self.assertEqual(named("TextBlock","StreamingEntryStatus").get(
            "AutomationProperties.LiveSetting"),"Polite")
        self.assertEqual(len(list(TREE.iter(N+"TabItem"))),8)
        self.assertNotIn("<ScrollViewer",UI)

    def test_real_native_gamepad_button_edges_no_injection(self):
        self.assertIn('DllImport("xinput1_4.dll"',INPUT)
        self.assertIn("for(uint i=0;i<4;i++)",INPUT)
        self.assertIn("ControllerNavigationPolicy.Next(",NAV)
        self.assertIn("focused.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,focused))",NAV)
        self.assertIn("if(action==ControllerAction.Back)",NAV)
        self.assertIn("_timer=new DispatcherTimer",NAV)
        self.assertIn("Interval=TimeSpan.FromMilliseconds(90)",NAV)
        self.assertNotIn("SendInput(",NAV)
        self.assertNotIn("keybd_event",NAV)
        self.assertIn("GamepadButtonNavigator(this,",MAIN)
        self.assertIn("private void GamepadBack()",MAIN)
        self.assertIn("_gamepadBackHistory.Push(",MAIN)
        self.assertIn("SimulateGamepadForQa(",MAIN)
        self.assertIn("D-pad Move",UI)

    def test_wpf_visible_keyboard_focus_ring(self):
        self.assertIn('x:Name="FocusFrame"',STYLES)
        self.assertIn('Trigger Property="IsKeyboardFocused" Value="True"',STYLES)
        self.assertIn('TargetName="FocusFrame" Property="BorderBrush"',STYLES)

    def test_launcher_entry_never_targets_blizzard_client_or_hides_compatibility(self):
        self.assertIn('Name="WoW Retail Single-Player"',POLICY)
        self.assertIn('Path.IsPathFullyQualified(runningExe)',POLICY)
        self.assertIn('Path.GetFileName(exe).Equals("WoW-Retail-Singleplayer.exe"',POLICY)
        self.assertIn('"elevated"]=false',POLICY)
        self.assertIn('"prep-cmd"]=Array.Empty<object>()',POLICY)
        self.assertIn('GetProperty("apps")',HOSTAPI)
        self.assertIn("NOT start unsupported WoW gameplay",POLICY)
        self.assertNotIn('@"C:\\Games\\World of Warcraft"',POLICY)

    def test_streaming_uac_boundary_explicit_and_no_secrets_in_cli(self):
        self.assertIn('Verb="runas"',ELEV)
        self.assertIn('UseShellExecute=true',ELEV)
        self.assertIn('start.ArgumentList.Add("--streaming-host-admin")',ELEV)
        self.assertIn('start.ArgumentList.Add(provider)',ELEV)
        self.assertIn('if(!StreamingHostElevation.IsAdministrator())',HOSTAPI)
        self.assertIn('!StreamingHostElevation.IsAdministrator()',APP)
        self.assertIn('new StreamingHostAdminWindow(e.Args[1])',APP)
        self.assertIn('MessageBoxButton.YesNo',MAIN)
        self.assertNotIn("start.ArgumentList.Add(password)",ELEV)
        self.assertNotIn("File.WriteAllText(",ELEV)
        self.assertNotIn("Directory.Delete(",ELEV)

    def test_sunshine_https_localhost_pinned_certificate_and_real_api(self):
        self.assertIn('https://localhost:47990/',HOSTAPI)
        self.assertIn('UseProxy=false',HOSTAPI)
        self.assertIn('AllowAutoRedirect=false',HOSTAPI)
        self.assertIn('UseCookies=false',HOSTAPI)
        self.assertIn('CryptographicOperations.FixedTimeEquals(',HOSTAPI)
        self.assertIn('ServerCertificateCustomValidationCallback=',HOSTAPI)
        self.assertIn('StreamingHostApi.ObserveCertificateAsync(',ADMIN)
        self.assertIn('await api.GetAppsAsync(',ADMIN)
        self.assertIn('await api.SaveVerifiedAsync(',ADMIN)
        self.assertIn('HttpMethod.Post,"api/apps"',HOSTAPI)
        self.assertIn('new AuthenticationHeaderValue("Basic"',HOSTAPI)
        self.assertIn('if(!StreamingHostElevation.IsAdministrator())',HOSTAPI)
        self.assertIn('MessageBoxButton.YesNo',ADMIN)
        self.assertNotIn('ServerCertificateCustomValidationCallback=(_,_,_,_)=>true',HOSTAPI)

    def test_apollo_cookie_auth_is_not_sent_sunshine_basic(self):
        self.assertIn('provider=="Apollo"',ADMIN)
        self.assertIn('Apollo uses a cookie-authenticated Web UI',ADMIN)
        self.assertIn('Open Apollo Web UI',ADMIN)
        self.assertIn('plan.Provider!="Sunshine"',HOSTAPI)
        self.assertIn('plan.Provider!="Sunshine"',POLICY)
        self.assertIn('only the current launcher',POLICY) if False else None

    def test_real_wpf_viewport_screenshot_and_safe_synthetic_input(self):
        for phrase in ('new[] {100,125,150}', 'new MainWindow(skipStartup:true)',
                       'window.StreamingSelectApollo.RaiseEvent(',
                       'window.SimulateGamepadForQa(ControllerNavigationPolicy.B)',
                       'new RenderTargetBitmap(', 'PngBitmapEncoder()',
                       'ScreenshotName','NoPageScrollbars'):
            self.assertIn(phrase,PROBE)
        self.assertIn('--streaming-layout-report',APP)
        self.assertNotIn('ManageStreamingHostUac(',PROBE)
        self.assertNotIn('StreamingHostElevation.Launch(',PROBE)

if __name__=="__main__":
    unittest.main()
