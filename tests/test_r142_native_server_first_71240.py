"""R142 source-level regression contracts for the real native 71240 server-first wizard.

The native binary runs C# synthetic cases in --self-test. This module makes
its safety wiring visible to regular portable source CI without game files.
"""
from pathlib import Path
import re
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
N = ROOT / "native-launcher"
GATE = (N / "Services" / "RetailCompatibilityGate.cs").read_text(encoding="utf-8")
NATIVE_QA = (N / "Services" / "RetailCompatibilitySelfTest.cs").read_text(encoding="utf-8")
MAIN = (N / "MainWindow.xaml.cs").read_text(encoding="utf-8")
SELF = (N / "Services" / "SelfTest.cs").read_text(encoding="utf-8")
MODELS = (N / "Models" / "LauncherModels.cs").read_text(encoding="utf-8")
XAML = (N / "MainWindow.xaml").read_text(encoding="utf-8")


def section(start: str, end: str) -> str:
    assert MAIN.count(start) == 1, start
    return MAIN.split(start, 1)[1].split(end, 1)[0]


class R142NativeServerFirst(unittest.TestCase):
    def test_exact_target_not_mutated_pinned_upstream(self):
        self.assertIn('OriginalTargetClient = "12.1.7.71240"', GATE)
        self.assertIn('PinnedServerClientBuild = "12.1.5.70961"', MODELS)
        self.assertNotIn('PinnedServerClientBuild = "12.1.7.71240"', MODELS)

    def test_verification_does_not_imply_playability(self):
        self.assertIn('return new Assessment(copy, next, true, exactTarget, false,', GATE)
        self.assertIn('NOT VERIFIED. Gameplay is blocked', GATE)
        self.assertNotIn('GameplayVerified = true', GATE)

    def test_shares_copy_receipt_shahash_not_bare_version(self):
        self.assertIn('selected?.FullSha256Verified == true', GATE)
        self.assertIn('shaVerified && string.Equals(', GATE)
        self.assertIn('StringComparison.Ordinal', GATE)

    def test_server_setup_is_first_without_copy(self):
        self.assertIn('if (!serverConfigured)', GATE)
        self.assertIn('next = NextAction.SetupServer;', GATE)
        self.assertIn('ServerPreparationAllowed', GATE)
        self.assertIn('true, exactTarget, false,', GATE)

    def test_ssh_fresh_verification_separate_from_preparation(self):
        self.assertIn('else if (!sshVerifiedThisSession)', GATE)
        self.assertIn('NextAction.VerifyServerConnection', GATE)
        self.assertIn('else if (!serverPreparationReviewed)', GATE)

    def test_missing_and_wrong_original_version_states(self):
        for marker in ('CopyStatus.Missing', 'CopyStatus.Unverified',
                       'CopyStatus.TargetVerified', 'CopyStatus.DifferentVerifiedBuild'):
            self.assertIn(marker, GATE)
        self.assertIn('NOT the original target 12.1.7.71240', GATE)

    def test_source_pure_no_real_device_io_or_mutation(self):
        for forbidden in ('File.', 'Directory.', 'Process.', 'SshClient',
                          'HttpClient', 'SqlConnection', 'FileStream',
                          'Environment.GetEnvironmentVariable', 'Process.Start('):
            self.assertNotIn(forbidden, GATE)
        for forbidden in ('F:\\', 'C:\\', 'wow-dell', 'ClientKey', 'build_auth_key'):
            self.assertNotIn(forbidden, GATE)

    def test_overview_consumes_actual_gate(self):
        body = section('private void RefreshSetupGuide()',
                       'private void ContinueSetup(')
        self.assertIn('var result=CurrentCompatibility();', body)
        self.assertIn('NextStepTitle.Text=result.NextTitle;', body)
        self.assertIn('NextStepExplanation.Text=result.NextExplanation;', body)
        self.assertIn('NextStepButton.Content=result.NextButton;', body)
        self.assertNotIn('var compatible=', body)

    def test_current_compatibility_reads_only_selected_receipt_and_ui_state(self):
        body = section('private RetailCompatibilityGate.Assessment CurrentCompatibility()',
                       'private void RefreshSetupGuide()')
        for required in ('RetailCompatibilityGate.Assess(_selectedCopy,configured,',
                         '_serverSessionVerified,_serverSetupReviewed',
                         'ServerFingerprint.Text.StartsWith("SHA256:",StringComparison.Ordinal)'):
            self.assertIn(required, body)

    def test_next_button_does_not_force_copy_before_server_tab(self):
        body = section('private void ContinueSetup(', 'private async void RescanSetup(')
        self.assertIn('var result=CurrentCompatibility();', body)
        self.assertIn('result.Next==RetailCompatibilityGate.NextAction.SelectClient', body)
        self.assertIn('MainTabs.SelectedItem=ServersTab;', body)
        self.assertNotIn('_selectedCopy?.FullSha256Verified!=true', body)
        self.assertNotIn('MainTabs.SelectedItem=ClientTab;\n        else if', body)

    def test_older_baseline_match_is_never_called_compatible(self):
        body = section('private void CheckCompatibility(', 'private async void CreateCopy(')
        self.assertIn('var assessment=CurrentCompatibility();', body)
        self.assertIn('CompatibilityNote.Text=assessment.CompatibilitySummary;', body)
        self.assertNotIn('_selectedCopy.Version==LauncherConstants.PinnedServerClientBuild', body)

    def test_server_wizard_final_step_uses_live_assessment(self):
        body = section('private void UpdateWizardOutcome()', 'private void SetWizardStep(')
        self.assertIn('var assessment=CurrentCompatibility();', body)
        self.assertIn('ServerCompatibilityNotice.Text=assessment.CompatibilitySummary;', body)
        self.assertIn('WizardReadyNext.Text=assessment.TargetCopyVerified', body)
        self.assertNotIn('is not a verified match for TrinityCore', body)

    def test_14plus_synthetic_native_cases(self):
        self.assertIn('var checkedCases=0;', NATIVE_QA)
        self.assertGreaterEqual(NATIVE_QA.count('Require('), 19)  # helper + 18 actual cases
        self.assertIn('12.1.7.71240', NATIVE_QA)
        self.assertIn('12.1.5.70961', NATIVE_QA)
        self.assertIn('12.1.7.71263', NATIVE_QA)
        self.assertIn('12.1.7.71240 ', NATIVE_QA)

    def test_frozen_native_selftest_executes_cases(self):
        self.assertIn('RetailCompatibilitySelfTest.Run();', SELF)
        self.assertIn('CompatibilityCasesChecked=0', SELF)
        self.assertIn('compatibilityCases<18', SELF)
        self.assertIn('verified.VerifiedFiles,null,compatibilityCases', SELF)

    def test_four_compatibility_labels_wrap_without_horizontal_overflow(self):
        root = ET.fromstring(XAML)
        controls = {c.attrib.get('Name'): c for c in root.iter() if c.attrib.get('Name')}
        for name in ('SetupClientStatus','SetupServerStatus','SetupCompatibilityStatus','CompatibilityNote'):
            self.assertEqual(controls[name].attrib.get('TextWrapping'), 'Wrap')

    def test_ssh_pinning_remains_mandatory(self):
        self.assertIn('File.Exists(ServerKeyPath.Text.Trim())', MAIN)
        self.assertIn('_serverSessionVerified', MAIN)
        self.assertIn('ServerFingerprint.Text.StartsWith("SHA256:"', MAIN)

    def test_no_new_client_launch_or_password_bypass(self):
        for prohibited in ('Process.Start("Wow.exe")', 'LaunchRetailWow(',
                           'disableAuth', 'AllowUnverifiedLogin', 'SpoofRealmBuild'):
            self.assertNotIn(prohibited, GATE + NATIVE_QA)

    def test_gameplay_blockers_remain_explicit(self):
        for phrase in ('auth key', 'packet opcodes', 'Worldserver session', 'MariaDB runtime'):
            self.assertIn(phrase, GATE)


if __name__ == '__main__':
    unittest.main()