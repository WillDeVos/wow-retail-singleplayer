"""Public native WPF launcher source contract. Real PE execution is Actions-only."""
import ast
import re
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
try:
    import yaml
except ModuleNotFoundError:
    yaml=None

ROOT=Path(__file__).resolve().parents[1]
N=ROOT/"native-launcher"
UI=(N/"MainWindow.xaml").read_text(encoding="utf-8")
CODE=(N/"MainWindow.xaml.cs").read_text(encoding="utf-8")
# All first-party MainWindow partial class implementations can handle original XAML.
WPF_HANDLERS=CODE+"\n"+"\n".join(p.read_text(encoding="utf-8") for p in sorted(N.glob("MainWindow.*.cs")) if p.name != "MainWindow.xaml.cs")
BUILD=(ROOT/".github/workflows/native-launcher-windows.yml").read_text(encoding="utf-8")

class NativeLauncherSourceSafetyTests(unittest.TestCase):
    def test_native_dotnet10_self_contained_compiled_wpf_and_bundled_ssh(self):
        proj=(N/"WoWRetailLauncher.csproj").read_text(encoding="utf-8")
        for x in ('net10.0-windows','<UseWPF>true</UseWPF>','<SelfContained>true</SelfContained>',
                  '<PublishSingleFile>true</PublishSingleFile>','win-x64',
                  'SSH.NET" Version="2026.0.1"','<ApplicationManifest>app.manifest</ApplicationManifest>'):
            self.assertIn(x,proj)
        for word in ('taskschd','ScheduledTask','pyinstaller','Python.Runtime','Microsoft.PowerShell.SDK'):
            self.assertNotIn(word,proj)

    def test_all_wpf_xaml_controls_handlers_wellformed(self):
        for f in ('App.xaml','MainWindow.xaml','LauncherApprovalDialog.xaml'):
            ET.parse(N/f)
        handlers=set(re.findall(r'(?:Click|SelectionChanged)="([A-Za-z][A-Za-z0-9_]*)"',UI))
        for handler in handlers:
            self.assertRegex(WPF_HANDLERS,r'\b'+handler+r'\(object sender,\s*(?:RoutedEventArgs|SelectionChangedEventArgs)\s+e\)')
        for feature in ('Overview','My Client','Releases &amp; Updates','Servers',
                        'Backups &amp; Restore','Players','Settings &amp; Source'):
            self.assertIn(feature,UI)

    def test_no_external_runtime_scheduler_for_game_management(self):
        source="\n".join(x.read_text(encoding="utf-8") for x in N.rglob('*.cs'))
        for bad in ('Register-ScheduledTask','Start-ScheduledTask','schtasks.exe',
                    'PowerShell.Create(', 'pyinstaller','Process.Start("cmd.exe"'):
            self.assertNotIn(bad,source)
        self.assertIn('FileShare.None', (N/"Services/ClientManager.cs").read_text(encoding="utf-8"))

    def test_safe_first_launch_copy_and_versioned_immutable_preservation(self):
        s=(N/"Services/ClientManager.cs").read_text(encoding="utf-8")
        for marker in ('DiscoverOriginals','InspectOriginal','SuggestDestinations',
                       'CheckSpace','CapacityReserve','CopyAsync','SHA256',
                       'FullSha256Verified','FileShare.None','File.Move(partial,dest)',
                       'Original client updated','Never overwrite an existing client copy.'):
            self.assertIn(marker,s)
        self.assertIn('_copyCancellation.Cancel()',CODE)
        self.assertIn('SaveSettings()',CODE)
        self.assertIn('MainTabs.SelectedItem=ClientTab',CODE)

    def test_official_release_sha256_and_self_updater_rollback(self):
        s=(N/"Services/ReleaseClient.cs").read_text(encoding="utf-8")
        self.assertIn('api.github.com/repos/WillDeVos/wow-retail-singleplayer',s)
        self.assertIn('asset.Sha256',s)
        self.assertIn('HashAlgorithmName.SHA256',s)
        self.assertIn('github.com',s)
        u=(N/"Services/SelfUpdater.cs").read_text(encoding="utf-8")
        self.assertIn('--apply-native-update',u)
        self.assertIn('previous-',u)
        self.assertIn('File.Move(backup,dest)',u)
        self.assertIn('Process.Start',u)

    def test_ssh_host_fingerprint_pinned_no_remote_password_storage(self):
        s=(N/"Services/RemoteServer.cs").read_text(encoding="utf-8")
        for marker in ('HostKeyReceived','SHA256:','e.CanTrust=','PrivateKeyFile',
                       'SftpClient','UploadFile','Remote SFTP package checksum mismatch',
                       'systemctl --user','Get-Service','BackupLinuxDatabasesAsync'):
            self.assertIn(marker,s)
        settings=(N/"Models/LauncherModels.cs").read_text(encoding="utf-8")
        self.assertNotIn('public string ServerSshPassword',settings)
        self.assertNotIn('public string SoapPassword',settings)

    def test_server_backup_and_soap_private_loopback_only(self):
        s=(N/"Services/ServerBackups.cs").read_text(encoding="utf-8")
        for marker in ('ZipArchive','BackupAsync','RestoreToNewFolderAsync',
                       'SHA256','NEW empty destination','BACKUP-MANIFEST.json'):
            self.assertIn(marker,s)
        a=(N/"Services/PlayerAccounts.cs").read_text(encoding="utf-8")
        self.assertIn('http://127.0.0.1:',a)
        self.assertIn('ForwardedPortLocal',a)
        self.assertIn('account create',a)
        self.assertIn('account set password',a)

    def test_wpf_startup_selftest_runs_on_worker_without_dispatcher_deadlock(self):
        s=(N/'App.xaml.cs').read_text(encoding="utf-8")
        self.assertIn('Task.Run(SelfTest.RunAsync).GetAwaiter().GetResult()',s)
        self.assertNotIn('SelfTest.RunAsync().GetAwaiter().GetResult()',s)
        self.assertIn('REFUSE_HUNG_NATIVE_WPF_FROZEN_SELFTEST_90SEC_TIMEOUT',BUILD)

    def test_windows_free_runner_real_frozen_exe_compiled_and_executed(self):
        if yaml is not None:
            y=yaml.safe_load(BUILD)
            self.assertEqual(y['jobs']['source-built-windows']['runs-on'],'windows-2022')
        else:
            self.assertIn('runs-on: windows-2022',BUILD)
        self.assertIn('dotnet publish native-launcher/WoWRetailLauncher.csproj',BUILD)
        self.assertIn('NATIVE_FROZEN_RUNTIME_QA_FAILED',BUILD)
        self.assertIn('Actual',BUILD.replace('actual','Actual'))
        self.assertIn('NoScheduledTasks',BUILD)
        self.assertIn('retention-days: 7',BUILD)
        self.assertIn('publish-native-prerelease',BUILD)
        self.assertIn("github.actor == 'WillDeVos'",BUILD)
        self.assertNotIn('Blizzard World of Warcraft.exe',BUILD)

    def test_windows_test_harness_portability_is_regression_guarded(self):
        # Keep repository source reads deterministic on Windows' non-UTF-8 locale.
        test_files = (ROOT / "tests/test_native_launcher.py",
                      ROOT / "tests/test_worldserver_db_only.py")
        for path in test_files:
            tree = ast.parse(path.read_text(encoding="utf-8"))
            readers = [node for node in ast.walk(tree)
                       if isinstance(node, ast.Call)
                       and isinstance(node.func, ast.Attribute)
                       and node.func.attr == "read_text"]
            self.assertTrue(readers, str(path))
            for call in readers:
                encoding = next((kw.value for kw in call.keywords
                                 if kw.arg == "encoding"), None)
                self.assertIsInstance(encoding, ast.Constant, str(path))
                self.assertEqual(encoding.value.lower(), "utf-8", str(path))

        # Linux socket fixtures are POSIX text values, never Windows-normalized Paths.
        db_tree = ast.parse(test_files[1].read_text(encoding="utf-8"))
        socket_args = [
            node.args[6]
            for node in ast.walk(db_tree)
            if isinstance(node, ast.Call)
            and isinstance(node.func, ast.Attribute)
            and node.func.attr == "config_from_original"
            and len(node.args) >= 7
        ]
        self.assertTrue(socket_args)
        for arg in socket_args:
            self.assertIsInstance(arg, ast.Constant)
            self.assertIsInstance(arg.value, str)
            self.assertTrue(arg.value.startswith("/var/lib/mysql/"))

if __name__=="__main__":
    unittest.main()
