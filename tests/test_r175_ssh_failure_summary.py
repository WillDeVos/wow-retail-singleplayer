"""R175 SSH guidance integration: raw exception text must not reach UI error paths."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]


def section(source: str, start: str, end: str) -> str:
    first = source.index(start)
    last = source.index(end, first)
    return source[first:last]


class SshFailureGuidanceIntegration(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ROOT / "native-launcher" / "MainWindow.xaml.cs").read_text(encoding="utf-8")
        cls.console = (ROOT / "native-launcher" / "SshConsolePanel.xaml.cs").read_text(encoding="utf-8")

    def test_server_connection_and_inspection_errors_use_fixed_guidance(self):
        for body in (
            section(self.main, "private async void OpenSshConsole", "private void WizardBack"),
            section(self.main, "private async void ReadHostFingerprint", "private async void InspectExistingServer"),
            section(self.main, "private async Task InspectExistingServerAsync", "private void SkipServerInspection"),
            section(self.main, "private async void BootstrapSshKey", "private void BrowseSshKey"),
            section(self.main, "private async void TestRemote", "private async void UploadServerPackage"),
        ):
            with self.subTest(method=body[:55]):
                self.assertIn("SshFailureSummary.Describe(ex)", body)
                self.assertNotIn("ex.Message", body)

    def test_console_errors_do_not_echo_transport_exception_text(self):
        for body in (
            section(self.console, "private async Task ConnectAsync", "private void ReadLoop"),
            section(self.console, "private void ReadLoop", "private void Append"),
            section(self.console, "private async void ConsoleSend", "private void ConsoleInputKeyDown"),
            section(self.console, "private async void ConsoleInterrupt", "private void DisconnectConsole"),
        ):
            with self.subTest(method=body[:55]):
                self.assertIn("SshFailureSummary.Describe(ex)", body)
                self.assertNotIn("ex.Message", body)

    def test_test_doubles_are_synthetic_and_network_free(self):
        project = (ROOT / "tests" / "r175-ssh-error-summary" / "Program.cs").read_text(encoding="utf-8")
        self.assertIn("test doubles keep this project offline", project.lower())
        self.assertIn("network=false", project)
        self.assertIn("secrets_emitted=false", project)


if __name__ == "__main__":
    unittest.main()
