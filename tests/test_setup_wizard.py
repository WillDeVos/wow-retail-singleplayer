import json
import tempfile
import unittest
from pathlib import Path
from tools.setup_wizard import SetupError, generate, endpoint

class WizardTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.client = self.root / "Game With Spaces"
        (self.client / "_retail_").mkdir(parents=True)
        (self.client / "_retail_" / "Wow.exe").write_bytes(b"fixture only")
        (self.client / "Data").mkdir()
        self.output = str(self.root / "visitor-private-output")
    def plan(self, topology, host="", data=None):
        return generate(topology, str(self.client), host, server_data=data, output=self.output)
    def test_windows_all_same_machine(self):
        p, text, out = self.plan("windows-all")
        self.assertEqual(p["realm_address"], "127.0.0.1")
        self.assertEqual(p["portal_preview"], 'SET portal "127.0.0.1"')
        self.assertFalse(p["client_modified"])
        self.assertFalse(out.exists())
    def test_windows_split_lan(self):
        p, _, _ = self.plan("windows-client-windows-server", "192.168.10.15")
        self.assertEqual(p["server_os"], "Windows 11 x64")
        self.assertFalse(p["is_local_only"])
    def test_remote_windows_server_paths_are_not_required_on_client(self):
        p, _, _ = generate(
            "windows-client-windows-server", str(self.client), "192.168.10.18",
            server_dir=r"D:\Game Server\Bin", server_data=r"E:\Owner Data\Trinity",
            output=self.output
        )
        self.assertEqual(p["server_install_directory"], r"D:\Game Server\Bin")
        self.assertEqual(p["server_data_directory"], r"E:\Owner Data\Trinity")
    def test_ubuntu_split_data_path(self):
        p, _, _ = self.plan("windows-client-ubuntu-server", "10.10.10.7", "/srv/game data")
        self.assertEqual(p["server_data_directory"], "/srv/game data")
        self.assertEqual(p["server_os"], "Ubuntu 26.04 LTS x86-64")
    def test_local_rejects_lan_host(self):
        with self.assertRaises(SetupError): self.plan("windows-all", "192.168.0.3")
    def test_lan_rejects_loopback_and_public(self):
        for host in ("127.0.0.1", "8.8.8.8", "0.0.0.0", "224.1.1.1", "localhost"):
            with self.subTest(host=host), self.assertRaises(SetupError):
                self.plan("windows-client-ubuntu-server", host)
    def test_rejects_missing_client(self):
        with self.assertRaises(SetupError):
            generate("windows-all", str(self.root / "not-installed"), output=self.output)
    def test_refuses_private_profile_inside_client(self):
        with self.assertRaises(SetupError):
            generate("windows-all", str(self.client), output=str(self.client / "profile"))
    def test_refuses_private_profile_inside_git_checkout(self):
        clone = self.root / "public-clone"
        (clone / ".git").mkdir(parents=True)
        with self.assertRaises(SetupError):
            generate("windows-all", str(self.client), output=str(clone / "oops"))
    def test_no_passwords_or_automatic_login(self):
        p, text, _ = self.plan("windows-all")
        self.assertNotIn("password_value", json.dumps(p))
        self.assertIn("NO client/server edits", text)
        self.assertFalse(p["client_compatibility_verified"])
    def test_writes_private_plan_without_touching_game_files(self):
        from tools.setup_wizard import main
        original = (self.client / "_retail_" / "Wow.exe").read_bytes()
        exit_code = main(["--topology", "windows-client-ubuntu-server",
                          "--client-path", str(self.client),
                          "--server-address", "192.168.10.8",
                          "--server-data", "/srv/private data",
                          "--output", self.output])
        self.assertEqual(exit_code, 0)
        out = Path(self.output)
        self.assertTrue((out / "setup-profile.json").is_file())
        self.assertTrue((out / "setup-plan.md").is_file())
        self.assertTrue((out / "client-portal-preview.txt").is_file())
        profile = json.loads((out / "setup-profile.json").read_text(encoding="utf-8"))
        self.assertFalse(profile["client_compatibility_verified"])
        self.assertFalse(profile["account_created"])
        self.assertEqual((self.client / "_retail_" / "Wow.exe").read_bytes(), original)
        self.assertFalse((self.client / "_retail_" / "WTF" / "Config.wtf").exists())

    def test_public_dns_refused_by_default(self):
        with self.assertRaises(SetupError):
            endpoint("public.example.org", "lan")
    def test_rfc1918_only(self):
        self.assertEqual(endpoint("172.16.0.5", "lan"), "172.16.0.5")
        self.assertEqual(endpoint("wow-server.local", "lan"), "wow-server.local")
        with self.assertRaises(SetupError): endpoint("169.254.1.2", "lan")

if __name__ == "__main__":
    unittest.main()