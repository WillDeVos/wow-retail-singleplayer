"""R213 original RP6 Apollo/Sunshine action interlock and update feed epoch."""
from pathlib import Path
import unittest
BASE=Path(__file__).resolve().parents[1]
def source(p):return (BASE/p).read_text(encoding="utf-8")
class R213OriginalStreamingInterlock(unittest.TestCase):
    def test_only_readable_missing_default_can_register(self):
        ui=source("native-launcher/Services/StreamingUiSafety.cs")
        self.assertIn('defaultState=="Missing"',ui)
        self.assertIn('&& !registrationBusy && !restartBusy',ui)
        self.assertIn('&& exactServiceReady',ui)
        main=source("native-launcher/MainWindow.xaml.cs")
        self.assertIn('RegisterStreamingButton.IsEnabled=StreamingUiSafety.CanRegister(',main)
        self.assertIn('RestartStreamingHostButton.IsEnabled=StreamingUiSafety.CanRestart(',main)
        self.assertIn('if(_streamingRegistrationBusy||_streamingRestartBusy)return;',main)
        self.assertIn('if(_streamingRestartBusy||_streamingRegistrationBusy)return;',main)
        self.assertIn('_streamingCustomReviewOnly.Contains(provider)',main)
    def test_uac_completion_and_latest_feed_not_discarded(self):
        main=source("native-launcher/MainWindow.xaml.cs")
        # R215 preserves UAC outcome per originating provider, not a global
        # text box which could display Apollo completion under Sunshine.
        self.assertIn('_streamingRegistrationOutcomes[provider]=message;',main)
        self.assertIn('RecordStreamingRegistrationOutcome(provider,',main)
        self.assertIn('PresentSelectedStreamingDiscoveryStatus();',main)
        self.assertIn('private long _releaseCheckEpoch;',main)
        self.assertIn('if(request!=_releaseCheckEpoch)return false;',main)
        self.assertIn('if(!AcceptReleaseMetadata(request,releases))return;',main)
        self.assertIn('if(request!=_releaseCheckEpoch)return;',main)
        self.assertIn('if(!AcceptReleaseMetadata(request,freshReleases))',main)
        self.assertIn('VerifySyntheticReleaseOrderForQa()',main)
        self.assertIn('RefreshStreamingRestartAvailability();',main)
    def test_exact_native_hosted_three_dpi_and_preserved_gates(self):
        app=source("native-launcher/App.xaml.cs")
        probe=source("native-launcher/Services/LauncherR213StreamingInterlockWpfProbe.cs")
        workflow=source(".github/workflows/r209-native-standard-self-update-fullhd.yml")
        self.assertIn('foreach(var dpi in new[]{100,125,150})',probe)
        self.assertIn('new MainWindow(skipStartup:true)',probe)
        self.assertIn('VerifySyntheticReleaseOrderForQa()',probe)
        self.assertIn('SetSyntheticStreamingRegistrationBusyForQa(true)',probe)
        self.assertIn('SetSyntheticStreamingRestartBusyForQa(true)',probe)
        self.assertNotIn('StartElevated(',probe)
        self.assertNotIn('ApplyForCurrentProcess(',probe)
        self.assertIn('--r213-streaming-update-epoch-wpf-report',app)
        self.assertIn('--r213-streaming-update-epoch-wpf-report',workflow)
        self.assertIn('tests.test_r213_streaming_interlock',workflow)
        self.assertIn('R212 real standard WPF',workflow)
        self.assertIn('Genuine built standard WPF in-place update',workflow)
        self.assertIn('Render nine TRUE original WPF synthetic',workflow)
if __name__=="__main__":unittest.main()
