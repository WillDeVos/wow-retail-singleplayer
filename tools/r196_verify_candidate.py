"""R196 independent exact-source EXE candidate integrity gate. No installation."""
import hashlib
import json
from pathlib import Path
import re
import stat
import sys

ASSET="WoW-Retail-Singleplayer-Native-win-x64.exe"
TAG="v0.3.5-native-preview"

def _is_link_or_reparse(path:Path)->bool:
    """Reject symbolic links and Windows reparse points without following them."""
    try:
        info=path.lstat()
    except OSError:
        return False
    if stat.S_ISLNK(info.st_mode):
        return True
    reparse_flag=getattr(stat,"FILE_ATTRIBUTE_REPARSE_POINT",0x400)
    return bool(getattr(info,"st_file_attributes",0)&reparse_flag)

def verify(path:Path,exact_source_sha:str)->dict:
    if re.fullmatch(r"[a-f0-9]{40}",exact_source_sha) is None:
        raise ValueError("Exact source SHA required")
    if _is_link_or_reparse(path):raise ValueError("Candidate directory cannot be a symbolic link or reparse point")
    if not path.is_dir():raise ValueError("Candidate directory not found")
    entries={item.name:item for item in path.iterdir()}
    if set(entries)!={ASSET,"COPYING","SHA256SUMS","PROVENANCE.json","README-R196.txt"}:
        raise ValueError("Unexpected or missing release-candidate files")
    if any(_is_link_or_reparse(item) or not item.is_file() for item in entries.values()):
        raise ValueError("Release-candidate entries must be regular files without links or reparse points")
    manifest=json.loads(entries["PROVENANCE.json"].read_text(encoding="utf-8-sig"))
    if manifest.get("exact_source_sha")!=exact_source_sha:
        raise ValueError("Candidate source pin mismatches exact hosted CI")
    if manifest.get("version")!=TAG or manifest.get("component")!="WoW-Retail-Singleplayer-Native":
        raise ValueError("Wrong native candidate release channel")
    for key in ("physical_rp6_acceptance_passed","server_commands_executed",
                "real_accounts_modified","apollo_or_sunshine_changed"):
        if manifest.get(key) is not False:
            raise ValueError("Unsafe or false release-candidate provenance: "+key)
    file=entries[ASSET]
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
    lines=entries["SHA256SUMS"].read_text(encoding="ascii").strip().splitlines()
    if lines!=[sha+"  "+ASSET]:
        raise ValueError("Native candidate SHA256SUMS not exact")
    return {"SourceCommit":exact_source_sha,"Version":TAG,
            "NativeWinX64CandidateSha256":sha,"SizeBytes":file.stat().st_size,
            "CandidateOnly":True,"Installed":False,"Released":False,
            "PhysicalRp6Accepted":False}

if __name__=="__main__":
    if len(sys.argv)!=3:raise SystemExit("usage: r196_verify_candidate.py DIRECTORY COMMIT")
    try:
        print(json.dumps(verify(Path(sys.argv[1]),sys.argv[2]),sort_keys=True))
    except (OSError,ValueError,TypeError,KeyError) as exc:
        raise SystemExit("R196_RELEASE_CANDIDATE_REFUSED: "+str(exc))
