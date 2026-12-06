"""Read-only source integration tests for R168's safe launcher next step.

These supplement the .NET tests; they never start WoW, SSH or a server.
"""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
WINDOW = (ROOT / "native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
POLICY = (ROOT / "native-launcher/Services/SetupNextStepPolicy.cs").read_text(encoding="utf-8")


class R168ClientlessSetup(unittest.TestCase):
    def test_overview_button_and_navigation_share_policy(self):
        window = WINDOW[WINDOW.index("    private void RefreshSetupGuide()"):
                        WINDOW.index("    private async void RescanSetup(")]
        self.assertIn("var guidance=ResolveSetupNextAction();", window)
        self.assertIn("NextStepButton.Content=guidance.ButtonText;", window)
        self.assertIn("var next=ResolveSetupNextAction();", window)
        self.assertIn("next.Destination==SetupDestination.MyClient", window)
        self.assertNotIn("if (_selectedCopy?.FullSha256Verified!=true)", window)

    def test_ssh_identity_still_gates_inspection(self):
        action = WINDOW[WINDOW.index("    private void ContinueSetup("):
                        WINDOW.index("    private async void RescanSetup(")]
        self.assertIn("!HasConfiguredSshServer()", action)
        self.assertIn("!File.Exists(ServerKeyPath.Text.Trim())", action)
        self.assertIn("!_serverSessionVerified", action)
        self.assertIn("InspectExistingServerAsync()", action)

    def test_policy_does_not_depend_on_version_metadata(self):
        policy_sig = POLICY[POLICY.index("internal static SetupNextAction Resolve("):
                            POLICY.index("    {", POLICY.index("internal static SetupNextAction Resolve("))]
        for forbidden in ("clientBuild", "serverBuild", "71240", "70961",
                          "AuthSession", "CASC", "opcode"):
            self.assertNotIn(forbidden, policy_sig)
        self.assertIn("bool hasVerifiedClientCopy", policy_sig)
        self.assertIn("bool serverConfigured", policy_sig)
        self.assertIn("bool sshVerifiedThisSession", policy_sig)

    def test_server_only_progress_remains_possible(self):
        self.assertIn("if (!serverConfigured && !hasVerifiedClientCopy)", POLICY)
        self.assertIn("SetupDestination.Servers", POLICY)
        self.assertIn("Continue server preparation", POLICY)
        self.assertIn("Review server readiness", POLICY)

    def test_no_gameplay_claim_from_preparation(self):
        self.assertIn("Gameplay is not ready", POLICY)
        self.assertIn("upstream-supported client and server", POLICY)
        self.assertNotIn("Game is ready to play", POLICY)


if __name__ == "__main__":
    unittest.main()
