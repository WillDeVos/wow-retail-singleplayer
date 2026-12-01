"""Offline release/update/backup security contract tests; never touch a real game server."""
import hashlib
import io
import json
import tempfile
import unittest
import urllib.error
import zipfile
from pathlib import Path
from datetime import datetime,timezone,timedelta
from unittest.mock import patch
from launcher.update_feed import (_parse_release,check_updates,parse_version,
    UpdateError,REPOSITORY,LATEST_URL)
from launcher.update_install import (InstallationError,package_manifest,sha,
    db_backups_verified,install_server_windows,restore_server_windows)
from launcher.update_feed import ReleaseAsset
from launcher.versioning import ServerBuild,compare

def filehash(content):
    return hashlib.sha256(content).hexdigest()

class UpdatesTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.asset_name="wowrs-server-windows-x64.zip"
        self.tag="v1.2.3"
        self.url=f"https://github.com/{REPOSITORY}/releases/download/{self.tag}/{self.asset_name}"
        self.zip=self.root/self.asset_name
        payload=b"original first-party test binary only"
        manifest={"schema":1,"product":"wow-retail-singleplayer","tag":self.tag,
                  "component":"server-windows","files":{"bin/sample.txt":filehash(payload)}}
        with zipfile.ZipFile(self.zip,"w",zipfile.ZIP_DEFLATED) as z:
            z.writestr("package.json",json.dumps(manifest))
            z.writestr("bin/sample.txt",payload)
        self.asset=ReleaseAsset("server-windows",self.asset_name,self.url,
                                sha(self.zip),self.zip.stat().st_size,self.tag)
        self.meta={
            "draft":False,"prerelease":False,"tag_name":self.tag,
            "html_url":f"https://github.com/{REPOSITORY}/releases/tag/{self.tag}",
            "body":"Verified test release notes",
            "assets":[{"name":self.asset.name,"size":self.asset.size,
                       "digest":"sha256:"+self.asset.digest,
                       "browser_download_url":self.asset.url,"state":"uploaded"}]
        }
    def test_release_parses_verified_stable_asset(self):
        rel=_parse_release(self.meta)
        self.assertEqual(rel.tag,self.tag)
        self.assertEqual(rel.assets[0].digest,self.asset.digest)
    def test_no_releases_returns_no_available_updates(self):
        def fake(req,timeout):
            raise urllib.error.HTTPError(LATEST_URL,404,"Not found",{},None)
        self.assertEqual(check_updates(opener=fake),(None,()))
    def test_no_download_necessary_when_already_installed(self):
        class MockResponse:
            def __enter__(self):return self
            def __exit__(self,*args):return None
            def read(self,n):return json.dumps(self_meta).encode()
            def geturl(self):return LATEST_URL
        self_meta=self.meta
        release,pending=check_updates({"server-windows":self.tag},
                                      opener=lambda req,timeout:MockResponse())
        self.assertEqual(release.tag,self.tag)
        self.assertEqual(pending,())
    def test_release_url_outside_owner_repo_refused(self):
        self.meta["assets"][0]["browser_download_url"]="https://example.com/evil.zip"
        with self.assertRaises(UpdateError):_parse_release(self.meta)
    def test_release_without_digest_refused(self):
        self.meta["assets"][0]["digest"]=None
        with self.assertRaises(UpdateError):_parse_release(self.meta)
    def test_draft_release_refused(self):
        self.meta["draft"]=True
        with self.assertRaises(UpdateError):_parse_release(self.meta)
    def test_zip_package_manifest_verified(self):
        self.assertEqual(package_manifest(self.asset,self.zip)["files"]["bin/sample.txt"],
                         filehash(b"original first-party test binary only"))
    def test_zip_payload_hash_tamper_refused(self):
        bad=ReleaseAsset("server-windows",self.asset.name,self.asset.url,"0"*64,
                         self.asset.size,self.tag)
        with self.assertRaises(InstallationError):package_manifest(bad,self.zip)
    def test_zip_traversal_refused(self):
        with zipfile.ZipFile(self.zip,"w") as z:
            z.writestr("package.json",json.dumps({
              "schema":1,"product":"wow-retail-singleplayer","tag":self.tag,
              "component":"server-windows","files":{"../oops.txt":filehash(b"bad")}}))
            z.writestr("../oops.txt",b"bad")
        asset=ReleaseAsset("server-windows",self.asset.name,self.asset.url,
                           sha(self.zip),self.zip.stat().st_size,self.tag)
        with self.assertRaises(InstallationError):package_manifest(asset,self.zip)
    def make_db_receipt(self):
        private=self.root/"private"
        private.mkdir(exist_ok=True)
        dumps={}
        for name in ("auth","characters","world","hotfixes"):
            path=private/(name+".sql.gz")
            path.write_bytes(("fixture only "+name).encode())
            dumps[name]={"path":str(path),"sha256":sha(path)}
        receipt=private/"db-receipt.json"
        receipt.write_text(json.dumps({"schema":1,"worldserver_stopped":True,
            "restore_test_passed":True,"timestamp_utc":datetime.now(timezone.utc).isoformat(),"dumps":dumps}),encoding="utf-8")
        return private,receipt
    def test_windows_server_requires_real_db_receipts_and_explicit_consent(self):
        state,receipt=self.make_db_receipt()
        target=self.root/"server-install"
        target.mkdir()
        (target/"old.txt").write_text("old",encoding="utf-8")
        with self.assertRaises(InstallationError):
            install_server_windows(self.asset,self.zip,target,private_root=state,
                                   db_receipt=receipt,confirm=False,server_stopped=True)
        with self.assertRaises(InstallationError):
            install_server_windows(self.asset,self.zip,target,private_root=state,
                                   db_receipt=receipt,confirm=True,server_stopped=False)
        self.assertTrue((target/"old.txt").is_file())
    def test_stale_database_backup_refused(self):
        state,receipt=self.make_db_receipt()
        record=json.loads(receipt.read_text(encoding="utf-8"))
        record["timestamp_utc"]=(datetime.now(timezone.utc)-timedelta(days=2)).isoformat()
        receipt.write_text(json.dumps(record),encoding="utf-8")
        self.assertFalse(db_backups_verified(receipt,state))
    def test_server_backup_and_restore_only_files(self):
        state,receipt=self.make_db_receipt()
        target=self.root/"server-install"
        target.mkdir()
        original=target/"old.txt"
        original.write_text("test-before",encoding="utf-8")
        log=install_server_windows(self.asset,self.zip,target,private_root=state,
                                   db_receipt=receipt,confirm=True,server_stopped=True)
        self.assertTrue((target/"bin"/"sample.txt").is_file())
        self.assertFalse(original.exists())
        self.assertTrue(log.is_file())
        restore_server_windows(log,private_root=state,confirm=True,server_stopped=True)
        self.assertEqual(original.read_text(encoding="utf-8"),"test-before")
        with self.assertRaises(InstallationError):
            restore_server_windows(log,private_root=state,confirm=True,server_stopped=True)
    def test_restore_canonicalizes_private_backup_path_alias(self):
        state,receipt=self.make_db_receipt()
        target=self.root/"server-install"
        target.mkdir()
        (target/"before.txt").write_text("previous source",encoding="utf-8")
        log=install_server_windows(self.asset,self.zip,target,private_root=state,
                                   db_receipt=receipt,confirm=True,server_stopped=True)
        record=json.loads(log.read_text(encoding="utf-8"))
        original=Path(record["backup"])
        record["backup"]=str(original.parent/".."/original.parent.name/original.name)
        log.write_text(json.dumps(record),encoding="utf-8")
        restore_server_windows(log,private_root=state,confirm=True,server_stopped=True)
        self.assertEqual((target/"before.txt").read_text(encoding="utf-8"),"previous source")
    def test_server_upgrade_denied_if_no_db_restore_proof(self):
        state,receipt=self.make_db_receipt()
        record=json.loads(receipt.read_text())
        record["restore_test_passed"]=False
        receipt.write_text(json.dumps(record))
        self.assertFalse(db_backups_verified(receipt,state))
        with self.assertRaises(InstallationError):
            install_server_windows(self.asset,self.zip,self.root/"server-install",
                                   private_root=state,db_receipt=receipt,confirm=True,server_stopped=True)
    def test_nonserver_components_cannot_be_applied_as_servers(self):
        state,receipt=self.make_db_receipt()
        for comp in ("database","launcher-windows","addons"):
            candidate=ReleaseAsset(comp,self.asset.name,self.asset.url,self.asset.digest,
                                   self.asset.size,self.tag)
            with self.subTest(component=comp),self.assertRaises(InstallationError):
                install_server_windows(candidate,self.zip,self.root/"server-install",
                                       private_root=state,db_receipt=receipt,
                                       confirm=True,server_stopped=True)
    def test_ubuntu_server_package_requires_same_four_db_backup_gate(self):
        state,receipt=self.make_db_receipt()
        with zipfile.ZipFile(self.zip,"w",zipfile.ZIP_DEFLATED) as z:
            payload=b"Ubuntu source-built test binary only"
            z.writestr("package.json",json.dumps({
              "schema":1,"product":"wow-retail-singleplayer","tag":self.tag,
              "component":"server-ubuntu","files":{"bin/sample.txt":filehash(payload)}}))
            z.writestr("bin/sample.txt",payload)
        asset=ReleaseAsset("server-ubuntu",self.asset.name,self.asset.url,
                            sha(self.zip),self.zip.stat().st_size,self.tag)
        target=self.root/"ubuntu-server-install"
        target.mkdir()
        (target/"old.txt").write_text("previous",encoding="utf-8")
        log=install_server_windows(asset,self.zip,target,private_root=state,
                                   db_receipt=receipt,confirm=True,server_stopped=True)
        self.assertTrue((target/"bin"/"sample.txt").is_file())
        restore_server_windows(log,private_root=state,confirm=True,server_stopped=True)
        self.assertEqual((target/"old.txt").read_text(encoding="utf-8"),"previous")
    def test_mismatch_direction_newer_client(self):
        s=ServerBuild("12.1.5.70959","a"*40,True,True,"fixture")
        result=compare("12.1.5.70961",s)
        self.assertEqual(result.state,"mismatch")
        self.assertIn("NEWER",result.recommended_action)
        self.assertIn("WAIT",result.recommended_action)
    def test_mismatch_direction_older_client(self):
        s=ServerBuild("12.1.5.70961","a"*40,True,True,"fixture")
        result=compare("12.1.5.70959",s)
        self.assertIn("OLDER",result.recommended_action)
        self.assertIn("official Blizzard",result.recommended_action)

if __name__=="__main__":
    unittest.main()