"""Version-aware, source-only launcher policy: never patch/proxy/download retail binaries."""
from __future__ import annotations

import ctypes
import json
import re
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Optional

BUILD = re.compile(r"^(?P<major>\d{1,2})\.(?P<minor>\d{1,2})\.(?P<patch>\d{1,2})\.(?P<build>\d{4,8})$")
UPSTREAM_LOCK = "2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"
class LauncherError(ValueError):
    pass

def parse_build(raw: str) -> Optional[tuple[int,int,int,int]]:
    m = BUILD.fullmatch(raw.strip())
    if not m:
        return None
    return tuple(int(m.group(k)) for k in ("major","minor","patch","build"))

def windows_executable_version(path: Path) -> Optional[str]:
    """Get exact executable's Windows VERSIONINFO without executing file."""
    if sys.platform != "win32" or not path.is_file() or path.suffix.lower() != ".exe":
        return None
    import ctypes.wintypes
    ver = ctypes.WinDLL("version", use_last_error=True)
    ver.GetFileVersionInfoSizeW.argtypes = [ctypes.c_wchar_p, ctypes.c_void_p]
    ver.GetFileVersionInfoSizeW.restype = ctypes.c_uint
    size = ver.GetFileVersionInfoSizeW(str(path), None)
    if size < 52 or size > 1_048_576:
        return None
    data = ctypes.create_string_buffer(size)
    ver.GetFileVersionInfoW.argtypes = [ctypes.c_wchar_p, ctypes.c_uint, ctypes.c_uint, ctypes.c_void_p]
    ver.GetFileVersionInfoW.restype = ctypes.c_int
    if not ver.GetFileVersionInfoW(str(path),0,size,data):
        return None
    ptr = ctypes.c_void_p()
    length = ctypes.c_uint(0)
    ver.VerQueryValueW.argtypes = [ctypes.c_void_p, ctypes.c_wchar_p, ctypes.POINTER(ctypes.c_void_p), ctypes.POINTER(ctypes.c_uint)]
    ver.VerQueryValueW.restype = ctypes.c_int
    if not ver.VerQueryValueW(data,"\\",ctypes.byref(ptr),ctypes.byref(length)) or length.value < 52:
        return None
    # VS_FIXEDFILEINFO: signature + struc version + file/product version high/low DWORDs.
    fields = (ctypes.c_uint32 * 13).from_address(ptr.value)
    if fields[0] != 0xFEEF04BD:
        return None
    for high,low in ((2,3),(4,5)):
        value = f"{fields[high]>>16}.{fields[high]&0xFFFF}.{fields[low]>>16}.{fields[low]&0xFFFF}"
        if parse_build(value):
            return value
    return None

@dataclass(frozen=True)
class ServerBuild:
    version: Optional[str]
    source_revision: str
    acceptance_verified: bool
    connection_loader_verified: bool
    server_release: str

def load_server_manifest(path: Path) -> ServerBuild:
    if path.stat().st_size > 32768:
        raise LauncherError("Server manifest is too large.")
    data = json.loads(path.read_text(encoding="utf-8"))
    if data.get("schema") != 1 or data.get("product") != "wow-retail-singleplayer":
        raise LauncherError("Unsupported server manifest schema.")
    rev = str(data.get("upstream_revision", ""))
    if not re.fullmatch(r"[a-f0-9]{40}",rev):
        raise LauncherError("Missing or invalid server source revision.")
    version = data.get("supported_client_version")
    if version is not None and parse_build(version) is None:
        raise LauncherError("Server supported-client version is malformed.")
    return ServerBuild(version,rev,
                       data.get("acceptance_verified") is True,
                       data.get("connection_loader_verified") is True,
                       str(data.get("server_release", "unreleased"))[:80])

@dataclass(frozen=True)
class Compatibility:
    state: str
    message: str
    recommended_action: str
    can_launch: bool
    experimental_allowed: bool

def compare(client_version: Optional[str], server: ServerBuild) -> Compatibility:
    if not client_version or not server.version or not server.acceptance_verified:
        return Compatibility(
            "unknown", "Client/server compatibility is NOT verified. Do not start a modified connection.",
            "Confirm the exact client and server build, or wait for a supported server Release.",
            False, False)
    if parse_build(client_version) != parse_build(server.version):
        client_number = parse_build(client_version)
        server_number = parse_build(server.version)
        if client_number is None or server_number is None:
            return Compatibility("unknown", "Invalid client or supported server build.",
                                 "Verify exact versions from official files and a verified server release.", False, False)
        if client_number > server_number:
            guidance = (
                "Your RETAIL CLIENT is NEWER than this server supports. "
                "Check for a newer verified server release that explicitly supports this client. "
                "If none exists, WAIT for server support; normally you cannot downgrade the Blizzard client. "
                "If you already own another verified compatible installation, you may select it, "
                "but never download or overwrite old Blizzard files. "
                "Updating server binaries alone may require matching database changes and backups."
            )
        else:
            guidance = (
                "Your RETAIL CLIENT is OLDER than the server's supported build. "
                "Use the official Blizzard client updater if compatible and authorized, "
                "or select another already-installed matching client. "
                "A verified older server release is an alternative ONLY if its client and database support match."
            )
        return Compatibility(
            "mismatch",
            f"VERSION MISMATCH: client {client_version} vs supported server {server.version}. "
            "Authentication, world data and gameplay can fail.",
            guidance, False, True)
    if not server.connection_loader_verified:
        return Compatibility(
            "unknown","Build numbers match, but no compatible client connection loader is verified.",
            "Install only a legitimate and independently validated matching connection loader. "
            "The launcher frontend does NOT patch WoW.exe or bypass its authentication.",
            False,False)
    return Compatibility(
        "compatible",f"Client build {client_version} exactly matches the verified server build.",
        "Check the selected compatible connection launcher and your endpoint before playing.",True,False)

def read_retail_build_info(root: Path) -> Optional[str]:
    """Read only the owner's Blizzard .build.info metadata; never modify it."""
    path = root / ".build.info"
    if not path.is_file() or path.stat().st_size > 262144:
        return None
    try:
        lines = path.read_text(encoding="utf-8-sig").splitlines()
    except (OSError, UnicodeError):
        return None
    if len(lines) < 2:
        return None
    columns = [field.split("!",1)[0].strip().lower() for field in lines[0].split("|")]
    if "version" not in columns or "product" not in columns:
        return None
    version_index = columns.index("version")
    product_index = columns.index("product")
    active_index = columns.index("active") if "active" in columns else None
    versions = []
    for line in lines[1:]:
        items = line.split("|")
        if len(items) != len(columns):
            continue
        if items[product_index].strip().lower() != "wow":
            continue
        if active_index is not None and items[active_index].strip() != "1":
            continue
        raw = items[version_index].strip()
        if parse_build(raw):
            versions.append(raw)
    return versions[0] if len(set(versions)) == 1 and versions else None
def load_client(path: str) -> tuple[Path, Optional[str]]:
    from tools.setup_wizard import client_files
    info = client_files(path)
    exe = Path(info["executable"]).resolve()
    metadata = read_retail_build_info(Path(info["client_root"]))
    executable = windows_executable_version(exe)
    # A conflict implies mixed/incomplete patch files: never silently choose one.
    if metadata and executable and parse_build(metadata) != parse_build(executable):
        return exe, None
    return exe, executable or metadata

def choose_matching_client(selected: str, server: ServerBuild) -> Path:
    exe, actual_version = load_client(selected)
    if not actual_version or not server.version or parse_build(actual_version) != parse_build(server.version):
        raise LauncherError("Selected installed client does not match server's supported build.")
    return exe