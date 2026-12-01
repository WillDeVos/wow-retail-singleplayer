import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch,MagicMock
from launcher.versioning import (LauncherError,ServerBuild,compare,parse_build,
                                  choose_matching_client,load_server_manifest)
from launcher.admin import (AdminError,SoapSession,SSHTunnel,build_soap,parse_soap,
                            validate_new_account,validate_local_port)
from launcher.portal import apply,restore,PortalError

class VersionTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.manifest=self.root/"server-build.json"
        self.data={"schema":1,"product":"wow-retail-singleplayer",
                   "upstream_revision":"2ce3ec2216f642850f1aa6c9a7a93c99f07666e9",
                   "supported_client_version":"12.1.5.70961",
                   "acceptance_verified":True,"connection_loader_verified":True,
                   "server_release":"test"}
    def write(self):
        self.manifest.write_text(json.dumps(self.data),encoding="utf-8")
        return load_server_manifest(self.manifest)
    def test_exact_and_mismatch_and_unknown(self):
        b=self.write()
        self.assertEqual(compare("12.1.5.70961",b).state,"compatible")
        mismatch=compare("12.1.5.70959",b)
        self.assertEqual(mismatch.state,"mismatch")
        self.assertFalse(mismatch.can_launch)
        self.assertTrue(mismatch.experimental_allowed)
        self.assertIn("restore",mismatch.recommended_action)
        self.assertEqual(compare(None,b).state,"unknown")
    def test_unverified_manifest_remains_blocked(self):
        self.data["acceptance_verified"]=False
        self.assertEqual(compare("12.1.5.70961",self.write()).state,"unknown")
        self.data["acceptance_verified"]=True
        self.data["connection_loader_verified"]=False
        self.assertEqual(compare("12.1.5.70961",self.write()).state,"unknown")
    def test_invalid_build_and_source_refused(self):
        self.assertIsNone(parse_build("70961"))
        self.data["supported_client_version"]="unknown"
        with self.assertRaises(LauncherError):self.write()
        self.data["supported_client_version"]="12.1.5.70961"
        self.data["upstream_revision"]="main"
        with self.assertRaises(LauncherError):self.write()
    def test_build_info_fallback_and_executable_conflict(self):
        from launcher.versioning import read_retail_build_info,load_client
        directory=self.root/"Game"
        (directory/"_retail_").mkdir(parents=True)
        (directory/"_retail_"/"Wow.exe").write_bytes(b"fixture")
        (directory/".build.info").write_text(
            "Branch!STRING:0|Active!DEC:1|Version!STRING:0|Product!STRING:0\n"
            "eu|1|12.1.5.70961|wow\n", encoding="utf-8"
        )
        self.assertEqual(read_retail_build_info(directory),"12.1.5.70961")
        with patch("launcher.versioning.windows_executable_version",return_value=None):
            self.assertEqual(load_client(str(directory))[1],"12.1.5.70961")
        with patch("launcher.versioning.windows_executable_version",return_value="12.1.5.70959"):
            self.assertIsNone(load_client(str(directory))[1])
    def test_switch_existing_client_must_match(self):
        b=self.write()
        folder=self.root/"Owned Game"
        (folder/"_retail_").mkdir(parents=True)
        (folder/"_retail_"/"Wow.exe").write_bytes(b"fixture")
        with patch("launcher.versioning.windows_executable_version",return_value="12.1.5.70961"):
            self.assertEqual(choose_matching_client(str(folder),b).name,"Wow.exe")
        with patch("launcher.versioning.windows_executable_version",return_value="12.1.5.70959"):
            with self.assertRaises(LauncherError):choose_matching_client(str(folder),b)

