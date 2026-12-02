"""Source policy gates for native Windows SSH password onboarding."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
SSH=(ROOT/'native-launcher/Services/SshFirstRun.cs').read_text()
REMOTE=(ROOT/'native-launcher/Services/RemoteServer.cs').read_text()
WINDOW=(ROOT/'native-launcher/MainWindow.xaml').read_text()
CODE=(ROOT/'native-launcher/MainWindow.xaml.cs').read_text()
SETTINGS=(ROOT/'native-launcher/Services/LocalSettings.cs').read_text()


class SshOnboardingPolicy(unittest.TestCase):
    def test_password_fallback_and_first_time_key_onboarding(self):
        for required in ('PasswordAuthenticationMethod','PrivateKeyAuthenticationMethod',
                         'InstallKeyAsync','PublicRsa','authorized_keys','FileMode.Append',
                         'FileAccess.Write','SetAccessRuleProtection(true,false)',
                         'FullControl','Pinned', 'ChangePermissions'):
            if required=='Pinned':
                self.assertIn('RemoteServer.Pin(sftp,target)',SSH)
            else:
                self.assertIn(required,SSH,required)
        self.assertIn('client.Connect()',SSH)
        self.assertIn('SyntheticKeySerializationCheck()',SSH)

    def test_no_trust_on_first_use_or_password_disclosure(self):
        self.assertIn('e.CanTrust=false',SSH)
        self.assertIn('RemoteServer.ValidateTarget(target,requirePinnedFingerprint:true)',SSH)
        self.assertIn('HostKeyReceived',SSH)
        self.assertIn('Fingerprin',SSH)
        self.assertIn('ServerLoginPassword.Clear()',CODE)
        self.assertIn('ServerSudoPassword.Clear()',CODE)
        self.assertNotIn('ServerLoginPassword.Password',SETTINGS)
        self.assertNotIn('ServerSudoPassword.Password',SETTINGS)
        self.assertNotIn('File.WriteAllText(newFile,pem)',SSH)
        self.assertNotIn('e.CanTrust=true',SSH)

    def test_sudo_password_stdin_only_allowlisted_services(self):
        for required in ('CreateInputStream','sudo -S -p','CryptographicOperations.ZeroMemory',
                         'SystemServiceAsync','wowrs-worldserver','wowrs-bnetserver',
                         'Pin(client,profile)'):
            self.assertIn(required,REMOTE)
        self.assertNotIn('sudo -S -p \'\' '+ 'sudoPassword',REMOTE)
        self.assertIn('UseSystemSudo.IsChecked==true',CODE)
        self.assertIn('ServerSudoPassword.Password',CODE)

    def test_ui_can_discover_untrusted_fingerprint_before_password_setup(self):
        for name in ('ReadHostFingerprint','ServerLoginPassword',
                     'ServerSudoPassword','UseSystemSudo'):
            self.assertIn(name,WINDOW)
            self.assertIn(name,CODE)
        self.assertIn('BootstrapSshKey',CODE)
        self.assertIn('WizardFirstUseConfirmed.IsChecked!=true',CODE)
        self.assertIn('string.Equals(pinned,WizardObservedFingerprint.Text',CODE)
        self.assertIn('SaveSettings();',CODE)

if __name__=='__main__':
    unittest.main()
