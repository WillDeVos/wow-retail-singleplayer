#!/usr/bin/env python3
"""Independent safe source receipt and SHA verification of CI-only RP6 portable candidate."""
import hashlib
import json
import pathlib
import re
import sys

def verify(directory, source_commit):
    root=pathlib.Path(directory)
    expected={
        "WoW-Retail-Singleplayer-R208-RP6-QA.exe",
        "SHA256SUMS",
        "PROVENANCE.json",
        "README-R208-OWNER-QA.txt",
        "RUN-R208-RP6-QA.cmd",
        "COPYING"
    }
    found={p.name for p in root.iterdir()}
    assert found==expected, (found-expected,expected-found)
    for entry in root.iterdir():
        assert entry.is_file() and not entry.is_symlink(),entry
    record=json.loads((root/"PROVENANCE.json").read_text(encoding="utf-8-sig"))
    assert record["source_commit"]==source_commit
    assert re.fullmatch(r"[a-f0-9]{40}",source_commit)
    assert record["portable_qa"] is True
    assert record["isolated_settings"]=="WoW-Retail-Singleplayer-RP6-QA"
    assert record["self_update_allowed"] is False
    assert record["provider_registration_allowed"] is False
    assert record["provider_restart_allowed"] is False
    assert record["installed_or_deployed"] is False
    assert record["physical_rp6_acceptance"] is False
    assert record["original_wpf_dpi_scenarios"]==3
    assert record["original_wpf_screenshots"]==10
    exe=root/"WoW-Retail-Singleplayer-R208-RP6-QA.exe"
    assert exe.stat().st_size>30_000_000
    with exe.open("rb") as f:
        assert f.read(2)==b"MZ"
    digest=hashlib.sha256(exe.read_bytes()).hexdigest()
    assert digest==record["sha256"]
    assert (root/"SHA256SUMS").read_text(encoding="ascii").strip()==(
        digest+"  "+exe.name)
    cmd=(root/"RUN-R208-RP6-QA.cmd").read_text(encoding="utf-8-sig")
    assert '"%~dp0WoW-Retail-Singleplayer-R208-RP6-QA.exe"' in cmd
    assert not any(token in cmd.lower() for token in (
        "schtasks","sc ","reg add","robocopy","copy /y","powershell","del /","shutdown"))
    guidance=(root/"README-R208-OWNER-QA.txt").read_text(encoding="utf-8-sig")
    assert "separate approval" in guidance.lower()
    assert "Do NOT replace" in guidance
    assert "71240" in guidance
    return digest

if __name__=="__main__":
    print("R208_PORTABLE_OWNER_CANDIDATE_SHA256="+verify(sys.argv[1],sys.argv[2]))
