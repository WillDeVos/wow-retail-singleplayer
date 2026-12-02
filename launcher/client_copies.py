"""Cross-platform, launcher-owned retail-copy manager; no scheduler or shell tasks.

Source is read-only. Copies are private, versioned, independently checksum
verified, resumable, and NEVER automatically deleted or registered in Battle.net.
"""
from __future__ import annotations

import hashlib
import json
import os
import re
import shutil
import stat
import threading
import time
import uuid
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Callable, Optional

from launcher.versioning import load_client, parse_build

SEAL = "VERIFIED_PLAY_COPY"
PHASES = {"COPYING", "PAUSED", "FAILED_NOT_ACCEPTED", SEAL}
STATE_FILE = ".wowrs-copy-state.json"
MANIFEST_FILE = ".wowrs-copy-manifest.jsonl"
STATE_LIMIT = 65536
RESERVE_BYTES = 5 * 1024**3
CHUNK = 8 * 1024**2
COPY_NAME = re.compile(r"^retail-[0-9.]+-[0-9]{8}-[a-f0-9]{8}$")


class CopyError(ValueError):
    pass


class CopyPaused(CopyError):
    pass


@dataclass(frozen=True)
class FileEntry:
    relative: str
    size: int
    mtime_ns: int


@dataclass(frozen=True)
class Inventory:
    source: Path
    version: str
    files: tuple[FileEntry, ...]
    bytes: int

    @property
    def count(self) -> int:
        return len(self.files)


@dataclass(frozen=True)
class Capacity:
    parent: Path
    free: int
    total: int
    required: int
    game_bytes: int
    sufficient: bool
    same_volume: bool


@dataclass(frozen=True)
class CopyProfile:
    root: Path
    version: str
    phase: str
    verified: bool
    done: int
    total: int
    bytes_done: int
    bytes_total: int

    @property
    def exe(self) -> Path:
        return self.root / "_retail_" / "Wow.exe"


def linked(path: Path) -> bool:
    if path.is_symlink():
        return True
    is_junction = getattr(path, "is_junction", None)
    if is_junction and is_junction():
        return True
    try:
        return bool(getattr(path.lstat(), "st_file_attributes", 0) &
                    getattr(stat, "FILE_ATTRIBUTE_REPARSE_POINT", 0x400))
    except OSError:
        return False


def safe_ancestors(path: Path) -> bool:
    item = path.absolute()
    while True:
        if item.exists() and linked(item):
            return False
        if item.parent == item:
            return True
        item = item.parent


def inside(child: Path, parent: Path) -> bool:
    try:
        return child.resolve().is_relative_to(parent.resolve())
    except (OSError, ValueError, RuntimeError):
        return False


def inventory(folder: Path) -> Inventory:
    """Check selected genuine retail tree and gather sizes without reading game bytes."""
    source = Path(folder).expanduser().absolute()
    if not source.is_dir() or not safe_ancestors(source):
        raise CopyError("Select an existing, ordinary World of Warcraft game folder.")
    exe = source / "_retail_" / "Wow.exe"
    if not exe.is_file() or linked(exe) or not (source / "Data").is_dir():
        raise CopyError("Selected folder must contain _retail_/Wow.exe and Data.")
    try:
        actual, version = load_client(str(source))
    except (ValueError, OSError) as exc:
        raise CopyError("Cannot read the installed retail client version.") from exc
    if actual.resolve() != exe.resolve() or not version or not parse_build(version):
        raise CopyError("Retail executable and client metadata versions are unknown or disagree.")
    entries = []
    total = 0
    for current, dirs, names in os.walk(source, followlinks=False):
        root = Path(current)
        if linked(root) or any(linked(root / name) for name in dirs):
            raise CopyError("Retail installation contains linked directories.")
        for name in names:
            file = root / name
            if linked(file) or not file.is_file():
                raise CopyError("Retail installation contains linked or nonregular files.")
            relative = file.relative_to(source).as_posix()
            if relative in {STATE_FILE, MANIFEST_FILE}:
                raise CopyError("Selected source contains copy-management files.")
            info = file.stat()
            entries.append(FileEntry(relative, info.st_size, info.st_mtime_ns))
            total += info.st_size
    if not entries or not total:
        raise CopyError("Retail client contains no files.")
    entries.sort(key=lambda e: e.relative.casefold())
    return Inventory(source, version, tuple(entries), total)


