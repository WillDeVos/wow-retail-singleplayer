"""Original source guardrails: side-by-side RP6 QA cannot touch v0.2.9 app config."""
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8")
class R188Rp6Qa(unittest.TestCase):
    def test_isolated_default_and_qa_paths(self):
        channel=read("native-launcher/Services/LauncherRuntimeChannel.cs")
        home=read("native-launcher/Services/LocalSettings.cs")
        self.assertIn('DataDirectoryName="WoW-Retail-Singleplayer-RP6-QA"',channel)
        self.assertIn('DataDirectoryName="WoW-Retail-Singleplayer"',channel)
        self.assertIn("LauncherRuntimeChannel.DataDirectoryName",home)
        self.assertNotIn('"WoW-Retail-Singleplayer");',home)
        self.assertIn("RP6_PORTABLE_QA",channel)
    def test_no_in_place_qa_overwrite(self):
        source=read("native-launcher/Services/SelfUpdater.cs")
        ui=read("native-launcher/MainWindow.xaml.cs")
        project=read("native-launcher/WoWRetailLauncher.csproj")
        self.assertIn("if(!LauncherRuntimeChannel.AllowInPlaceUpdate)",source)
        self.assertIn("if(!LauncherRuntimeChannel.AllowInPlaceUpdate)return 8;",source)
        self.assertIn("if(!LauncherRuntimeChannel.AllowInPlaceUpdate)",ui)
        self.assertIn("RP6 portable QA: updates disabled",ui)
        self.assertIn("'$(RP6PortableQa)' == 'true'",project)
        self.assertIn("RP6_PORTABLE_QA",project)
    def test_original_rp6_input_not_reimplemented(self):
        self.assertIn("LauncherR188WizardProbe.Run",
                      read("native-launcher/App.xaml.cs"))
        self.assertIn("--rp6-portable-channel-report",
                      read("native-launcher/App.xaml.cs"))
        self.assertIn("inPlaceSelfUpdateAllowed=LauncherRuntimeChannel.AllowInPlaceUpdate",
                      read("native-launcher/App.xaml.cs"))
        self.assertIn("1920x1080",read("native-launcher/Services/LauncherRuntimeChannel.cs"))
if __name__=="__main__":unittest.main()
