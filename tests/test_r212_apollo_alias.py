"""R212 original native WPF Apollo/Sunshine alias detection and cache safety."""
from pathlib import Path
import unittest

R=Path(__file__).resolve().parents[1]
def read(path):return (R/path).read_text(encoding="utf-8")

class R212ApolloAlias(unittest.TestCase):
    def test_one_exact_command_policy_for_discovery_and_registration(self):
        d=read("native-launcher/Services/StreamingHostDiscovery.cs")
        r=read("native-launcher/Services/StreamingRegistration.cs")
        self.assertIn("public static bool HasExactLauncherCommand",d)
        self.assertIn("alternatePathEntries",d)
        self.assertIn('"PathConflict"',d)
        self.assertIn("StreamingHostDiscovery.HasExactLauncherCommand(item, executable)",r)
        self.assertIn('if (pathElsewhere) return new("Ambiguous"',r)
        self.assertLess(r.index('if (pathElsewhere) return new("Ambiguous"'),
                        r.index('if (named == 1) return matching'))
        self.assertIn("File.Replace(staging, path, backup",r)

    def test_wpf_blocks_conflicting_or_custom_provider_buttons_and_busy_uac(self):
        src=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn("_streamingCustomReviewOnly.Add(provider)",src)
        self.assertIn("_streamingSnapshots.TryGetValue(provider,out var state)",src)
        # R213 replaces the permissive state-based UI gate with a stronger
        # shared policy: only an inspected readable Missing default may UAC.
        self.assertIn('RegisterStreamingButton.IsEnabled=StreamingUiSafety.CanRegister(',src)
        policy=read("native-launcher/Services/StreamingUiSafety.cs")
        self.assertIn('defaultState=="Missing"',policy)
        self.assertIn('&& !registrationBusy && !restartBusy',policy)
        self.assertIn('if(_streamingRegistrationBusy||_streamingRestartBusy)return;',src)
        self.assertIn('_streamingRegistrationBusy=true;',src)
        self.assertIn('_streamingRegistrationBusy=false;',src)
        self.assertIn('RefreshStreamingRegistrationAvailability();',src)
        status=read("native-launcher/Services/StreamingHostStatusText.cs")
        self.assertIn('"PathConflict" => state.Provider',status)
        ready=read("native-launcher/Services/StreamingEntryReadiness.cs")
        self.assertIn('"PathConflict" =>',ready)
        self.assertIn('new(snapshot.Provider,"Ambiguous"',ready)
        self.assertIn("Do not create a duplicate",status)

    def test_native_hosted_three_dpi_provider_fixture_and_cache_size(self):
        app=read("native-launcher/App.xaml.cs")
        probe=read("native-launcher/Services/LauncherR212ApolloAliasWpfProbe.cs")
        wf=read(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        client=read("native-launcher/Services/ReleaseClient.cs")
        self.assertIn("foreach(var dpi in new[]{100,125,150})",probe)
        self.assertIn("new MainWindow(skipStartup:true)",probe)
        self.assertIn("StreamingHostDiscovery.ReadAppList",probe)
        self.assertIn("StreamingRegistration.ReviewJson",probe)
        self.assertIn("PresentSyntheticStreamingReviewForQa",probe)
        self.assertIn("SetSyntheticStreamingRegistrationBusyForQa(true)",probe)
        self.assertNotIn("ApplyForCurrentProcess(",probe)
        self.assertNotIn("StartElevated(",probe)
        self.assertIn("--r212-apollo-alias-rp6-report",app)
        self.assertIn("--r212-apollo-alias-rp6-report",wf)
        self.assertIn("tests.test_r212_apollo_alias",wf)
        self.assertIn("CachedAssetMatchesMetadata(saved.Length,asset.Size)",client)
        self.assertNotIn("gh release create",wf)

if __name__=="__main__":unittest.main()
