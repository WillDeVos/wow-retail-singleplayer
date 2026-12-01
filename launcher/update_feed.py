"""Read-only public GitHub Release discovery with strict asset provenance gates."""
from __future__ import annotations
import json
import re
import urllib.error
import urllib.request
from dataclasses import dataclass
from typing import Optional
from urllib.parse import urlparse

REPOSITORY = "WillDeVos/wow-retail-singleplayer"
LATEST_URL = f"https://api.github.com/repos/{REPOSITORY}/releases/latest"
TAG_PATTERN = re.compile(r"^v(\d+)\.(\d+)\.(\d+)$")
ASSET_NAMES = {
    "launcher-windows": "wowrs-launcher-windows-x64.zip",
    "server-windows": "wowrs-server-windows-x64.zip",
    "server-ubuntu": "wowrs-server-ubuntu26.04-x86_64.zip",
    "addons": "wowrs-firstparty-addons.zip",
    "database": "wowrs-database-updates.zip",
}
MAX_BYTES = 2_000_000_000
class UpdateError(ValueError):
    pass

def parse_version(raw: str) -> Optional[tuple[int,int,int]]:
    match = TAG_PATTERN.fullmatch(raw.strip())
    return tuple(map(int,match.groups())) if match else None

@dataclass(frozen=True)
class ReleaseAsset:
    component: str
    name: str
    url: str
    digest: str
    size: int
    release_tag: str

@dataclass(frozen=True)
class PublishedRelease:
    tag: str
    notes: str
    url: str
    assets: tuple[ReleaseAsset, ...]

def _check_download_url(raw: str, tag: str, filename: str) -> None:
    # Only owner-controlled release uploads, never external URLs or redirects
    expected = f"https://github.com/{REPOSITORY}/releases/download/{tag}/{filename}"
    if raw != expected:
        raise UpdateError("Release asset URL is not the exact canonical owner repository path.")

def _parse_release(meta: dict) -> PublishedRelease:
    if meta.get("draft") or meta.get("prerelease"):
        raise UpdateError("Unstable or draft GitHub Release cannot be installed.")
    tag = meta.get("tag_name")
    if not isinstance(tag,str) or not parse_version(tag):
        raise UpdateError("Release version tag is not supported.")
    url = f"https://github.com/{REPOSITORY}/releases/tag/{tag}"
    if meta.get("html_url") != url:
        raise UpdateError("GitHub Release URL did not match canonical public repository.")
    found = []
    observed = set()
    for raw in meta.get("assets",[]):
        name=raw.get("name")
        if name not in ASSET_NAMES.values():
            continue
        if name in observed:
            raise UpdateError("Duplicate release asset names.")
        observed.add(name)
        digest = str(raw.get("digest") or "").lower()
        size = raw.get("size")
        if (not re.fullmatch(r"sha256:[0-9a-f]{64}", digest)
            or not isinstance(size,int) or isinstance(size,bool)
            or not 1 <= size <= MAX_BYTES or raw.get("state") != "uploaded"):
            raise UpdateError("Release asset lacks a trustworthy SHA256 digest, size, or uploaded status.")
        download=raw.get("browser_download_url")
        _check_download_url(download,tag,name)
        component=next(k for k,v in ASSET_NAMES.items() if v==name)
        found.append(ReleaseAsset(component,name,download,digest[7:],size,tag))
    notes=str(meta.get("body") or "")
    return PublishedRelease(tag,notes[:8000],url,tuple(found))

def _read_github_json(url: str, *, opener=None) -> dict | None:
    if url != LATEST_URL:
        raise UpdateError("Only the project's official stable GitHub API endpoint is allowed.")
    request=urllib.request.Request(url,headers={
        "Accept":"application/vnd.github+json",
        "User-Agent":"WoWRetailSingleplayer-UpdateChecker",
        "X-GitHub-Api-Version":"2022-11-28",
    })
    fn=opener or urllib.request.urlopen
    try:
        with fn(request,timeout=12) as response:
            if response.geturl()!=LATEST_URL:
                raise UpdateError("Redirected update metadata is not trusted.")
            raw=response.read(524289)
    except urllib.error.HTTPError as exc:
        if exc.code==404:
            return None
        raise UpdateError("GitHub Releases is currently unavailable (HTTP error).") from None
    except (OSError,TimeoutError,urllib.error.URLError):
        raise UpdateError("Could not check the official public GitHub Releases endpoint.") from None
    if len(raw)>524288:
        raise UpdateError("GitHub Release metadata exceeds safety limit.")
    try:
        meta=json.loads(raw)
    except (json.JSONDecodeError,UnicodeDecodeError):
        raise UpdateError("Invalid GitHub Release metadata.") from None
    if not isinstance(meta,dict):
        raise UpdateError("Invalid GitHub Release metadata object.")
    return meta

def check_updates(installed: dict[str,str] | None = None, *, opener=None) -> tuple[PublishedRelease | None, tuple[ReleaseAsset,...]]:
    """Network GET of GitHub release JSON ONLY; files must use BITS on Windows."""
    meta=_read_github_json(LATEST_URL,opener=opener)
    if meta is None:
        return None,()
    release=_parse_release(meta)
    installed=installed or {}
    pending=[]
    for asset in release.assets:
        previous=installed.get(asset.component)
        if previous is not None:
            v=parse_version(previous)
            if v is None:
                raise UpdateError("Installed component version is invalid; refusing to guess.")
            if v >= parse_version(release.tag):
                continue
        pending.append(asset)
    return release,tuple(pending)

def release_notes_summary(release: PublishedRelease | None, pending: tuple[ReleaseAsset,...]) -> str:
    if release is None:
        return "No published stable GitHub Release exists yet. The launcher will not invent download links."
    status=f"Stable release {release.tag}: {len(pending)} applicable component package(s)."
    if not release.assets:
        status+=" No supported update assets are attached."
    return status+"\n\n"+release.notes[:5000]