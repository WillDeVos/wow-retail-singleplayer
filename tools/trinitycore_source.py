"""First-party read-only fork/upstream commit tracker (never auto-merges game code).

All network calls retrieve public GitHub API *metadata* only. On Windows,
asset/file downloads are performed separately using native BITS.
"""
from __future__ import annotations
import argparse
import json
import os
import re
import sys
import urllib.error
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from typing import Callable

ROOT=Path(__file__).resolve().parents[1]
POLICY=ROOT/"config"/"trinitycore-source.json"
LOCK=ROOT/"config"/"upstream.lock"
API="https://api.github.com"
SHA=re.compile(r"^[0-9a-f]{40}$")
UPSTREAM="TrinityCore/TrinityCore"
FORK="WillDeVos/TrinityCore"

class SourceError(ValueError):
    pass

def read_policy(policy_path:Path=POLICY,lock_path:Path=LOCK)->dict:
    try:
        raw=json.loads(policy_path.read_text(encoding="utf-8"))
        lock_lines=[x.strip() for x in lock_path.read_text(encoding="utf-8").splitlines()
                    if x.strip() and not x.lstrip().startswith("#")]
    except (OSError,ValueError):
        raise SourceError("Cannot read the public TrinityCore fork/source policy.") from None
    if not isinstance(raw,dict) or raw.get("schema")!=1:
        raise SourceError("Unknown source-policy schema.")
    if (raw.get("upstream_repository")!=UPSTREAM
        or raw.get("fork_repository")!=FORK
        or raw.get("upstream_branch")!="master"
        or raw.get("fork_branch")!="master"):
        raise SourceError("Source policy must track TrinityCore master via WillDeVos fork.")
    sha=raw.get("pinned_revision")
    if not isinstance(sha,str) or not SHA.fullmatch(sha) or lock_lines!=[sha]:
        raise SourceError("Pinned fork source must match the one-line upstream.lock commit.")
    if (raw.get("production_auto_upgrade") is not False
        or raw.get("client_compatibility_verified") is not False
        or raw.get("full_server_runtime_verified") is not False):
        raise SourceError("Unverified gameplay or automatic production upgrades forbidden.")
    return raw

def expected_api_path(url:str)->bool:
    return bool(re.fullmatch(
        r"https://api\.github\.com/repos/(TrinityCore/TrinityCore|WillDeVos/TrinityCore)"
        r"(/commits/master|/compare/[0-9a-f]{40}\.\.\.[0-9a-f]{40})?",url
    ))

def read_metadata(url:str,*,opener=None,token:str|None=None)->dict:
    if not expected_api_path(url):
        raise SourceError("Only official upstream and owned-fork API metadata paths allowed.")
    headers={"Accept":"application/vnd.github+json",
             "X-GitHub-Api-Version":"2022-11-28",
             "User-Agent":"WoWRetailSingleplayer-ForkScout"}
    auth=token if token is not None else os.environ.get("GITHUB_TOKEN","")
    if auth:headers["Authorization"]="Bearer "+auth
    req=urllib.request.Request(url,headers=headers)
    fetch=opener or urllib.request.urlopen
    try:
        with fetch(req,timeout=12) as res:
            if res.geturl()!=url:
                raise SourceError("Unexpected redirected GitHub API metadata.")
            data=res.read(131073)
    except (OSError,TimeoutError,urllib.error.URLError):
        raise SourceError("Official public GitHub fork status could not be checked.") from None
    if len(data)>131072:
        raise SourceError("GitHub metadata exceeds safety size limit.")
    try:value=json.loads(data)
    except (UnicodeError,ValueError):
        raise SourceError("Invalid official GitHub metadata.") from None
    if not isinstance(value,dict):
        raise SourceError("GitHub metadata response was not a JSON object.")
    return value

@dataclass(frozen=True)
class ForkStatus:
    pinned: str
    upstream_head: str
    fork_head: str
    upstream_ahead: int
    upstream_relation: str
    fork_relation: str
    fork_is_official: bool
    candidate_available: bool
    fork_sync_available: bool
    action: str

    def to_dict(self)->dict:
        return self.__dict__.copy()

