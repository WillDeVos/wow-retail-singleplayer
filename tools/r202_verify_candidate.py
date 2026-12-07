"""R196 independent exact-source EXE candidate integrity gate. No installation."""
import hashlib
import json
from pathlib import Path
import re
import sys

ASSET="WoW-Retail-Singleplayer-Native-win-x64.exe"
TAG="v0.3.11-native-preview"

def verify(path:Path,exact_source_sha:str)->dict:
    if re.fullmatch(r"[a-f0-9]{40}",exact_source_sha) is None:
        raise ValueError("Exact source SHA required")
    if not path.is_dir():raise ValueError("Candidate directory not found")
    manifest=json.loads((path/"PROVENANCE.json").read_text(encoding="utf-8-sig"))
    if manifest.get("exact_source_sha")!=exact_source_sha:
        raise ValueError("Candidate source pin mismatches exact hosted CI")
    if manifest.get("version")!=TAG or manifest.get("component")!="WoW-Retail-Singleplayer-Native":
        raise ValueError("Wrong native candidate release channel")
    for key in ("physical_rp6_acceptance_passed","server_commands_executed",
                "real_accounts_modified","apollo_or_sunshine_changed"):
        if manifest.get(key) is not False:
            raise ValueError("Unsafe or false release-candidate provenance: "+key)
    file=path/ASSET
    if not file.is_file() or file.stat().st_size<1000000:
        raise ValueError("Missing or implausibly short original native Windows EXE")
    with file.open("rb") as stream:
        if stream.read(2)!=b"MZ":raise ValueError("Not a native PE EXE")
        stream.seek(0)
        hasher=hashlib.sha256()
        for block in iter(lambda:stream.read(1024*1024),b""):
            hasher.update(block)
    sha=hasher.hexdigest()
    if sha!=manifest.get("sha256"):
        raise ValueError("Native candidate SHA disagrees with provenance")
    lines=(path/"SHA256SUMS").read_text(encoding="ascii").strip().splitlines()
    if lines!=[sha+"  "+ASSET]:
        raise ValueError("Native candidate SHA256SUMS not exact")
    if set(x.name for x in path.iterdir())!={ASSET,"COPYING",
        "SHA256SUMS","PROVENANCE.json","README-R202.txt"}:
        raise ValueError("Unexpected or missing release-candidate files")
    return {"SourceCommit":exact_source_sha,"Version":TAG,
            "NativeWinX64CandidateSha256":sha,"SizeBytes":file.stat().st_size,
            "CandidateOnly":True,"Installed":False,"Released":False,
            "PhysicalRp6Accepted":False}

if __name__=="__main__":
    if len(sys.argv)!=3:raise SystemExit("usage: r202_verify_candidate.py DIRECTORY COMMIT")
    try:
        print(json.dumps(verify(Path(sys.argv[1]),sys.argv[2]),sort_keys=True))
    except (OSError,ValueError,TypeError,KeyError) as exc:
        raise SystemExit("R202_RELEASE_CANDIDATE_REFUSED: "+str(exc))
