#!/usr/bin/env python3
"""Offline, non-invasive TrinityCore/retail build acceptance gate.

Do not infer compatibility by adding a realm build number or SQL auth row.
No network, client assets, credentials, subprocess or filesystem modifications.
"""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PIN_FILE = ROOT / "config/upstream.lock"
FORK_POLICY = ROOT / "config/trinitycore-source.json"
CLIENT_POLICY = ROOT / "config/pinned-retail-client-build.json"
EVIDENCE = ROOT / "config/retail-71240-compatibility.json"


def audit():
    evidence = json.loads(EVIDENCE.read_text(encoding="utf-8"))
    owner_fork = json.loads(FORK_POLICY.read_text(encoding="utf-8"))
    original_client = json.loads(CLIENT_POLICY.read_text(encoding="utf-8"))
    pin_lines = [line.strip() for line in PIN_FILE.read_text(encoding="utf-8").splitlines()
                 if len(line.strip()) == 40 and all(c in "0123456789abcdef" for c in line.strip())]
    if len(pin_lines) != 1:
        raise ValueError("Invalid source pin: refuse a compatibility claim")
    pin = pin_lines[0]
    fork = evidence["fork"]
    client = evidence["target_client"]
    acceptance = evidence["acceptance"]
    if (evidence["schema"] != 1
        or evidence["status"] != "incompatible_unverified"
        or fork["source_sha"] != pin
        or fork["upstream_sha"] != pin
        or owner_fork["pinned_revision"] != pin
        or original_client["approved_pinned_source_sha"] != pin
        or original_client["latest_declared_build"] != fork["current_server_build"]
        or client["build"] != int(client["version"].split(".")[-1])
        or fork["current_server_build"] >= client["build"]
        or fork["auth_base_has_build_71240"]
        or fork["auth_updates_have_build_71240"]
        or fork["auth_windows_x64_key_71240_present"]
        or any(acceptance.values())
        or not evidence["do_not_change_realm_build_without_proof"]):
        raise ValueError("Audit contradicts the pinned, unverified 71240 source evidence")
    return {
        "client_version": client["version"],
        "client_build": client["build"],
        "fork": fork["owner"],
        "source_revision": pin,
        "upstream_and_fork_identical_at_audit": fork["upstream_sha"] == fork["source_sha"],
        "latest_declared_server_build": fork["current_server_build"],
        "builds_match": False,
        "auth_build_metadata_71240": "absent_in_pinned_base_and_updates",
        "client_71240_protocol": "unverified",
        "client_71240_db2_and_data": "unverified",
        "client_71240_login": "unverified",
        "client_71240_in_world": "unverified",
        "launcher_may_prepare_server": evidence["server_preparation_allowed_while_mismatched"],
        "ready_to_launch": False,
        "safe_next": "Obtain actual 71240 build auth metadata/keys, validate opcodes and packet layouts, "
                     "DB2/extractor compatibility, four DBs, isolated bnet/world login and in-world testing. "
                     "Never spoof the realm build or install on the running DELL.",
        "status": "incompatible_unverified",
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Offline TrinityCore 71240 compatibility audit")
    parser.add_argument("--json", action="store_true", help="emit compact machine-readable result")
    args = parser.parse_args()
    result = audit()
    if args.json:
        print(json.dumps(result, sort_keys=True))
    else:
        print("Client:", result["client_version"], "| Pinned server build:", result["latest_declared_server_build"])
        print("Compatibility:", result["status"])
        print("Next:", result["safe_next"])
