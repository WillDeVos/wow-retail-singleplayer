"""Tamper-resistant source/GPL/ELF QA archive validation; no real client or DB access."""
import hashlib
import io
import os
from pathlib import Path
import tarfile
import tempfile
import unittest
from unittest.mock import patch

from tools import verify_ubuntu_qa as qa


def contents():
    pin = qa.source_pin()
    elf = bytearray(64)
    elf[:6] = b"\x7fELF\x02\x01"
    elf[18:20] = (62).to_bytes(2, "little")
    files = {
        "bin/worldserver": bytes(elf) + b"source-built-world",
        "bin/bnetserver": bytes(elf) + b"source-built-bnet",
        "bin/libopenssl_ed25519.so": bytes(elf) + b"source-built-openssl-ed25519",
        "config/worldserver.conf.dist": b"[worldserver]\n",
        "config/bnetserver.conf.dist": b"[bnetserver]\n",
        "COPYING": b"GNU GENERAL PUBLIC LICENSE\nVersion 2\n",
        "PROVENANCE.txt": (
            "status=EXPERIMENTAL-QA-NOT-PLAYABLE-NOT-A-RELEASE\n"
            "source_repository=https://github.com/WillDeVos/TrinityCore\n"
            "original_upstream=https://github.com/TrinityCore/TrinityCore\n"
            f"approved_source_sha={pin}\n"
            f"corresponding_gpl_source=https://github.com/WillDeVos/TrinityCore/tree/{pin}\n"
            "os=Ubuntu 26.04 x86_64\n"
            "real_worldserver_and_bnetserver_built=true\n"
            "full_gameplay_client_login_verified=false\n"
            "server_data_or_blizzard_client_files_included=false\n"
        ).encode(),
    }
    files["SHA256SUMS"] = "".join(
        f"{hashlib.sha256(files[rel]).hexdigest()}  {rel}\n"
        for rel in sorted(qa.HASHED)
    ).encode()
    return files


def make_tar(path, files=None, extrafiles=None, linked=None):
    files = dict(files or contents())
    if extrafiles:
        files.update(extrafiles)
    with tarfile.open(path, "w:gz") as tar:
        for folder in (qa.FOLDER, qa.FOLDER + "/bin", qa.FOLDER + "/config"):
            m = tarfile.TarInfo(folder + "/")
            m.type = tarfile.DIRTYPE
            tar.addfile(m)
        for rel, data in files.items():
            m = tarfile.TarInfo(qa.FOLDER + "/" + rel)
            if rel == linked:
                m.type = tarfile.SYMTYPE
                m.linkname = "/etc/passwd"
                tar.addfile(m)
            else:
                m.size = len(data)
                tar.addfile(m, io.BytesIO(data))


class UbuntuQASafetyTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.archive = self.root / "sourcebuilt.tar.gz"

    def test_actual_package_schema_and_hash_verified_without_extraction(self):
        make_tar(self.archive)
        report = qa.verify(self.archive)
        self.assertEqual(report["source_pin"], qa.source_pin())
        self.assertEqual(report["verified_files"], 8)
        self.assertTrue(report["sha256_valid"])
        self.assertFalse(report["real_gameplay_verified"])
        self.assertEqual(sorted(self.root.iterdir()), [self.archive])

    def test_required_matching_source_built_openssl_module_not_optional(self):
        files=contents()
        del files["bin/libopenssl_ed25519.so"]
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "INCOMPLETE"):
            qa.verify(self.archive)

    def test_tampered_native_module_fails_hash_validation(self):
        files=contents()
        files["bin/libopenssl_ed25519.so"] += b"modified"
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "SHA256_MISMATCH"):
            qa.verify(self.archive)
    def test_tampered_binary_fails_hash_validation(self):
        files = contents()
        files["bin/worldserver"] += b"malicious-data"
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "SHA256_MISMATCH"):
            qa.verify(self.archive)

    def test_different_source_commit_is_rejected(self):
        files = contents()
        pin = qa.source_pin()
        files["PROVENANCE.txt"] = files["PROVENANCE.txt"].replace(
            pin.encode(), b"0" * 40)
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "PROVENANCE"):
            qa.verify(self.archive)

    def test_symlink_to_private_file_rejected(self):
        make_tar(self.archive, linked="bin/worldserver")
        with self.assertRaisesRegex(qa.QAError, "UNAPPROVED_FILE_OR_LINK"):
            qa.verify(self.archive)

    def test_tar_traversal_is_rejected(self):
        make_tar(self.archive, extrafiles={"../escape": b"private"})
        with self.assertRaisesRegex(qa.QAError, "TAR_TRAVERSAL"):
            qa.verify(self.archive)

    def test_rogue_file_rejected(self):
        make_tar(self.archive, extrafiles={"private-client-data": b"not allowed"})
        with self.assertRaisesRegex(qa.QAError, "UNAPPROVED_FILE_OR_LINK"):
            qa.verify(self.archive)

    def test_absent_required_file_rejected(self):
        files = contents()
        del files["COPYING"]
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "INCOMPLETE"):
            qa.verify(self.archive)

    def test_checksum_manifest_cannot_advertise_extra_file(self):
        files = contents()
        files["SHA256SUMS"] += b"0" * 64 + b"  secret.txt\n"
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "SHA256SUMS_FILE_SET"):
            qa.verify(self.archive)

    def test_non_amd64_server_binary_rejected_even_with_matching_hash(self):
        files = contents()
        altered = bytearray(files["bin/bnetserver"])
        altered[18:20] = (3).to_bytes(2, "little")
        files["bin/bnetserver"] = bytes(altered)
        files["SHA256SUMS"] = "".join(
            f"{hashlib.sha256(files[rel]).hexdigest()}  {rel}\n"
            for rel in sorted(qa.HASHED)
        ).encode()
        make_tar(self.archive, files)
        with self.assertRaisesRegex(qa.QAError, "NON_AMD64_ELF"):
            qa.verify(self.archive)

    def test_stages_only_into_new_directory_in_user_home(self):
        make_tar(self.archive)
        report = qa.verify(self.archive)
        dest = self.root / "isolated-qa-r26"
        with patch.object(Path, "home", return_value=self.root):
            staged = qa.stage(self.archive, dest, report)
            self.assertTrue(staged["no_database_or_client_changed"])
            self.assertTrue((dest / "bin/worldserver").is_file())
            with self.assertRaisesRegex(qa.QAError, "DESTINATION_NOT_NEW"):
                qa.stage(self.archive, dest, report)

    def test_rejects_staging_outside_home(self):
        make_tar(self.archive)
        report = qa.verify(self.archive)
        with patch.object(Path, "home", return_value=self.root / "different-home"):
            with self.assertRaisesRegex(qa.QAError, "DESTINATION_NOT_NEW"):
                qa.stage(self.archive, self.root / "out-of-home", report)


    def test_stage_uses_matching_canonical_paths_without_ignoring_symlinks(self):
        import inspect
        source = inspect.getsource(qa.stage)
        self.assertIn("requested = Path(dest).absolute()", source)
        self.assertIn("requested.is_symlink()", source)
        self.assertIn("p.is_symlink()", source)
        self.assertIn("dest = requested.resolve(strict=False)", source)
        self.assertIn("home = Path.home().resolve()", source)
        self.assertIn("dest.is_relative_to(home)", source)

if __name__ == "__main__":
    unittest.main()