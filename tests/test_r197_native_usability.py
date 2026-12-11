"""R197 original native WPF first-viewport and disposable updater regressions."""
from pathlib import Path
import tempfile
import importlib.util
import xml.etree.ElementTree as ET
import hashlib
import json
import unittest

ROOT=Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT/path).read_text(encoding="utf-8-sig")

class R197OriginalNativeUsability(unittest.TestCase):
    def test_exact_unreleased_native_036_version(self):
        self.assertIn("<Version>0.3.15</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
        self.assertIn("0.3.15-native-preview",read("native-launcher/Models/LauncherModels.cs"))

    def test_original_first_server_address_is_first_editable_field(self):
        xaml=read("native-launcher/MainWindow.xaml")
        self.assertLess(xaml.index('Name="ServerHost"'),xaml.index('Name="ServerPlatform"'))
        self.assertEqual(xaml.count('Name="ServerHost"'),1)
        self.assertEqual(xaml.count('Name="ServerPlatform"'),1)
        tree=ET.fromstring(xaml)
        self.assertEqual(sum(1 for e in tree.iter()
                             if e.attrib.get("Name")=="ServerWizardLayout"),1)

    def test_compact_hint_preserves_full_soap_safety_and_password_rules(self):
        xaml=read("native-launcher/MainWindow.xaml")
        doc=ET.fromstring(xaml)
        for name in ("PlayerCompactSafetyHint","PlayerAccountHint",
                     "SoapUsername","SoapPassword","PlayerUsername","PlayerPassword"):
            self.assertEqual(sum(1 for e in doc.iter()
                                 if e.attrib.get("Name")==name),1)
        note=next(e for e in doc.iter()
                  if e.attrib.get("Name")=="PlayerCompactSafetyHint")
        self.assertEqual(note.attrib["Visibility"],"Collapsed")
        for token in ("127.0.0.1:7878","verified SSH","Passwords are never saved"):
            self.assertIn(token,note.attrib["Text"])
        self.assertIn("temporary authenticated SSH tunnel",xaml)

    def test_original_player_wpf_acceptance_checks_visible_security_hint_not_collapsed_text(self):
        source=read("native-launcher/Services/LauncherR195PlayerFieldJumpProbe.cs")
        self.assertIn("owner.PlayerCompactSafetyHint.IsVisible",source)
        self.assertIn("owner.PlayerAccountHint.Visibility==Visibility.Collapsed",source)
        self.assertIn("owner.PlayerCompactSafetyHint.TextWrapping==TextWrapping.Wrap",source)
        for word in ("127.0.0.1:7878","verified SSH","never saved"):
            self.assertIn(word,source)
        self.assertIn("var wrapped=compact||desktop;",source)
        self.assertIn("x.AdminHintWraps",source)
    def test_actual_rp6_view_switch_is_presentation_only_and_reversible(self):
        src=read("native-launcher/MainWindow.Rp6Readability.cs")
        self.assertIn("AdjustPlayerFirstViewportHint();",src)
        self.assertIn("WizardComputerHeading.Visibility=_rp6ReadableMode",src)
        self.assertIn("profile.EffectiveHeightDip-255",src)
        self.assertIn("private void AdjustPlayerFirstViewportHint()",src)
        self.assertIn("PlayerCompactSafetyHint.Visibility=_rp6ReadableMode",src)
        self.assertIn("PlayerAccountHint.Visibility=_rp6ReadableMode",src)
        self.assertIn("?Visibility.Visible:Visibility.Collapsed",src)
        self.assertIn("?Visibility.Collapsed:Visibility.Visible",src)
        method=src.split("private void AdjustPlayerFirstViewportHint()")[1].split(
            "    // The title")[0]
        self.assertNotIn("LocalSettings.Save(",method)
        self.assertNotIn("SoapPassword.Password=",method)
        self.assertNotIn("ServerHost.Text=",method)

    def test_real_original_server_inner_scroll_is_automatic_not_network_action(self):
        src=read("native-launcher/MainWindow.Rp6Readability.cs")
        controller=read("native-launcher/MainWindow.Controller.cs")
        main=read("native-launcher/MainWindow.xaml.cs")
        screenshots=read("native-launcher/Services/LauncherR195OffscreenWpfProbe.cs")
        for token in ("private void RevealInitialServerAddress()",
                      "WizardPanelViewport.ScrollToVerticalOffset(",
                      "ServerHost.TransformToAncestor(WizardPanelViewport)",
                      "DispatcherPriority.ContextIdle",
                      "if(WizardPanelViewport.VerticalOffset>0.1",
                      "MainTabs.SelectedItem!=ServersTab"):
            self.assertIn(token,src)
        self.assertIn("ScheduleInitialServerAddressReveal();",controller)
        self.assertIn("ScheduleInitialServerAddressReveal();",main)
        self.assertIn("owner.RevealInitialServerAddressForQa();",screenshots)
        self.assertNotIn("Process.Start(",src)
        self.assertNotIn("ServerStart(",src)
        self.assertNotIn("ReadHostFingerprint(",src)
    def test_real_native_wpf_probe_has_three_dpis_and_first_viewport_bounds(self):
        src=read("native-launcher/Services/LauncherR197FirstViewportProbe.cs")
        self.assertIn("new MainWindow(skipStartup:true)",src)
        self.assertIn("new[]{100,125,150}",src)
        self.assertIn("ServerAddressInsideWizard",src)
        self.assertIn("owner.ServerHost.TransformToAncestor(owner.WizardPanelViewport)",src)
        self.assertIn("owner.WizardPanelViewport.ViewportHeight+2",src)
        self.assertIn("owner.RevealInitialServerAddressForQa();",src)
        self.assertIn("owner.ServerHost.ActualHeight>=25",src)
        self.assertIn("owner.WizardComputerHeading.Visibility==Visibility.Collapsed",src)
        self.assertIn("SoapUsernameWithinOriginalViewport",src)
        self.assertIn("PlayerCompactSafetyHint.Visibility==Visibility.Visible",src)
        self.assertIn("PlayerAccountHint.Visibility==Visibility.Visible",src)
        self.assertIn("PlayerPassword.Password.Length==0",src)
        self.assertIn("ServerSshVerifiedForQa",src)
        self.assertIn("--r197-first-viewport-report",read("native-launcher/App.xaml.cs"))

    def test_original_updater_core_production_relaunch_unchanged(self):
        src=read("native-launcher/Services/SelfUpdater.cs")
        self.assertIn("public static int Apply(string[] arguments)=>",src)
        self.assertIn('Path.Combine(LocalSettings.Home,"packages"),relaunch:true',src)
        self.assertIn("private static int ApplyCore(",src)
        self.assertIn("ApplyCore(arguments,packageRoot,relaunch:relaunchAck is not null,",src)
        self.assertIn('Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"',src)
        self.assertIn('Path.Combine(runnerTemp,"r197-disposable-updater")',src)
        self.assertIn("if(relaunch)",src)
        self.assertIn("File.Move(dest,backup);",src)
        self.assertIn("File.Move(backup,dest);",src)
        self.assertIn("Sha(downloaded).Equals",src)

    def test_hosted_native_disposable_update_exercises_replacement_and_refusals(self):
        src=read("native-launcher/Services/LauncherR197DisposableSelfUpdateProbe.cs")
        for token in ("SelfUpdater.ApplyDisposableForQa(parameters,packageRoot,sandbox)",
                      "File.ReadAllBytes(backups[0]).SequenceEqual(oldBytes)",
                      "SelfUpdater.ApplyDisposableForQa(escaped,packageRoot,sandbox)",
                      "corrupt==6","escape==9","!File.Exists(outside)",
                      "Directory.Delete(sandbox,recursive:true)",
                      "NoExecutableRelaunch","OriginalSelfUpdaterReplacementExecuted"):
            self.assertIn(token,src)
        self.assertNotIn("Process.Start(",src)
        self.assertIn("--r197-disposable-selfupdate-report",
                      read("native-launcher/App.xaml.cs"))

    def test_integrity_guard_rejects_mismatched_sha_source_and_unsafe_qa_claims(self):
        spec=importlib.util.spec_from_file_location(
            "r197_updater_candidate",ROOT/"tools/r197_verify_candidate.py")
        mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod)
        sha="a"*40
        name="WoW-Retail-Singleplayer-Native-win-x64.exe"
        with tempfile.TemporaryDirectory() as d:
            root=Path(d)
            exe=root/name
            exe.write_bytes(b"MZ"+b"native-test"*(120000))
            digest=hashlib.sha256(exe.read_bytes()).hexdigest()
            manifest={"exact_source_sha":sha,"version":"v0.3.6-native-preview",
                      "component":"WoW-Retail-Singleplayer-Native",
                      "physical_rp6_acceptance_passed":False,
                      "server_commands_executed":False,
                      "real_accounts_modified":False,
                      "apollo_or_sunshine_changed":False,
                      "sha256":digest}
            (root/"PROVENANCE.json").write_text(json.dumps(manifest),encoding="utf-8")
            (root/"SHA256SUMS").write_text(digest+"  "+name+"\n",encoding="ascii")
            (root/"README-R197.txt").write_text("Synthetic only",encoding="utf-8")
            (root/"COPYING").write_text("Synthetic only",encoding="utf-8")
            result=mod.verify(root,sha)
            self.assertTrue(result["CandidateOnly"])
            self.assertFalse(result["Released"])
            with self.assertRaises(ValueError):mod.verify(root,"b"*40)
            manifest["real_accounts_modified"]=True
            (root/"PROVENANCE.json").write_text(json.dumps(manifest),encoding="utf-8")
            with self.assertRaises(ValueError):mod.verify(root,sha)
            manifest["real_accounts_modified"]=False
            (root/"PROVENANCE.json").write_text(json.dumps(manifest),encoding="utf-8")
            exe.write_bytes(b"MZ"+b"invalid"*(120000))
            with self.assertRaises(ValueError):mod.verify(root,sha)

    def test_hosted_pipeline_requires_first_viewport_update_and_fullhd_receipts(self):
        yml=read(".github/workflows/r197-native-field-updater-fullhd.yml")
        self.assertIn("engineering/r197-native-field-visibility-disposable-update-20261207",yml)
        self.assertIn("tests.test_r197_native_usability",yml)
        self.assertIn("--r197-first-viewport-report",yml)
        self.assertIn("--r197-disposable-selfupdate-report",yml)
        self.assertIn("--r195-offscreen-original-wpf-screenshots",yml)
        self.assertIn("tools/r195_verify_screenshots.py",yml)
        self.assertIn("tools/r197_verify_candidate.py",yml)
        self.assertIn("retention-days: 30",yml)
        self.assertNotIn("gh release create",yml)
        self.assertNotIn("Start-Service",yml)

if __name__=="__main__":
    unittest.main()