class AdminTests(unittest.TestCase):
    def test_account_password_validation_and_injection_denial(self):
        validate_new_account("visitor@example.invalid","Str0ng-Password!","Str0ng-Password!")
        for addr in ("x@example.com\nserver exit","x@example.com b","bad@example",""):
            with self.subTest(addr=addr),self.assertRaises(AdminError):
                validate_new_account(addr,"Str0ng-Password!","Str0ng-Password!")
        for pw in ("abcdef","abc;server exit","foo bar not good","123456789012\n"):
            with self.subTest(pw=pw),self.assertRaises(AdminError):
                validate_new_account("visitor@example.invalid",pw,pw)
    def test_xml_response_and_fault_handling(self):
        data=build_soap("server info")
        self.assertIn(b"server info",data)
        self.assertNotIn(b"<!DOCTYPE",data)
        self.assertEqual(parse_soap(b"<Envelope><Body><result>test ok</result></Body></Envelope>"),"test ok")
        with self.assertRaises(AdminError):
            parse_soap(b"<s:Envelope xmlns:s='http://schemas.xmlsoap.org/soap/envelope/'><s:Fault><faultstring>no</faultstring></s:Fault></s:Envelope>")
        with self.assertRaises(AdminError):
            parse_soap(b"<!DOCTYPE foo><Envelope/>")
    def test_soap_only_localhost_and_allowlisted_account_command(self):
        response=MagicMock()
        response.status=200
        response.read.return_value=b"<Envelope><result>Account created</result></Envelope>"
        connection=MagicMock()
        connection.getresponse.return_value=response
        with patch("launcher.admin.http.client.HTTPConnection",return_value=connection) as klass:
            session=SoapSession("owner#1","TESTONLY-Admin",port=17878)
            result=session.create_player("visitor@example.invalid","Str0ng-Password!","Str0ng-Password!")
            self.assertIn("accepted",result)
            klass.assert_called_once_with("127.0.0.1",17878,timeout=8)
            self.assertIn(b"bnetaccount create",connection.request.call_args.kwargs["body"])
            self.assertIn("Authorization",connection.request.call_args.kwargs["headers"])
    def test_bad_ssh_target_and_port_refused(self):
        with self.assertRaises(AdminError):SSHTunnel("-evil")
        with self.assertRaises(AdminError):SSHTunnel("hello;rm")
        with self.assertRaises(AdminError):validate_local_port(80)
        self.assertEqual(SSHTunnel("owner@known-alias").target,"owner@known-alias")

class PortalTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.game=self.root/"Game"
        (self.game/"WTF").mkdir(parents=True)
        self.config=self.game/"WTF"/"Config.wtf"
        self.config.write_text('SET locale "enUS"\nSET portal "old.local"\n',encoding="utf-8")
    def test_requires_ack_for_unverified_build(self):
        with self.assertRaises(PortalError):
            apply(self.config,self.game,"127.0.0.1","local",verified=False)
    def test_changes_portal_only_and_creates_backup(self):
        receipt=apply(self.config,self.game,"127.0.0.1","local",
                      verified=True,backup_root=self.root/"privatebackups")
        self.assertTrue(receipt.backup.is_file())
        result=self.config.read_text(encoding="utf-8")
        self.assertIn('SET locale "enUS"',result)
        self.assertIn('SET portal "127.0.0.1"',result)
        self.assertIn('SET portal "old.local"',receipt.backup.read_text())
    def test_portal_restores_original_private_backup(self):
        original = self.config.read_bytes()
        backup_root = self.root / "privatebackups"
        receipt = apply(self.config,self.game,"127.0.0.1","local",
                        verified=True,backup_root=backup_root)
        with patch("launcher.portal.BACKUPROOT",backup_root):
            restore(self.config,self.game,receipt.backup)
        self.assertEqual(self.config.read_bytes(),original)

    def test_portal_preserves_utf8_bom(self):
        original = b"\xef\xbb\xbf" + b'SET portal "old.local"\r\n'
        self.config.write_bytes(original)
        apply(self.config,self.game,"127.0.0.1","local",
              verified=True,backup_root=self.root / "privatebackups")
        self.assertTrue(self.config.read_bytes().startswith(b"\xef\xbb\xbf"))
    def test_denies_non_game_config_path(self):
        other=self.root/"other"
        other.write_text("unchanged",encoding="utf-8")
        with self.assertRaises(PortalError):
            apply(other,self.game,"127.0.0.1","local",verified=True)

if __name__=="__main__":
    unittest.main()