def capacity(plan: Inventory, dest_base: Path) -> Capacity:
    target = Path(dest_base).expanduser().absolute()
    ancestor = target
    while not ancestor.exists():
        if ancestor.parent == ancestor:
            raise CopyError("Selected drive does not exist.")
        ancestor = ancestor.parent
    if not ancestor.is_dir() or not safe_ancestors(target):
        raise CopyError("Destination is not a normal folder; linked paths refused.")
    if inside(target, plan.source) or target == plan.source:
        raise CopyError("The copy destination cannot be inside the Battle.net-managed client.")
    usage = shutil.disk_usage(ancestor)
    if os.name == "nt":
        same = os.path.splitdrive(str(target))[0].casefold() == (
            os.path.splitdrive(str(plan.source))[0].casefold())
    else:
        same = ancestor.stat().st_dev == plan.source.stat().st_dev
    required = plan.bytes + RESERVE_BYTES
    return Capacity(target, usage.free, usage.total, required, plan.bytes,
                    usage.free >= required, same)


def candidates(plan: Inventory) -> tuple[Capacity, ...]:
    """Show physically available choices, sorted by fit, then other drive, then free."""
    roots: list[Path] = []
    if os.name == "nt":
        for letter in "CDEFGHIJKLMNOPQRSTUVWXYZ":
            if Path(f"{letter}:/").is_dir():
                roots.append(Path(f"{letter}:/WoW-Retail-Singleplayer/PlayableClients"))
    else:
        roots.append(Path.home() / "Games" / "WoW-Retail-Singleplayer")
    options = []
    for path in roots:
        try:
            options.append(capacity(plan, path))
        except (CopyError, OSError):
            pass
    return tuple(sorted(options, key=lambda x: (not x.sufficient, x.same_volume, -x.free)))


def _hash_file(file: Path) -> str:
    digest = hashlib.sha256()
    with file.open("rb") as handle:
        for block in iter(lambda: handle.read(CHUNK), b""):
            digest.update(block)
    return digest.hexdigest()


def _atomic_json(path: Path, data: dict) -> None:
    temp = path.with_name(path.name + ".tmp")
    if temp.exists():
        if linked(temp):
            raise CopyError("Unsafe linked temporary copy state.")
        temp.unlink()
    with temp.open("x", encoding="utf-8") as file:
        json.dump(data, file, ensure_ascii=False, sort_keys=True)
        file.write("\n")
        file.flush()
        os.fsync(file.fileno())
    os.replace(temp, path)


def _read_state(root: Path) -> dict:
    file = root / STATE_FILE
    if not file.is_file() or linked(file) or file.stat().st_size > STATE_LIMIT:
        raise CopyError("This copy has no valid launcher receipt.")
    try:
        state = json.loads(file.read_text(encoding="utf-8"))
    except (OSError, UnicodeError, json.JSONDecodeError) as exc:
        raise CopyError("Client copy status is corrupt.") from exc
    if not isinstance(state, dict) or state.get("schema") != 1:
        raise CopyError("Unknown client-copy status schema.")
    if state.get("root") != str(root) or state.get("phase") not in PHASES:
        raise CopyError("Copied files were moved or status is invalid.")
    return state


def _plan_digest(plan: Inventory) -> str:
    digest = hashlib.sha256()
    for entry in plan.files:
        digest.update(json.dumps(
            [entry.relative, entry.size, entry.mtime_ns],
            ensure_ascii=False, separators=(",", ":")).encode("utf-8"))
        digest.update(b"\n")
    return digest.hexdigest()


def _manifest(root: Path) -> dict[str, dict]:
    manifest = root / MANIFEST_FILE
    if not manifest.exists():
        return {}
    if linked(manifest) or manifest.stat().st_size > 64 * 1024**2:
        raise CopyError("Untrusted copy file manifest.")
    records = {}
    with manifest.open("r", encoding="utf-8") as handle:
        for line in handle:
            try:
                entry = json.loads(line)
            except json.JSONDecodeError as exc:
                raise CopyError("Interrupted client copy manifest is corrupt.") from exc
            relative = entry.get("relative")
            if (
                not isinstance(relative, str) or relative in records
                or len(relative) > 1024 or not re.fullmatch(
                    r"[a-f0-9]{64}", str(entry.get("sha256", "")))
            ):
                raise CopyError("Invalid or duplicate client-copy digest record.")
            records[relative] = entry
    return records


