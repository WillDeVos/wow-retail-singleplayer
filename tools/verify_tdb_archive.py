#!/usr/bin/env python3
"""Read-only pinned official TrinityCore master TDB release metadata and local SHA256.
No downloads, archive extraction, SQL import, client files or database changes.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / "config/trinitydb-master-release.json"

EXPECTED = {
    "schema": 1,
    "upstream_repository": "TrinityCore/TrinityCore",
    "server_branch": "master",
    "release_tag": "TDB1210.26091",
    "release_published_utc": "2026-09-09T08:29:20Z",
    "asset_name": "TDB_full_1210.26091_2026_09_09.7z",
    "asset_size_bytes": 156449334,
    "asset_sha256": "fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5",
    "release_url": "https://github.com/TrinityCore/TrinityCore/releases/tag/TDB1210.26091",
    "archive_download_url": "https://github.com/TrinityCore/TrinityCore/releases/download/TDB1210.26091/TDB_full_1210.26091_2026_09_09.7z",
    "github_release_digest_verified": True,
    "local_archive_verified": False,
    "world_or_hotfix_data_imported": False,
    "retail_protocol_compatibility_verified": False,
}

class TDBError(ValueError):
    pass

def source_pin():
    lock = (ROOT / "config/upstream.lock").read_text(encoding="utf-8").splitlines()
    lines = [x.strip() for x in lock if x.strip() and not x.lstrip().startswith("#")]
    if len(lines) != 1 or not re.fullmatch(r"[a-f0-9]{40}", lines[0]):
        raise TDBError("REFUSE_INVALID_PINNED_SOURCE_REVISION")
    return lines[0]

def manifest(path=MANIFEST):
    data = json.loads(Path(path).read_text(encoding="utf-8"))
    expected = dict(EXPECTED, approved_server_source_pin=source_pin())
    if data != expected:
        raise TDBError("REFUSE_UNREVIEWED_OR_MISMATCHED_MASTER_TDB_RELEASE")
    return data

def verify_release_api(path, data):
    """Compare GitHub's LIVE official release API JSON against pinned immutable metadata."""
    release = json.loads(Path(path).read_text(encoding="utf-8"))
    fields = {
        "tag_name": data["release_tag"],
        "published_at": data["release_published_utc"],
        "html_url": data["release_url"]
    }
    if any(release.get(k) != v for k,v in fields.items()):
        raise TDBError("REFUSE_UPSTREAM_TDB_RELEASE_METADATA_CHANGED")
    assets = [a for a in release.get("assets", []) if a.get("name") == data["asset_name"]]
    if len(assets) != 1:
        raise TDBError("REFUSE_OFFICIAL_MASTER_TDB_ASSET_MISSING")
    asset = assets[0]
    required = {
        "size": data["asset_size_bytes"],
        "digest": "sha256:"+data["asset_sha256"],
        "browser_download_url": data["archive_download_url"]
    }
    if any(asset.get(k) != v for k,v in required.items()):
        raise TDBError("REFUSE_OFFICIAL_MASTER_TDB_ASSET_DIGEST_OR_SIZE_CHANGED")
    return {"official_live_api_verified": True,
            "release_tag": data["release_tag"],
            "asset_sha256": data["asset_sha256"]}

def verify_archive(path, data):
    archive = Path(path)
    if not archive.is_absolute():
        raise TDBError("REFUSE_NONABSOLUTE_TDB_ARCHIVE")
    if archive.is_symlink() or any(x.is_symlink() for x in archive.parents):
        raise TDBError("REFUSE_SYMLINKED_TDB_ARCHIVE")
    archive = archive.resolve(strict=True)
    if archive.is_relative_to(ROOT.resolve()) or not archive.is_file():
        raise TDBError("REFUSE_PUBLIC_REPO_OR_NONFILE_TDB_ARCHIVE")
    if archive.name != data["asset_name"] or archive.stat().st_size != data["asset_size_bytes"]:
        raise TDBError("REFUSE_TDB_FILE_NAME_OR_SIZE_MISMATCH")
    digest = hashlib.sha256()
    with archive.open("rb") as stream:
        while chunk := stream.read(1024 * 1024):
            digest.update(chunk)
    if digest.hexdigest() != data["asset_sha256"]:
        raise TDBError("REFUSE_TDB_LOCAL_ARCHIVE_SHA256_MISMATCH")
    return {"local_archive_verified": True, "sha256_valid": True, "archive_read_only": True}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--archive", type=Path, help="already downloaded private absolute local official .7z path")
    parser.add_argument("--release-json", type=Path, help="local JSON response from official GitHub release API")
    args = parser.parse_args()
    data = manifest()
    result = {
        "release_tag": data["release_tag"],
        "asset_name": data["asset_name"],
        "asset_size_bytes": data["asset_size_bytes"],
        "asset_sha256": data["asset_sha256"],
        "source_pin": data["approved_server_source_pin"],
        "metadata_checked": True,
        "local_archive_verified": False,
        "world_or_hotfix_data_imported": False,
        "retail_protocol_compatibility_verified": False,
    }
    if args.release_json is not None:
        result.update(verify_release_api(args.release_json, data))
    if args.archive is not None:
        result.update(verify_archive(args.archive, data))
    print(json.dumps(result, sort_keys=True))

if __name__ == "__main__":
    try:
        main()
    except (TDBError, OSError, UnicodeError, json.JSONDecodeError) as exc:
        raise SystemExit(f"TDB_ARCHIVE_REFUSED: {exc}")
