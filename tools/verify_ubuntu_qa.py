#!/usr/bin/env python3
"""Verify (default) or safely stage the pinned, experimental Ubuntu TrinityCore QA tar.
No database, network access, commands, sudo, extracted game content or executable launch.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parents[1]
FOLDER = "trinitycore-sourcebuilt-linux-QA-NOT-A-RELEASE"
FILES = frozenset({
    "bin/worldserver", "bin/bnetserver", "bin/libopenssl_ed25519.so", "config/worldserver.conf.dist",
    "config/bnetserver.conf.dist", "COPYING", "PROVENANCE.txt", "SHA256SUMS",
})
HASHED = FILES - {"PROVENANCE.txt", "SHA256SUMS"}
MAX_FILE = 512 * 1024 * 1024
MAX_TOTAL = 1024 * 1024 * 1024


class QAError(ValueError):
    pass


def source_pin():
    policy = json.loads((ROOT / "config/trinitycore-source.json").read_text(encoding="utf-8"))
    lines = [line.strip() for line in (ROOT / "config/upstream.lock").read_text(
        encoding="utf-8").splitlines() if line.strip() and not line.lstrip().startswith("#")]
    revision = policy.get("pinned_revision")
    if (policy.get("fork_repository") != "WillDeVos/TrinityCore"
            or not isinstance(revision, str)
            or not re.fullmatch(r"[a-f0-9]{40}", revision)
            or lines != [revision]):
        raise QAError("REFUSE_UNMATCHED_TRINITYCORE_FORK_PIN")
    return revision


def checked_members(tar):
    seen = set()
    regular = {}
    total = 0
    for m in tar.getmembers():
        name = m.name.rstrip("/")
        if (m.name.startswith("/") or "\\" in m.name or "\0" in m.name
                or any(x in (".", "..", "") for x in name.split("/"))):
            raise QAError("REFUSE_TAR_TRAVERSAL")
        if name in seen:
            raise QAError("REFUSE_DUPLICATE_TAR_MEMBER")
        seen.add(name)
        rel = name.removeprefix(FOLDER + "/")
        if name == FOLDER or rel in ("bin", "config"):
            if not m.isdir():
                raise QAError("REFUSE_NON_DIRECTORY_IN_ARCHIVE")
            continue
        if not name.startswith(FOLDER + "/") or rel not in FILES or not m.isfile():
            raise QAError("REFUSE_UNAPPROVED_FILE_OR_LINK")
        if m.size < 0 or m.size > MAX_FILE:
            raise QAError("REFUSE_OVERSIZED_QA_FILE")
        total += m.size
        if total > MAX_TOTAL:
            raise QAError("REFUSE_QA_ARCHIVE_OVER_SIZE_LIMIT")
        regular[rel] = m
    if set(regular) != FILES:
        raise QAError("REFUSE_INCOMPLETE_QA_PACKAGE")
    return regular


def read_limited(tar, member, max_bytes=65536):
    if member.size > max_bytes:
        raise QAError("REFUSE_OVERSIZED_METADATA")
    stream = tar.extractfile(member)
    if stream is None:
        raise QAError("REFUSE_MISSING_METADATA_STREAM")
    with stream:
        return stream.read(max_bytes + 1)


def verify(archive):
    pin = source_pin()
    with tarfile.open(archive, mode="r:gz") as tar:
        files = checked_members(tar)
        manifest = read_limited(tar, files["SHA256SUMS"]).decode("ascii")
        listed = {}
        for line in manifest.splitlines():
            match = re.fullmatch(r"([0-9a-f]{64})  ([A-Za-z0-9_./-]+)", line)
            if not match or match[2] in listed:
                raise QAError("REFUSE_INVALID_SHA256SUMS")
            listed[match[2]] = match[1]
        if set(listed) != HASHED:
            raise QAError("REFUSE_SHA256SUMS_FILE_SET_MISMATCH")
        text = read_limited(tar, files["PROVENANCE.txt"]).decode("utf-8")
        props = {}
        for line in text.splitlines():
            if line.count("=") != 1:
                raise QAError("REFUSE_MALFORMED_PROVENANCE")
            k, v = line.split("=", 1)
            if not k or k in props:
                raise QAError("REFUSE_DUPLICATE_PROVENANCE")
            props[k] = v
        expected = {
            "status": "EXPERIMENTAL-QA-NOT-PLAYABLE-NOT-A-RELEASE",
            "source_repository": "https://github.com/WillDeVos/TrinityCore",
            "original_upstream": "https://github.com/TrinityCore/TrinityCore",
            "approved_source_sha": pin,
            "corresponding_gpl_source": f"https://github.com/WillDeVos/TrinityCore/tree/{pin}",
            "os": "Ubuntu 26.04 x86_64",
            "real_worldserver_and_bnetserver_built": "true",
            "full_gameplay_client_login_verified": "false",
            "server_data_or_blizzard_client_files_included": "false",
        }
        if props != expected:
            raise QAError("REFUSE_SOURCE_OR_QA_PROVENANCE_MISMATCH")
        for rel in HASHED:
            m = files[rel]
            sha = hashlib.sha256()
            with tar.extractfile(m) as stream:
                header = stream.read(64)
                sha.update(header)
                if rel.startswith("bin/"):
                    if (len(header) < 20 or header[:5] != b"\x7fELF\x02"
                            or header[5] != 1 or int.from_bytes(header[18:20], "little") != 62):
                        raise QAError("REFUSE_NON_AMD64_ELF")
                if rel == "COPYING" and b"GNU GENERAL PUBLIC LICENSE" not in header:
                    # The notice must be a GPL text, not an arbitrary replacement.
                    raise QAError("REFUSE_MISSING_GPL_COPYING")
                while chunk := stream.read(1024 * 1024):
                    sha.update(chunk)
            if sha.hexdigest() != listed[rel]:
                raise QAError("REFUSE_QA_SHA256_MISMATCH_" + rel.replace("/", "_"))
        return {"source_pin": pin, "verified_files": len(files), "sha256_valid": True,
                "source_owned": True, "safe_to_stage": True,
                "real_gameplay_verified": False}


def stage(archive, dest, result):
    # Windows hosted temporary directories can have a different canonical
    # representation from their lexical path; normalize both before comparison.
    requested = Path(dest).absolute()
    if requested.is_symlink() or any(
        p.is_symlink() for p in (requested.parent, *requested.parent.parents)
    ):
        raise QAError("REFUSE_PARENT_SYMLINK")
    dest = requested.resolve(strict=False)
    home = Path.home().resolve()
    if not dest.is_relative_to(home) or dest == home or dest.exists():
        raise QAError("REFUSE_DESTINATION_NOT_NEW_WITHIN_USER_HOME")
    if not requested.parent.is_dir():
        raise QAError("REFUSE_PARENT_DIRECTORY_MUST_EXIST")
    staging = Path(tempfile.mkdtemp(prefix=".trinitycore-qa-unpublished-", dir=dest.parent))
    try:
        os.chmod(staging, 0o700)
        with tarfile.open(archive, mode="r:gz") as tar:
            checked = checked_members(tar)
            for rel in sorted(FILES):
                target = staging / rel
                target.parent.mkdir(parents=True, exist_ok=True)
                m = checked[rel]
                with tar.extractfile(m) as source, open(target, "xb") as sink:
                    shutil.copyfileobj(source, sink, length=1024 * 1024)
                os.chmod(target, 0o700 if rel.startswith("bin/") else 0o600)
        # Re-read full bytes after staging, prevent an accidental partial copy.
        sha = {}
        for rel in HASHED:
            digest = hashlib.sha256()
            with (staging / rel).open("rb") as source:
                while chunk := source.read(1024 * 1024):
                    digest.update(chunk)
            sha[rel] = digest.hexdigest()
        manifest = (staging / "SHA256SUMS").read_text(encoding="ascii")
        for rel, digest in sha.items():
            if f"{digest}  {rel}" not in manifest.splitlines():
                raise QAError("REFUSE_STAGED_COPY_DIGEST_MISMATCH")
        if dest.exists():
            raise QAError("REFUSE_RACED_DESTINATION")
        os.rename(staging, dest)
    finally:
        if staging.exists():
            shutil.rmtree(staging)
    return {**result, "staged_to": str(dest), "no_database_or_client_changed": True}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--archive", required=True, type=Path)
    parser.add_argument("--dest", help="new absolute directory under current user's HOME; only with --apply")
    parser.add_argument("--apply", action="store_true", help="copy only verified files, never run servers")
    args = parser.parse_args()
    if args.apply != bool(args.dest):
        parser.error("--apply and --dest must be provided together")
    result = verify(args.archive)
    if args.apply:
        result = stage(args.archive, args.dest, result)
    print(json.dumps(result, sort_keys=True))


if __name__ == "__main__":
    try:
        main()
    except (QAError, tarfile.TarError, OSError, UnicodeError) as exc:
        raise SystemExit(f"QA_PACKAGE_REJECTED: {exc}")