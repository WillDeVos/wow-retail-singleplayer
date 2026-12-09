"""R222 exact accepted metadata identity and positive original staging readiness."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def src(p):return (BASE/p).read_text(encoding="utf-8")
class R222ReleaseFeedCoherence(unittest.TestCase):
    def test_both_release_check_paths_use_shared_fail_closed_rebind(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        a=m.split("private bool AcceptReleaseMetadata(",1)[1].split("private bool IsCurrentReleaseSelection(",1)[0]
        self.assertLess(a.index("if(request!=_releaseCheckEpoch)return false;"),a.index("_releaseMetadataFresh=false;"))
        self.assertLess(a.index("_releaseMetadataFresh=false;"),a.index("ReleaseSelector.ItemsSource=releases;"))
        self.assertLess(a.index("AssetsList.SelectedIndex=-1;"),a.index("_releaseMetadataFresh=true;"))
        self.assertIn("if(!AcceptReleaseMetadata(request,releases))return;",m)
        self.assertIn("if(!AcceptReleaseMetadata(request,freshReleases))",m)
    def test_actual_download_rechecks_current_release_identity_and_context(self):
        m=src("native-launcher/MainWindow.xaml.cs")
        self.assertIn("_releases.Any(item=>ReferenceEquals(item,release))",m)
        self.assertIn("IsCurrentReleaseSelection(selectedRelease)",m)
        d=m.split("private async void DownloadAsset(",1)[1].split("private void OpenGitHubReleases",1)[0]
        self.assertLess(d.index("IsCurrentReleaseSelection(release)&&!_serverReleaseContext"),d.index("DownloadVerifiedAsync("))
        self.assertIn("Finish the current component transfer before refreshing releases.",m)
    def test_actual_wpf_positive_stage_and_feed_replacement_gates(self):
        p=src("native-launcher/Services/LauncherR211NativeUpdateCheckWpfProbe.cs")
        w=src(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        for marker in ("AcceptedFeedReplacesStaleComponentSelection","PositivePrivateStageReadinessRestored"):
            self.assertIn(marker,p)
            self.assertIn(marker,w)
        self.assertIn("SetSyntheticServerStageForQa(true,true)",p)
        self.assertIn("SetSyntheticServerStageForQa(true,false)",p)
        self.assertIn("VerifySyntheticComponentFeedReplacementForQa()",p)
        self.assertIn("tests.test_r222_release_feed_coherence",w)
        self.assertIn("Genuine built standard WPF in-place update",w)
        self.assertIn("Render nine TRUE original WPF synthetic",w)
        self.assertIn("Upload one independent original-WPF orphan-status",w)
if __name__=="__main__":unittest.main()
