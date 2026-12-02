"""Offline release/SHA trust policy: no downloads, no SQL or game content."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from tools import verify_tdb_archive as tdb

class OfficialMasterTDBSafetyTests(unittest.TestCase):
    def test_exact_published_master_release_metadata_and_source(self):
        manifest = tdb.manifest()
        self.assertEqual(manifest["release_tag"], "TDB1210.26091")
        self.assertEqual(manifest["approved_server_source_pin"], tdb.source_pin())
        self.assertFalse(manifest["local_archive_verified"])
        self.assertFalse(manifest["world_or_hotfix_data_imported"])
        self.assertFalse(manifest["retail_protocol_compatibility_verified"])

    def test_rejects_unreviewed_tag_or_wrong_digest(self):
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/"release.json"
            original=tdb.manifest()
            for field,value in (("release_tag","TDB335.26091"),("asset_sha256","0"*64),
                                ("world_or_hotfix_data_imported",True),
                                ("approved_server_source_pin","0"*40)):
                changed=dict(original,**{field:value})
                path.write_text(json.dumps(changed),encoding="utf-8")
                with self.assertRaisesRegex(tdb.TDBError,"UNREVIEWED"):
                    tdb.manifest(path)

    def test_local_sha256_mismatch_fails_closed(self):
        with tempfile.TemporaryDirectory() as temp:
            data=dict(tdb.manifest())
            payload=b"not an actual official database"
            data["asset_size_bytes"]=len(payload)
            archive=Path(temp)/data["asset_name"]
            archive.write_bytes(payload)
            with self.assertRaisesRegex(tdb.TDBError,"SHA256_MISMATCH"):
                tdb.verify_archive(archive,data)

    def test_private_local_archive_hash_accepts_only_matching_source_bytes(self):
        with tempfile.TemporaryDirectory() as temp:
            payload=b"synthetic-checksum-fixture-not-a-database"
            data=dict(tdb.manifest(),asset_size_bytes=len(payload),
                asset_sha256=hashlib.sha256(payload).hexdigest())
            archive=Path(temp)/data["asset_name"]
            archive.write_bytes(payload)
            result=tdb.verify_archive(archive,data)
            self.assertTrue(result["sha256_valid"])
            self.assertTrue(result["archive_read_only"])

    def test_refuses_relative_public_or_linked_file(self):
        data=tdb.manifest()
        with self.assertRaisesRegex(tdb.TDBError,"NONABSOLUTE"):
            tdb.verify_archive(Path(data["asset_name"]),data)
        with tempfile.TemporaryDirectory() as temp:
            target=Path(temp)/data["asset_name"]
            target.write_bytes(b"fixture")
            link=Path(temp)/"linked.7z"
            try:
                link.symlink_to(target)
            except (OSError, NotImplementedError):
                self.skipTest("Host filesystem does not support nonprivileged symlinks")
            with self.assertRaisesRegex(tdb.TDBError,"SYMLINKED"):
                tdb.verify_archive(link,data)

    def test_no_download_extract_or_sql_side_effects(self):
        source=Path(tdb.__file__).read_text(encoding="utf-8")
        for forbidden in ("urllib.request","requests.get","subprocess.run","extractall",
                          "mysql.connect","os.system","shutil.unpack_archive"):
            self.assertNotIn(forbidden,source)

if __name__=="__main__":
    unittest.main()
