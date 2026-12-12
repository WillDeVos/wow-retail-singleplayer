import pathlib
import unittest
import xml.etree.ElementTree as ET

ROOT=pathlib.Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R190ApolloDetectionClarity(unittest.TestCase):
    def test_detected_provider_not_called_missing(self):
        src=read("native-launcher/Services/StreamingHostStatusText.cs")
        self.assertIn('"Missing" => state.Provider + " detected:', src)
        self.assertIn("NOT REGISTERED",src)
        self.assertIn('"NotFound" => state.Provider + " app list not found',src)
        self.assertIn('"Current" => state.Provider + " detected:',src)

    def test_settings_has_full_width_uac_registration(self):
        tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        matches=[e for e in tree.iter() if e.attrib.get("Name")=="RegisterStreamingButton"]
        self.assertEqual(len(matches),1)
        self.assertEqual(matches[0].attrib["HorizontalAlignment"],"Stretch")
        self.assertGreaterEqual(int(matches[0].attrib["MinHeight"]),44)
        self.assertEqual(matches[0].attrib["Click"],"RegisterStreamingEntry")
        self.assertNotIn("WrapPanel",matches[0].tag)
        providers=[e for e in tree.iter() if e.attrib.get("Name")=="StreamingProvider"]
        self.assertEqual(providers[0].attrib["SelectionChanged"],"StreamingProviderChanged")

    def test_readonly_detection_at_startup(self):
        code=read("native-launcher/MainWindow.xaml.cs")
        # R215 still scans both original defaults, but an RP6 selection
        # presents ONLY its own provider snapshot, never the other host.
        self.assertIn("StreamingHostDiscovery.ScanDefaults(programFiles,executable)",code)
        self.assertIn("foreach(var result in results)_streamingSnapshots[result.Provider]=result;",code)
        self.assertIn("PresentSelectedStreamingDiscoveryStatus();",code)
        self.assertIn("CheckStreamingEntries(this,new RoutedEventArgs());",code)
        self.assertIn("RegisterStreamingButton.Content=",code)
        startup=code.split("private async Task FirstLaunchAsync()",1)[1].split(
            "private async Task InspectAsync()",1)[0]
        self.assertNotIn("StreamingRegistration.StartElevated",startup)
        self.assertNotIn("StreamingRegistration.ApplyForCurrentProcess",startup)

    def test_version_newer_than_previous_release(self):
        self.assertIn("<Version>0.3.16</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn("0.3.16-native-preview",read("native-launcher/Models/LauncherModels.cs"))

if __name__=="__main__":
    unittest.main()
