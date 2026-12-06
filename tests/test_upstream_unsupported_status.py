"""Launcher regression contracts for the upstream-owned compatibility boundary."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
MAIN = (ROOT / "native-launcher" / "MainWindow.xaml.cs").read_text(encoding="utf-8")
XAML = (ROOT / "native-launcher" / "MainWindow.xaml").read_text(encoding="utf-8")


def section(source: str, start: str, end: str) -> str:
    assert source.count(start) == 1, start
    return source.split(start, 1)[1].split(end, 1)[0]


class UpstreamUnsupportedStatus(unittest.TestCase):
    def test_overview_never_infers_support_from_build_number_equality(self):
        method = section(MAIN, "private void RefreshSetupGuide()", "private void ContinueSetup(")
        self.assertIn("client/server version unsupported", method)
        self.assertIn("A matching build number does not establish upstream support", method)
        self.assertNotIn("PinnedServerClientBuild;", method)
        self.assertNotIn("build number matches", method)

    def test_client_check_reports_unverified_upstream_support_without_auth_claims(self):
        method = section(MAIN, "private void CheckCompatibility(", "private async void CreateCopy(")
        self.assertIn("client/server version unsupported", method)
        self.assertIn("Upstream support is not verified", method)
        self.assertNotIn("authentication build", method.lower())
        self.assertNotIn("var matches=", method)

    def test_server_preparation_remains_available(self):
        self.assertIn('Name="NavServers"', XAML)
        self.assertIn('Click="ContinueSetup"', XAML)
        self.assertIn("Server preparation remains available", MAIN)
        self.assertIn("does not block safe server preparation or management", MAIN)

    def test_initial_overview_uses_the_same_plain_status(self):
        self.assertIn(
            'Text="client/server version unsupported. Server preparation remains available; '
            'gameplay requires upstream-supported versions."',
            XAML,
        )

    def test_xaml_remains_well_formed(self):
        ET.fromstring(XAML)


if __name__ == "__main__":
    unittest.main()
