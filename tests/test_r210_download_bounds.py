"""R210: native updater may not fill storage on an oversized asset stream."""
import pathlib
import unittest

ROOT=pathlib.Path(__file__).resolve().parents[1]
def source(p): return (ROOT/p).read_text(encoding="utf-8")

class BoundedNativeUpdate(unittest.TestCase):
    def test_native_asset_size_is_checked_before_offer_and_download(self):
        client=source("native-launcher/Services/ReleaseClient.cs")
        self.assertIn("MaxNativeLauncherAssetBytes = 512L * 1024 * 1024",client)
        self.assertIn("!IsReasonableNativeLauncherSize(asset.Size)",client)
        self.assertIn("Native launcher release size is outside the safe update bounds.",client)

    def test_stream_checks_byte_limit_before_disk_write_and_eof(self):
        client=source("native-launcher/Services/ReleaseClient.cs")
        guard="if(asset.Size>0 && !FitsDeclaredDownloadSize(total,count,asset.Size))"
        self.assertIn(guard,client)
        self.assertLess(client.index(guard),client.index("await local.WriteAsync(buffer.AsMemory(0,count),ct);"))
        self.assertIn("Content-Length disagrees",client)
        self.assertIn("nextBytes <= expectedBytes-alreadyWritten",client)
        self.assertIn('if (File.Exists(temp)) File.Delete(temp);',client)

    def test_actual_compiled_win10_wpf_probe_rejects_bad_size_and_overflow(self):
        probe=source("native-launcher/Services/LauncherR209RealInPlaceUpgradeProbe.cs")
        workflow=source(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn("ReleaseClient.MaxNativeLauncherAssetBytes+1",probe)
        self.assertIn("long.MaxValue-1,4,long.MaxValue",probe)
        self.assertIn("sizesRefused",probe)
        self.assertIn("!$r.SizeAndStreamingBoundsRefused",workflow)
        self.assertIn("tests.test_r210_download_bounds",workflow)
        self.assertIn("r210-bounded-native-updater-20261207",workflow)
        self.assertNotIn("gh release create",workflow)

if __name__=="__main__": unittest.main()
