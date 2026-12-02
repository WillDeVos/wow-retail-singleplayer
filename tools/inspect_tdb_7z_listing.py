#!/usr/bin/env python3
"""Read only trusted 7z -slt archive listing text; never extract/import data."""
import argparse
import json
from pathlib import Path
import re

class ListingError(ValueError):
    pass

def inspect_text(text):
    if len(text) > 2_000_000 or '\x00' in text:
        raise ListingError("REFUSE_OVERSIZED_OR_BINARY_7Z_LISTING")
    parts = re.split(r"(?m)^-{6,}\s*$", text, maxsplit=1)
    if len(parts) != 2 or not re.search(r"(?m)^Type = 7z\s*$", parts[0]):
        raise ListingError("REFUSE_NON_7Z_OR_MISSING_LISTING_BOUNDARY")
    items, current = [], {}
    for line in parts[1].splitlines():
        if not line.strip():
            if current:
                items.append(current)
                current = {}
            continue
        if " = " in line:
            key, value = line.split(" = ", 1)
            if key in {"Path", "Folder", "Size", "Attributes"}:
                if key in current:
                    raise ListingError("REFUSE_DUPLICATE_7Z_ENTRY_FIELD")
                current[key] = value
    if current:
        items.append(current)
    if not items or len(items) > 10000:
        raise ListingError("REFUSE_UNEXPECTED_7Z_ENTRY_COUNT")
    paths, sql, total_bytes = set(), [], 0
    for item in items:
        path = item.get("Path", "")
        if not path or len(path) > 512 or "\\" in path or path.startswith("/") or re.match(r"^[A-Za-z]:", path):
            raise ListingError("REFUSE_ABSOLUTE_OR_UNSAFE_ARCHIVE_PATH")
        parts = path.split("/")
        if any(segment in ("", ".", "..") or any(ord(c) < 32 for c in segment) for segment in parts):
            raise ListingError("REFUSE_ARCHIVE_PATH_TRAVERSAL")
        if path.casefold() in paths:
            raise ListingError("REFUSE_DUPLICATE_ARCHIVE_ENTRY")
        paths.add(path.casefold())
        if item.get("Folder") == "+" or item.get("Attributes", "").startswith("D"):
            continue
        size = item.get("Size", "")
        if not re.fullmatch(r"[0-9]{1,14}", size):
            raise ListingError("REFUSE_INVALID_ARCHIVE_ENTRY_SIZE")
        total_bytes += int(size)
        if total_bytes > 16_000_000_000:
            raise ListingError("REFUSE_UNREASONABLE_ARCHIVE_EXPANSION")
        if path.lower().endswith(".sql"):
            sql.append({"name": path, "uncompressed_bytes": int(size)})
    if not sql or len(sql) > 40:
        raise ListingError("REFUSE_MISSING_OR_EXCESSIVE_SQL_ENTRIES")
    return {
        "seven_zip_listing_safe": True,
        "archive_entry_count": len(items),
        "sql_entry_count": len(sql),
        "sql_files": sorted(sql, key=lambda x:x["name"]),
        "has_world_named_sql": any("world" in item["name"].lower() for item in sql),
        "has_hotfix_named_sql": any("hotfix" in item["name"].lower() for item in sql),
        "archive_extracted": False,
        "sql_executed": False,
        "worldserver_started": False,
        "retail_client_login_verified": False
    }

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--listing", type=Path, required=True)
    args = parser.parse_args()
    if not args.listing.is_absolute() or args.listing.is_symlink() or not args.listing.is_file():
        raise ListingError("REFUSE_UNTRUSTED_7Z_LISTING_LOCATION")
    result = inspect_text(args.listing.read_text(encoding="utf-8", errors="strict"))
    print(json.dumps(result, sort_keys=True))

if __name__ == "__main__":
    try:
        main()
    except (OSError, UnicodeError, ListingError) as exc:
        raise SystemExit(f"TDB_LISTING_REFUSED: {exc}")