def profile(copy_root: Path) -> Optional[CopyProfile]:
    """Accept sealed copies only after manifest, version and count validation."""
    root = Path(copy_root).expanduser().absolute()
    if not root.is_dir() or linked(root) or not COPY_NAME.fullmatch(root.name):
        return None
    try:
        state = _read_state(root)
        version = state.get("version")
        done = state.get("files_done")
        total = state.get("files_total")
        bytes_done = state.get("bytes_done")
        bytes_total = state.get("bytes_total")
        if not isinstance(version, str) or not parse_build(version):
            return None
        if not all(type(v) is int and v >= 0 for v in (done,total,bytes_done,bytes_total)):
            return None
        verified = (
            state["phase"] == SEAL and state.get("verified") is True
            and done == total > 0 and bytes_done == bytes_total > 0
            and re.fullmatch(r"[a-f0-9]{64}", str(state.get("manifest_sha256","")))
            and (root / MANIFEST_FILE).is_file()
            and _hash_file(root / MANIFEST_FILE) == state["manifest_sha256"]
            and len(_manifest(root)) == total
            and (root / "Data").is_dir()
            and (root / "_retail_" / "Wow.exe").is_file()
        )
        if verified:
            _, found = load_client(str(root))
            verified = found == version
        return CopyProfile(root, version, state["phase"], bool(verified),
                           done,total,bytes_done,bytes_total)
    except (CopyError, OSError, TypeError, ValueError):
        return None


def list_copies(destination_base: Path) -> tuple[CopyProfile, ...]:
    parent = Path(destination_base).expanduser().absolute()
    if not parent.is_dir() or not safe_ancestors(parent):
        return ()
    result = []
    for path in sorted(parent.iterdir()):
        if path.is_dir() and COPY_NAME.fullmatch(path.name):
            item = profile(path)
            if item is not None:
                result.append(item)
    return tuple(result)


def new_copy_path(plan: Inventory, dest_base: Path) -> Path:
    check = capacity(plan, dest_base)
    if not check.sufficient:
        raise CopyError("Insufficient free space: need the complete game plus 5 GiB spare.")
    # No extra temporary client directory or forced second full-size archive.
    stamp = datetime.now(timezone.utc).strftime("%Y%m%d")
    return check.parent / f"retail-{plan.version}-{stamp}-{uuid.uuid4().hex[:8]}"


def _notify(callback: Optional[Callable[[dict], None]], state: dict,
            current_bytes: int = 0) -> None:
    if callback:
        callback({
            "phase": state["phase"], "version": state["version"],
            "files_done": state["files_done"], "files_total": state["files_total"],
            "bytes_done": state["bytes_done"] + current_bytes,
            "bytes_total": state["bytes_total"], "copy_root": state["root"],
        })


