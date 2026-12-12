"""R242 selectable shared download cache and native protected updater wiring."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
MAIN=(BASE/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
XAML=(BASE/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
MODELS=(BASE/"native-launcher/Models/LauncherModels.cs").read_text(encoding="utf-8")
RELEASE=(BASE/"native-launcher/Services/ReleaseClient.cs").read_text(encoding="utf-8")
UPDATER=(BASE/"native-launcher/Services/SelfUpdater.cs").read_text(encoding="utf-8")
POLICY=(BASE/"native-launcher/Services/ClientCachePolicy.cs").read_text(encoding="utf-8")
class CacheContract(unittest.TestCase):
    def test_ui_and_persistence(self):
        for needle in ('CacheFolder','BrowseCacheFolder','ApplyCacheFolder','RestoreDefaultCache','CacheFolderStatus'):
            self.assertIn(needle,XAML)
        self.assertIn('CacheDirectory { get; set; } = "";',MODELS)
        self.assertIn('_settings.CacheDirectory=Path.GetDirectoryName(privateRoot)!;',MAIN)
        self.assertIn('LocalSettings.Save(_settings);',MAIN)
        self.assertNotIn('@"G:',POLICY)
        self.assertNotIn('@"G:',MAIN)
    def test_real_component_download_routing_and_default(self):
        self.assertIn('cacheDirectory:_settings.CacheDirectory',MAIN)
        self.assertIn('ClientCachePolicy.PreparePrivateRoot',RELEASE)
        self.assertIn('ClientCachePolicy.PackagePath',RELEASE)
        self.assertIn('Path.Combine(LocalSettings.Home,"packages",releaseTag,asset.Name)',RELEASE)
        self.assertIn('var useShared=!native',RELEASE)
    def test_native_updater_keeps_original_protection(self):
        self.assertIn('Inside(downloaded,Path.Combine(LocalSettings.Home,"packages"))',UPDATER)
        self.assertIn('SelfUpdater.Begin(downloaded,update.Asset.Sha256!)',MAIN)
        self.assertIn('SHA256.HashDataAsync(saved,ct)',RELEASE)
        self.assertIn('File.Move(temp,final)',RELEASE)
    def test_historical_transfer_owns_updater_interlock(self):
        historical=(BASE/"native-launcher/MainWindow.HistoricalCdn.cs").read_text(encoding="utf-8")
        self.assertIn("ComponentTransferBusy=>_componentDownloadBusy||_stagePackageBusy||_historicalMetadataBusy",MAIN)
        self.assertEqual(historical.count("if(_launcherUpdateBusy||ComponentTransferBusy||_copyCancellation!=null||_requiredBuildSearchBusy)return;"),2)
        self.assertEqual(historical.count("RefreshTransferControls();"),4)
        self.assertIn("SetSyntheticHistoricalTransferForQa(true)",(BASE/"native-launcher/Services/LauncherR211NativeUpdateCheckWpfProbe.cs").read_text(encoding="utf-8"))
    def test_protected_paths_and_no_implicit_cleanup(self):
        self.assertIn('protectedRoots',POLICY)
        self.assertIn('FileAttributes.ReparsePoint',POLICY)
        self.assertIn('DriveType.Fixed or DriveType.Removable',POLICY)
        self.assertIn('CapacityReserve',POLICY)
        self.assertNotIn('Directory.Delete(',POLICY)
if __name__=="__main__":
    unittest.main()
