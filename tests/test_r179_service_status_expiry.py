"""R179: keep the visible service-control state in sync with its two-minute expiry."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
MAIN=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
POLICY=(ROOT/"native-launcher/Services/ServerServiceActionPolicy.cs").read_text(encoding="utf-8")
PROBE=(ROOT/"native-launcher/Services/ServerServiceControlsLayoutProbe.cs").read_text(encoding="utf-8")
APP=(ROOT/"native-launcher/App.xaml.cs").read_text(encoding="utf-8")
NATIVE=(ROOT/"tests/r178-service-controls/Program.cs").read_text(encoding="utf-8")

class R179ServiceStatusExpiry(unittest.TestCase):
    def test_expiry_timer_refreshes_and_stops_cleanly(self):
        self.assertIn("using System.Windows.Threading;",MAIN)
        self.assertIn("DispatcherTimer _serviceStatusExpiryTimer",MAIN)
        self.assertIn("TimeSpan.FromSeconds(5)",MAIN)
        self.assertIn("_serviceStatusExpiryTimer.Tick",MAIN)
        self.assertIn("_serviceStatusExpiryTimer.Stop();",MAIN)
        self.assertIn("if(skipStartup) return;",MAIN)
        self.assertIn("_serviceStatusExpiryTimer.Start();",MAIN)
        self.assertIn("RefreshServiceActionReadiness();",MAIN)
        self.assertIn("ServerServiceActionPolicy.StatusLifetime",MAIN)

    def test_every_observation_change_controls_expiry_tracking(self):
        self.assertIn("private void SetServiceObservation(ServiceObservation? observation)",MAIN)
        self.assertIn("if(observation is null) _serviceStatusExpiryTimer.Stop();",MAIN)
        self.assertIn("else _serviceStatusExpiryTimer.Start();",MAIN)
        self.assertIn("SetServiceObservation(null); // Never reuse state after an operation starts.",MAIN)
        self.assertIn("SetServiceObservation(null);\n            var failure=",MAIN)
        self.assertIn("checkedAtUtc??DateTimeOffset.UtcNow",MAIN)

    def test_expired_status_remains_read_only_and_explains_refresh(self):
        self.assertIn("StatusLifetime = TimeSpan.FromMinutes(2)",POLICY)
        self.assertIn("now-lastRead.Value.CheckedAtUtc>StatusLifetime",POLICY)
        self.assertIn('"Status expired"',POLICY)
        self.assertIn("Select Check status again; service actions are disabled.",POLICY)
        self.assertIn("!plan.CanStart",NATIVE)
        self.assertIn("expired snapshot keeps read-only refresh",NATIVE)
        self.assertIn("expired snapshot gives an explicit refresh next step",NATIVE)

    def test_actual_wpf_probe_drives_time_forward_without_remote_calls(self):
        self.assertIn("RefreshServiceActionReadinessForQa(",PROBE)
        self.assertIn("checkedAt.Add(ServerServiceActionPolicy.StatusLifetime).AddSeconds(1)",PROBE)
        self.assertIn("bool ExpiredStatusBlocks",PROBE)
        self.assertIn("x.ExpiredStatusBlocks",PROBE)
        self.assertIn("--service-controls-layout-report",APP)
        self.assertIn("SyntheticOnly",PROBE)
        self.assertIn("no remote",PROBE.lower())

if __name__=="__main__":
    unittest.main()