class _ExclusiveCopy:
    """OS-released cross-process lock, no background Scheduled Task."""
    def __init__(self, path: Path):
        self.path = path
        self.file = None

    def __enter__(self):
        self.file = self.path.open("a+b")
        try:
            if os.name == "nt":
                import msvcrt
                self.file.seek(0)
                self.file.write(b"0")
                self.file.flush()
                self.file.seek(0)
                msvcrt.locking(self.file.fileno(), msvcrt.LK_NBLCK, 1)
            else:
                import fcntl
                fcntl.flock(self.file.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
        except (OSError, IOError) as exc:
            self.file.close()
            raise CopyError("This playable client is already being copied by another launcher.") from exc
        return self

    def __exit__(self, *_):
        try:
            if os.name == "nt":
                import msvcrt
                self.file.seek(0)
                msvcrt.locking(self.file.fileno(), msvcrt.LK_UNLCK, 1)
            else:
                import fcntl
                fcntl.flock(self.file.fileno(), fcntl.LOCK_UN)
        finally:
            self.file.close()


def copy_client(
    plan: Inventory,
    copy_root: Path,
    *,
    resume: bool = False,
    pause: Optional[threading.Event] = None,
    progress: Optional[Callable[[dict], None]] = None,
) -> CopyProfile:
    """Copy, independently digest, pause and resume entirely inside the launcher.

    Caller runs this function in a Python worker THREAD so Tk stays responsive.
    The original client is NEVER opened for writing. A partial copy cannot play.
    """
    root = Path(copy_root).expanduser().absolute()
    if not COPY_NAME.fullmatch(root.name):
        raise CopyError("Refusing a non-versioned game-copy folder.")
    check = capacity(plan, root.parent)
    if not resume and not check.sufficient:
        raise CopyError("Not enough disk space for the complete client plus 5 GiB spare.")
    if not safe_ancestors(root) or inside(root, plan.source) or inside(plan.source, root):
        raise CopyError("Refusing linked or overlapping original/copy directories.")
    if resume:
        if not root.is_dir():
            raise CopyError("There is no partial copy to resume.")
    else:
        root.parent.mkdir(parents=True, exist_ok=True)
        try:
            root.mkdir()
        except FileExistsError as exc:
            raise CopyError("Never overwrite an existing client copy.") from exc

    with _ExclusiveCopy(root / ".wowrs-copy.lock"):
        if resume:
            state = _read_state(root)
            if state["phase"] == SEAL:
                raise CopyError("An already verified client is never copied over.")
            if (
                state.get("source") != str(plan.source)
                or state.get("version") != plan.version
                or state.get("plan_digest") != _plan_digest(plan)
                or state.get("files_total") != plan.count
                or state.get("bytes_total") != plan.bytes
            ):
                raise CopyError("Original client changed since this interrupted copy; preserve it in a NEW folder.")
        else:
            state = {
                "schema": 1, "source": str(plan.source), "root": str(root),
                "version": plan.version, "phase": "COPYING", "verified": False,
                "files_total": plan.count, "bytes_total": plan.bytes,
                "plan_digest": _plan_digest(plan),
                "files_done": 0, "bytes_done": 0,
            }
            _atomic_json(root / STATE_FILE, state)

        entries = _manifest(root)
        expected = {entry.relative: entry for entry in plan.files}
        if not set(entries).issubset(expected):
            raise CopyError("Partial copy manifest contains files outside the original game.")
        state["phase"] = "COPYING"
        state["verified"] = False
        state.pop("manifest_sha256", None)
        done = 0
        done_bytes = 0
        last_report = 0.0

        def write_status():
            _atomic_json(root / STATE_FILE, state)
            _notify(progress, state)

        try:
            for entry in plan.files:
                if pause and pause.is_set():
                    raise CopyPaused("Copy paused; the original and partial copy are preserved.")
                src = plan.source / Path(entry.relative)
                dest = root / Path(entry.relative)
                if not inside(dest, root) or not safe_ancestors(dest.parent):
                    raise CopyError("Refusing escaped client-copy file path.")
                before = src.stat()
                if before.st_size != entry.size or before.st_mtime_ns != entry.mtime_ns:
                    raise CopyError("Battle.net updated the original during copy; do not seal this mixed build.")
                if entry.relative in entries:
                    record = entries[entry.relative]
                    if (
                        record.get("bytes") != entry.size or
                        record.get("mtime_ns") != entry.mtime_ns or
                        not dest.is_file() or linked(dest) or
                        _hash_file(dest) != record.get("sha256") or
                        _hash_file(src) != record.get("sha256")
                    ):
                        raise CopyError("Previously completed file changed; preserve a new version instead.")
                else:
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    if dest.exists() and linked(dest):
                        raise CopyError("Client-copy target is a symlink or junction.")
                    partial = dest.with_name(dest.name + ".wowrs-part")
                    if partial.exists():
                        if linked(partial):
                            raise CopyError("Unexpected linked incomplete game file.")
                        partial.unlink()  # Only an unsealed app-owned temporary file.
                    source_sha = hashlib.sha256()
                    written = 0
                    try:
                        with src.open("rb") as reader, partial.open("xb") as writer:
                            while block := reader.read(CHUNK):
                                if pause and pause.is_set():
                                    raise CopyPaused("Copy paused by player.")
                                source_sha.update(block)
                                writer.write(block)
                                written += len(block)
                                now = time.monotonic()
                                if now - last_report > 0.25:
                                    _notify(progress, state, written)
                                    last_report = now
                            writer.flush()
                            os.fsync(writer.fileno())
                        after = src.stat()
                        if (
                            written != entry.size or after.st_size != entry.size
                            or after.st_mtime_ns != entry.mtime_ns
                        ):
                            raise CopyError("Original client file changed during copying.")
                        digest = source_sha.hexdigest()
                        if _hash_file(partial) != digest:
                            raise CopyError("Copied retail file SHA-256 does not match the original.")
                        shutil.copystat(src, partial)
                        if dest.exists():
                            if _hash_file(dest) != digest:
                                raise CopyError("Existing game-copy file conflicts with source.")
                            partial.unlink()
                        else:
                            os.replace(partial, dest)
                        record = {"relative": entry.relative, "bytes": entry.size,
                                  "mtime_ns": entry.mtime_ns, "sha256": digest}
                        with (root / MANIFEST_FILE).open("a", encoding="utf-8") as handle:
                            handle.write(json.dumps(record, sort_keys=True) + "\n")
                            handle.flush()
                            os.fsync(handle.fileno())
                        entries[entry.relative] = record
                    finally:
                        if partial.exists() and not linked(partial):
                            partial.unlink()
                done += 1
                done_bytes += entry.size
                state["files_done"] = done
                state["bytes_done"] = done_bytes
                write_status()

            # Source may update while copying: refuse a mixed-generation snapshot.
            for entry in plan.files:
                current = (plan.source / Path(entry.relative)).stat()
                if current.st_size != entry.size or current.st_mtime_ns != entry.mtime_ns:
                    raise CopyError("Original client changed before copy was sealed.")
            _, copied_version = load_client(str(root))
            _, original_version = load_client(str(plan.source))
            if copied_version != plan.version or original_version != plan.version:
                raise CopyError("Original/copy game versions disagree at seal time.")
            if len(entries) != plan.count or done_bytes != plan.bytes:
                raise CopyError("Independent retail copy was not fully verified.")
            state["manifest_sha256"] = _hash_file(root / MANIFEST_FILE)
            state["phase"] = SEAL
            state["verified"] = True
            write_status()
        except Exception as exc:
            state["phase"] = "PAUSED" if isinstance(exc, CopyPaused) else "FAILED_NOT_ACCEPTED"
            state["verified"] = False
            state["failure"] = str(exc)[:240]
            write_status()
            raise
    result = profile(root)
    if result is None or not result.verified:
        raise CopyError("Client copy completed but independent receipt validation failed.")
    return result


def require_verified_copy(exe: Path, selected_parent: Path,
                          expected_version: Optional[str] = None) -> CopyProfile:
    """User may change copies, but never start source, partial or outdated binaries."""
    selected = Path(exe).expanduser().absolute()
    for item in list_copies(selected_parent):
        if (
            item.verified and selected == item.exe
            and (expected_version is None or item.version == expected_version)
        ):
            return item
    raise CopyError("Launcher must select a fully verified local playable client copy.")


def discover_originals() -> tuple[Path, ...]:
    """Read-only probes of common installations; the owner can always Browse."""
    if os.name != "nt":
        return ()
    program = Path(os.environ.get("ProgramFiles", "C:/Program Files"))
    x86 = Path(os.environ.get("ProgramFiles(x86)", "C:/Program Files (x86)"))
    guesses = [program / "World of Warcraft", x86 / "World of Warcraft"]
    for letter in "CDEFGHIJKLMNOPQRSTUVWXYZ":
        root = Path(f"{letter}:/")
        if root.is_dir():
            guesses.extend((root/"Games"/"World of Warcraft",
                            root/"World of Warcraft"))
    found = {}
    for folder in guesses:
        try:
            if folder.is_dir() and safe_ancestors(folder) and (
                folder/"_retail_"/"Wow.exe").is_file() and (folder/"Data").is_dir():
                found[str(folder.resolve()).casefold()] = folder
        except (ValueError,OSError):
            continue
    return tuple(found.values())
