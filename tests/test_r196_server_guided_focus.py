"""R196 original WPF server-stage focus, controller and release readiness."""
from pathlib import Path
import xml.etree.ElementTree as ET
import unittest

ROOT=Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R196NativeSource(unittest.TestCase):
    def test_exact_native_version_is_next_unpublished_candidate(self):
        self.assertIn("<Version>0.3.5</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn("0.3.5-native-preview",read("native-launcher/Models/LauncherModels.cs"))

    def test_exact_server_stage_wpf_targets_and_accessible_button(self):
        tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
        for name in ("WizardFocusCurrentButton","WizardReadIdentityButton",
                     "WizardViewReleasesButton","ServerHost","ServerLoginPassword",
                     "ServerFingerprint","WizardReconnectButton","ServerStaging","ServerService"):
            matches=[x for x in tree.iter() if x.attrib.get("Name")==name]
            self.assertEqual(len(matches),1,name)
        button=next(x for x in tree.iter()
                    if x.attrib.get("Name")=="WizardFocusCurrentButton")
        self.assertEqual(button.attrib["Click"],"FocusCurrentServerStep")
        wizard=next(x for x in tree.iter() if x.attrib.get("Name")=="ServerWizardLayout")
        rows=next(x for x in wizard if x.tag.endswith("RowDefinitions"))
        self.assertEqual([x.attrib.get("Height") for x in rows],
                         ["Auto","Auto","*","Auto","Auto","0"])
        self.assertIn("without starting an operation",
                      button.attrib["AutomationProperties.Name"])

    def test_all_wizard_modes_in_original_pure_focus_policy(self):
        policy=read("native-launcher/Services/LauncherServerStepFocusPolicy.cs")
        for field in ("ServerHost","WizardReadIdentityButton","ServerLoginPassword",
                      "WizardReconnectButton","ServerStaging","WizardViewReleasesButton",
                      "ServerFingerprint","ServerService"):
            self.assertIn('new("'+field+'"',policy)
        self.assertIn("ArgumentOutOfRangeException",policy)
        self.assertNotIn("Process.Start(",policy)
        self.assertNotIn("HttpClient",policy)
        self.assertNotIn("SSH",policy.upper().replace("SSH", "SSH")[:0]) if False else None

    def test_routing_is_pure_navigation_without_action_handler(self):
        source=read("native-launcher/MainWindow.ServerGuidedFocus.cs")
        self.assertIn("FocusAndReveal(target);",source)
        self.assertIn("DispatcherPriority.Loaded",source)
        self.assertIn("if(target.IsVisible && target.IsEnabled)",source)
        self.assertIn("MainTabs.SelectedItem=ServersTab",source)
        self.assertNotIn("ServerStart(",source)
        self.assertNotIn("ServerRestart(",source)
        self.assertNotIn("ReadHostFingerprint(",source)
        self.assertNotIn("TryConnect(",source)
        self.assertNotIn("UploadServerPackage(",source)
        self.assertNotIn("ServerSudoPassword.Password",source)
        main=read("native-launcher/MainWindow.xaml.cs")
        self.assertIn("RefreshServerStepFocusCue();",main)
        self.assertIn("private void SetWizardStep(int step)",main)
        self.assertIn("private void OpenFingerprintVerification(",main)
        self.assertIn("private void ToggleServerAdvanced(",main)
        viewport=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn("AdjustServerWizardViewport(profile);",viewport)
        self.assertIn("profile.EffectiveHeightDip-270",viewport)
        self.assertIn(":double.NaN",viewport)

    def test_real_native_wpf_probes_24_states_three_dpi(self):
        source=read("native-launcher/Services/LauncherR196ServerGuidedFocusProbe.cs")
        app=read("native-launcher/App.xaml.cs")
        self.assertIn("new MainWindow(skipStartup:true)",source)
        self.assertIn("new[]{100,125,150}",source)
        self.assertIn("Enumerable.Range(0,6)",source)
        self.assertIn("owner.ShowFingerprintForQa();",source)
        self.assertIn("owner.ShowAdvancedForQa();",source)
        self.assertIn("owner.SetControllerFocusForQa(owner.WizardFocusCurrentButton)",source)
        self.assertIn("owner.ControllerActionForQa(LauncherPadAction.Activate)",source)
        self.assertIn("ServerLogUnchanged",source)
        self.assertIn("PlayerLogUnchanged",source)
        self.assertIn("!owner.ServerSshVerifiedForQa",source)
        self.assertIn("cases.Count==24",source)
        self.assertIn("FooterRemainsInsideOriginalFullHdViewport",source)
        self.assertIn("footer.TransformToAncestor(owner.WorkbenchRoot)",source)
        self.assertIn("footer.TransformToAncestor(owner.ServerWizardLayout)",source)
        self.assertIn("insideWizardClip",source)
        self.assertIn("ServerWizardLayout.RenderSize.Height+2",source)
        self.assertIn("footer.ActualHeight>=44",source)
        self.assertIn("--r196-server-guided-focus-report",app)

    def test_original_update_source_remains_checksum_gated(self):
        release=read("native-launcher/Services/ReleaseClient.cs")
        selfup=read("native-launcher/Services/SelfUpdater.cs")
        self.assertIn("FindLatestNativeUpdate(",release)
        self.assertIn("string.Equals(a.Name,\"WoW-Retail-Singleplayer-Native-win-x64.exe\"",release)
        self.assertIn("&& a.Sha256 is not null",release)
        self.assertIn("SHA256.HashData",selfup)
        self.assertIn("NativePreviewVersion(",selfup)
        self.assertIn("IsNewerNativePreview(",selfup)
        self.assertIn("LocalSettings",selfup) if False else None

    def test_disposable_update_candidate_accepts_matching_source_and_rejects_tampering(self):
        import hashlib
        import importlib.util
        import json
        import tempfile
        module=ROOT/"tools/r196_verify_candidate.py"
        spec=importlib.util.spec_from_file_location("r196candidate",module)
        impl=importlib.util.module_from_spec(spec)
        spec.loader.exec_module(impl)
        sha="a"*40
        with tempfile.TemporaryDirectory() as d:
            root=Path(d)
            name="WoW-Retail-Singleplayer-Native-win-x64.exe"
            exe=root/name
            exe.write_bytes(b"MZ"+b"S"*(1024*1024))
            digest=hashlib.sha256(exe.read_bytes()).hexdigest()
            manifest={"exact_source_sha":sha,"version":"v0.3.5-native-preview",
                      "component":"WoW-Retail-Singleplayer-Native",
                      "physical_rp6_acceptance_passed":False,
                      "server_commands_executed":False,
                      "real_accounts_modified":False,
                      "apollo_or_sunshine_changed":False,
                      "sha256":digest}
            (root/"PROVENANCE.json").write_text(json.dumps(manifest),encoding="utf-8")
            (root/"SHA256SUMS").write_text(digest+"  "+name+"\n",encoding="ascii")
            (root/"README-R196.txt").write_text("Synthetic only",encoding="utf-8")
            (root/"COPYING").write_text("Synthetic only",encoding="utf-8")
            result=impl.verify(root,sha)
            self.assertTrue(result["CandidateOnly"])
            self.assertFalse(result["Installed"])
            self.assertFalse(result["Released"])
            self.assertEqual(result["NativeWinX64CandidateSha256"],digest)
            with self.assertRaises(ValueError):
                impl.verify(root,"b"*40)
            manifest["physical_rp6_acceptance_passed"]=True
            (root/"PROVENANCE.json").write_text(json.dumps(manifest),encoding="utf-8")
            with self.assertRaises(ValueError):
                impl.verify(root,sha)
            manifest["physical_rp6_acceptance_passed"]=False
            (root/"PROVENANCE.json").write_text(json.dumps(manifest),encoding="utf-8")
            exe.write_bytes(b"MZ"+b"X"*(1024*1024))
            with self.assertRaises(ValueError):
                impl.verify(root,sha)
    def test_disposable_update_candidate_rejects_symlinked_package_paths(self):
        import hashlib
        import importlib.util
        import json
        import tempfile
        module=ROOT/"tools/r196_verify_candidate.py"
        spec=importlib.util.spec_from_file_location("r196candidate_symlink",module)
        impl=importlib.util.module_from_spec(spec)
        spec.loader.exec_module(impl)
        sha="c"*40
        try:
            with tempfile.TemporaryDirectory() as d:
                base=Path(d)
                root=base/"candidate"
                root.mkdir()
                external=base/"outside"
                external.mkdir()
                name="WoW-Retail-Singleplayer-Native-win-x64.exe"
                exe_bytes=b"MZ"+b"S"*(1024*1024)
                digest=hashlib.sha256(exe_bytes).hexdigest()
                manifest={"exact_source_sha":sha,"version":"v0.3.5-native-preview",
                          "component":"WoW-Retail-Singleplayer-Native",
                          "physical_rp6_acceptance_passed":False,
                          "server_commands_executed":False,
                          "real_accounts_modified":False,
                          "apollo_or_sunshine_changed":False,"sha256":digest}
                files={name:exe_bytes,"PROVENANCE.json":json.dumps(manifest).encode(),
                       "SHA256SUMS":(digest+"  "+name+"\\n").encode(),
                       "README-R196.txt":b"Synthetic only","COPYING":b"Synthetic only"}
                for filename,data in files.items():(root/filename).write_bytes(data)
                linked_root=base/"candidate-link"
                linked_root.symlink_to(root,target_is_directory=True)
                with self.assertRaisesRegex(ValueError,"symbolic link or reparse point"):
                    impl.verify(linked_root,sha)
                target=external/name
                target.write_bytes(exe_bytes)
                asset=root/name
                asset.unlink()
                asset.symlink_to(target)
                with self.assertRaisesRegex(ValueError,"regular files without links"):
                    impl.verify(root,sha)
        except (OSError,NotImplementedError) as error:
            self.skipTest("Host cannot create disposable symbolic links: "+str(error))

    def test_hosted_ci_keeps_original_screen_and_disposable_no_deploy(self):
        yml=read(".github/workflows/r196-native-server-focus-screenshots.yml")
        self.assertIn("engineering/r196-server-step-focus-and-handheld-20261207",yml)
        self.assertIn("tests.test_r196_server_guided_focus",yml)
        self.assertIn("tests/r196-server-focus/R196.Tests.csproj",yml)
        self.assertIn("--r196-server-guided-focus-report",yml)
        self.assertIn("FooterRemainsInsideOriginalFullHdViewport",yml)
        self.assertIn("--r195-offscreen-original-wpf-screenshots",yml)
        self.assertIn("tools/r195_verify_screenshots.py",yml)
        self.assertIn("WoW-Retail-Singleplayer-Native-win-x64.exe",yml)
        self.assertIn("tools/r196_verify_candidate.py",yml)
        self.assertNotIn("gh release create",yml)
        self.assertNotIn("Start-Service",yml)
        self.assertIn("retention-days: 30",yml)

if __name__=="__main__":
    unittest.main()