def _head(meta:dict)->str:
    sha=meta.get("sha")
    if not isinstance(sha,str) or not SHA.fullmatch(sha):
        raise SourceError("GitHub API did not return valid branch SHA.")
    return sha

def _relation(meta:dict,*,base:str,head:str)->tuple[str,int]:
    if base==head:
        return ("identical",0)
    status=meta.get("status")
    ahead=meta.get("ahead_by")
    if status not in ("ahead","behind","diverged","identical") or not isinstance(ahead,int):
        raise SourceError("GitHub history comparison was not trustworthy.")
    if status=="ahead" and ahead>0:
        return(status,ahead)
    if status in ("behind","diverged"):
        return(status,ahead)
    raise SourceError("Unexpected GitHub compare relationship.")

def current_status(policy:dict,*,reader:Callable[[str],dict]=read_metadata)->ForkStatus:
    if policy.get("upstream_repository")!=UPSTREAM or policy.get("fork_repository")!=FORK:
        raise SourceError("Fork policy repositories invalid.")
    repo=reader(f"{API}/repos/{FORK}")
    parent=repo.get("parent")
    real_fork=(repo.get("fork") is True
               and isinstance(parent,dict)
               and parent.get("full_name")==UPSTREAM
               and repo.get("default_branch")=="master"
               and repo.get("full_name")==FORK)
    if not real_fork:
        raise SourceError("Expected owner fork of TrinityCore/master is missing or not linked.")
    fork_sha=_head(reader(f"{API}/repos/{FORK}/commits/master"))
    upstream_sha=_head(reader(f"{API}/repos/{UPSTREAM}/commits/master"))
    pinned=policy["pinned_revision"]
    if upstream_sha==pinned:
        upstream_relation,upstream_ahead=("identical",0)
    else:
        upstream_relation,upstream_ahead=_relation(
            reader(f"{API}/repos/{UPSTREAM}/compare/{pinned}...{upstream_sha}"),
            base=pinned,head=upstream_sha
        )
    if fork_sha==pinned:
        fork_relation="identical"
    else:
        fork_relation,_=_relation(
            reader(f"{API}/repos/{FORK}/compare/{pinned}...{fork_sha}"),
            base=pinned,head=fork_sha
        )
    candidate=(upstream_relation=="ahead" and upstream_ahead>0)
    fork_sync=(fork_sha!=upstream_sha and candidate)
    if upstream_relation in ("behind","diverged") or fork_relation in ("behind","diverged"):
        action=("Unexpected history or fork divergence: HALT promotion, inspect and restore "
                "a known clean source; do not force-push or rewrite public fork history.")
    elif candidate:
        action=("Upstream master advanced. TEST the candidate in hosted CI against both platforms, "
                "review commits and compatible client build, then synchronize fork master and "
                "update the single-player pinned revision with a reviewed change. Do not auto-deploy.")
    elif fork_sha!=upstream_sha:
        action=("Fork differs from upstream despite unchanged pinned source; inspect ownership "
                "and review before any sync.")
    else:
        action=("Fork and upstream master match the pinned approved source. No candidate fix "
                "or upgrade is waiting.")
    return ForkStatus(pinned,upstream_sha,fork_sha,upstream_ahead,
                      upstream_relation,fork_relation,real_fork,candidate,fork_sync,action)

def main(argv=None)->int:
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--json",action="store_true",help="Print source status as machine-readable JSON")
    ap.add_argument("--offline",action="store_true",help="Validate pinned fork policy without network calls")
    ns=ap.parse_args(argv)
    try:
        policy=read_policy()
        if ns.offline:
            result={"policy_valid":True,"pinned_revision":policy["pinned_revision"],
                    "fork":policy["fork_repository"],"upstream":policy["upstream_repository"],
                    "candidate_tested":False}
        else:result=current_status(policy).to_dict()
        if ns.json:print(json.dumps(result,sort_keys=True,indent=2))
        else:
            for k,v in result.items():print(f"{k}: {v}")
        return 0
    except SourceError as e:
        print("UPSTREAM_SOURCE_REFUSED: "+str(e),file=sys.stderr)
        return 2

if __name__=="__main__":
    raise SystemExit(main())
