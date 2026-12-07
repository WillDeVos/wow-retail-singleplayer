import pathlib
import unittest
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT / path).read_text(encoding="utf-8-sig")

class R189StreamingRegistrationTests(unittest.TestCase):
    def test_build_is_newer_native_preview(self):
        self.assertIn('<Version>0.3.12</Version>', read('native-launcher/WoWRetailLauncher.csproj'))
        self.assertIn('0.3.12-native-preview', read('native-launcher/Models/LauncherModels.cs'))

    def test_elevation_is_explicit_and_scoped(self):
        text = read('native-launcher/Services/StreamingRegistration.cs')
        self.assertIn('Verb = "runas"', text)
        self.assertIn('"--register-streaming-provider"', text)
        self.assertIn('Process.Start(start)', text)
        self.assertIn('LauncherRuntimeChannel.IsRp6PortableQa', text)
        self.assertNotIn('Kill()', text)
        self.assertNotIn('Stop-Service', text)

    def test_user_has_two_confirmations(self):
        source=read('native-launcher/MainWindow.xaml.cs')
        self.assertIn('private async void RegisterStreamingEntry(', source)
        self.assertIn('"Approve streaming registration"', source)
        self.assertIn('ConfirmApproval(', source)
        self.assertIn('StreamingRegistration.StartElevated(provider)', source)
        self.assertIn('await elevated.WaitForExitAsync()', source)
        self.assertIn('ex.NativeErrorCode==1223', source)

    def test_provider_changes_are_not_automatic(self):
        source=read('native-launcher/MainWindow.xaml.cs')
        self.assertIn('CheckStreamingEntries(this,new RoutedEventArgs());', source)
        startup=source[source.index('private async Task FirstLaunchAsync()'):
                       source.index('private async Task InspectAsync()')]
        self.assertNotIn('StartElevated',startup)
        self.assertNotIn('ApplyForCurrentProcess',startup)

    def test_exact_host_config_and_backup(self):
        text=read('native-launcher/Services/StreamingRegistration.cs')
        self.assertIn('"apps.json"',text)
        self.assertIn('File.Replace(staging, path, backup',text)
        self.assertIn('ReadBounded(path), original',text)
        self.assertIn('apps.Add(app)',text)
        self.assertIn('FileAttributes.ReparsePoint',text)
        self.assertIn('MaxBytes = 1024 * 1024',text)
        self.assertNotIn('File.Delete(path)',text)

    def test_wpf_button_is_real_and_apollo_default(self):
        root=ET.fromstring(read('native-launcher/MainWindow.xaml'))
        names={e.attrib.get('Name') for e in root.iter()}
        self.assertIn('RegisterStreamingButton',names)
        buttons=[e for e in root.iter() if e.attrib.get('Name')=='RegisterStreamingButton']
        self.assertEqual(buttons[0].attrib.get('Click'),'RegisterStreamingEntry')
        combos=[e for e in root.iter() if e.attrib.get('Name')=='StreamingProvider']
        self.assertEqual(len(combos),1)
        self.assertIn('IsSelected="True"',ET.tostring(combos[0],encoding='unicode'))

    def test_entry_handler_is_isolated(self):
        entry=read('native-launcher/App.xaml.cs')
        self.assertIn('e.Args[0]=="--register-streaming-provider"',entry)
        self.assertIn('e.Args.Length==2',entry)
        self.assertIn('StreamingRegistration.ApplyForCurrentProcess(e.Args[1])',entry)

if __name__ == '__main__':
    unittest.main()
