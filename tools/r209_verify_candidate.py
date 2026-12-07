"""R209 exact-source standard native self-updater candidate integrity.
Builds a release-metadata PREVIEW ONLY; never publishes or installs."""
import hashlib
import json
from pathlib import Path
import re
import sys

ASSET="WoW-Retail-Singleplayer-Native-win-x64.exe"
TAG="v0.3.14-native-preview"
def verify(folder:Path,sha:str):
    if re.fullmatch(r"[a-f0-9]{40}",sha) is None:
        raise ValueError("Exact source SHA required")
    if not folder.is_dir():raise ValueError("No candidate directory")
    manifest=json.loads((folder/"PROVENANCE.json").read_text(encoding="utf-8-sig"))
    preview=json.loads((folder/"RELEASE-METADATA-PREVIEW.json").read_text(encoding="utf-8-sig"))
    if manifest.get("exact_source_sha")!=sha or preview.get("source_commit")!=sha:
        raise ValueError("Source SHA mismatch")
    if manifest.get("component")!="WoW-Retail-Singleplayer-Native" or manifest.get("version")!=TAG:
        raise ValueError("Wrong standard native channel")
    for key in ("physical_rp6_acceptance_passed","server_commands_executed",
                "real_accounts_modified","apollo_or_sunshine_changed"):
        if manifest.get(key) is not False:raise ValueError("False provenance "+key)
    for key in ("publish_authorized","github_release_created","installed_on_owner",
                "apollo_sunshine_mutation","original_71240_login_verified"):
        if preview.get(key) is not False:raise ValueError("False release status "+key)
    if preview.get("preserves_executable_path") is not True:
        raise ValueError("Installed EXE path not preserved")
    if (preview.get("schema"),preview.get("release_tag"),preview.get("asset_name"),
        preview.get("component"),preview.get("platform"),
        preview.get("native")) != (1,TAG,ASSET,"Launcher","Windows",
           "standard-win-x64-wpf-net10-self-updater"):
        raise ValueError("GitHub update metadata contract mismatch")
    exe=folder/ASSET
    if not exe.is_file() or exe.is_symlink() or exe.stat().st_size<1_000_000:
        raise ValueError("Missing or short original native Windows EXE")
    with exe.open("rb") as stream:
        if stream.read(2)!=b"MZ":raise ValueError("Not native Windows executable")
        stream.seek(0)
        hasher=hashlib.sha256()
        for block in iter(lambda:stream.read(1024*1024),b""):
            hasher.update(block)
    digest=hasher.hexdigest()
    if digest!=manifest.get("sha256") or preview.get("github_asset_digest")!="sha256:"+digest:
        raise ValueError("Proposed GitHub release digest mismatch")
    if (folder/"SHA256SUMS").read_text(encoding="ascii").strip()!=digest+"  "+ASSET:
        raise ValueError("Checksum manifest mismatch")
    expected={ASSET,"COPYING","SHA256SUMS","PROVENANCE.json",
              "README-R209.txt","RELEASE-METADATA-PREVIEW.json"}
    if {p.name for p in folder.iterdir()}!=expected:
        raise ValueError("Unexpected or missing prepublication files")
    if not all(p.is_file() and not p.is_symlink() for p in folder.iterdir()):
        raise ValueError("Linked/invalid candidate contents")
    return {"SourceCommit":sha,"Version":TAG,"NativeSha256":digest,
            "Bytes":exe.stat().st_size,"Published":False,"Installed":False,
            "UpdaterCompatibleMetadataPreview":True}
if __name__=="__main__":
    if len(sys.argv)!=3:raise SystemExit("usage: r209_verify_candidate.py DIR EXACT_SHA")
    try:
        print(json.dumps(verify(Path(sys.argv[1]),sys.argv[2]),sort_keys=True))
    except (OSError,ValueError,TypeError,KeyError) as ex:
        raise SystemExit("R209_NATIVE_SELF_UPDATE_REFUSED: "+str(ex))
