"""Owner-local, version-pinned retail snapshot selection. Never handles game bytes over network.

The immutable original client is managed by Battle.net OUTSIDE this vault. A
copy is only eligible after the owner's independent checksum verification.
Version equality is necessary, never sufficient for authenticated gameplay.
"""
from __future__ import annotations

import json
import os
import re
from dataclasses import dataclass
from pathlib import Path
from typing import Optional, Iterable

from launcher.versioning import ServerBuild, compare, load_client, parse_build

SEAL = "VERIFIED_FULL_FILE_SHA256"
VALID_PHASES = {
    "STARTED", "COPYING", "METADATA_CHECK", "FULL_SHA256_IN_PROGRESS",
    SEAL, "FAILED_NOT_ACCEPTED",
}
RECEIPT_NAME = re.compile(r"^(?:R51-snapshot-state|snapshot-[a-zA-Z0-9_-]+)\.json$")
WORKING_DIR = re.compile(r"^(?:retail-|build-)[a-zA-Z0-9._-]{8,90}$")
MAX_RECEIPT_BYTES = 16384


@dataclass(frozen=True)
class Snapshot:
    root: Path
    version: str
    phase: str
    verified: bool
    detail: str
    receipt: Path
    copied_bytes: int
    copied_files: int

    @property
    def executable(self) -> Path:
        return self.root / "_retail_" / "Wow.exe"


@dataclass(frozen=True)
class VaultDecision:
    snapshot: Optional[Snapshot]
    reason: str
    current_version: Optional[str]
    should_preserve_current: bool
    preserve_in_progress: bool


def _is_reparse(path: Path) -> bool:
    if path.is_symlink():
        return True
    is_junction = getattr(path, "is_junction", None)
    return bool(is_junction()) if is_junction else False


def _within(child: Path, parent: Path) -> bool:
    try:
        return child.resolve().is_relative_to(parent.resolve())
    except (OSError, ValueError, RuntimeError):
        return False


def _load_receipt(path: Path, vault: Path, official: Optional[Path]) -> Optional[Snapshot]:
    try:
        if path.stat().st_size > MAX_RECEIPT_BYTES or _is_reparse(path):
            return None
        raw = json.loads(path.read_text(encoding="utf-8-sig"))
        if not isinstance(raw, dict):
            return None
        phase = raw.get("phase")
        if phase not in VALID_PHASES:
            return None
        version = raw.get("source_version")
        if not isinstance(version, str) or parse_build(version) is None:
            return None
        raw_root = raw.get("destination")
        if not isinstance(raw_root, str) or not raw_root.strip():
            return None
        root = Path(raw_root)
        if not root.is_absolute() or not _within(root, vault):
            return None
        if not WORKING_DIR.fullmatch(root.name) or root.resolve() == vault.resolve():
            return None
        if not root.is_dir() or _is_reparse(root):
            return None
        if official is not None and (
            _within(root, official) or _within(official, root)
        ):
            return None
        count = raw.get("verified_files")
        size = raw.get("verified_bytes")
        if not isinstance(count, int) or isinstance(count, bool) or count < 0:
            count = 0
        if not isinstance(size, int) or isinstance(size, bool) or size < 0:
            size = 0
        verified = (
            phase == SEAL
            and raw.get("verified_complete") is True
            and raw.get("safe_for_launcher") is True
            and raw.get("full_copy_independent_from_original_disk") is True
            and count > 0 and size > 0
            and raw.get("source_files", count) == count
            and raw.get("source_bytes", size) == size
        )
        if verified:
            exe = root / "_retail_" / "Wow.exe"
            if not exe.is_file() or _is_reparse(exe):
                verified = False
            else:
                _, observed_version = load_client(str(root))
                if observed_version != version:
                    verified = False
        return Snapshot(
            root=root, version=version, phase=phase, verified=verified,
            detail=str(raw.get("detail", ""))[:180],
            receipt=path, copied_bytes=size, copied_files=count,
        )
    except (OSError, ValueError, TypeError, UnicodeError, json.JSONDecodeError):
        return None


def read_vault(
    vault_root: Path,
    operations_root: Path,
    *,
    official_root: Optional[Path] = None,
) -> tuple[Snapshot, ...]:
    """Fail closed on unknown files, symlinks, receipts escaping the vault."""
    if not vault_root.is_dir() or not operations_root.is_dir():
        return ()
    if _is_reparse(vault_root) or _is_reparse(operations_root):
        return ()
    receipts: list[Snapshot] = []
    for path in sorted(operations_root.iterdir()):
        if not path.is_file() or not RECEIPT_NAME.fullmatch(path.name):
            continue
        receipt = _load_receipt(path, vault_root, official_root)
        if receipt is not None:
            receipts.append(receipt)
    return tuple(receipts)


def choose_client(
    observed_original_version: Optional[str],
    server: Optional[ServerBuild],
    snapshots: Iterable[Snapshot],
) -> VaultDecision:
    """Never select original, unsealed, or unaccepted client/server pair."""
    snaps = tuple(snapshots)
    has_verified_current = any(s.verified and s.version == observed_original_version for s in snaps)
    preserve_pending = any(
        s.version == observed_original_version
        and s.phase in {"STARTED", "COPYING", "METADATA_CHECK", "FULL_SHA256_IN_PROGRESS"}
        for s in snaps
    )
    need_preserve = (
        observed_original_version is not None
        and parse_build(observed_original_version) is not None
        and not has_verified_current
        and not preserve_pending
    )
    if server is None or server.version is None:
        return VaultDecision(None, "Server has no certified client build; preserved copies remain safe.",observed_original_version,need_preserve,preserve_pending)
    candidates = [
        s for s in snaps
        if s.verified and compare(s.version,server).can_launch
    ]
    if candidates:
        selected = sorted(candidates, key=lambda s: (s.root.name,s.receipt.name))[-1]
        if observed_original_version != selected.version:
            reason = (
                f"Original client is {observed_original_version or 'unknown'}; "
                f"preserved {selected.version} matches the certified server. "
                "Launch ONLY the preserved snapshot."
            )
        else:
            reason = f"Preserved {selected.version} matches certified server; original will never be launched."
        return VaultDecision(selected, reason, observed_original_version, need_preserve, preserve_pending)
    if any(s.verified and s.version == server.version for s in snaps):
        reason = "Matching preserved client exists, but authenticated server/loader acceptance is not proven. Cannot launch safely."
    elif preserve_pending:
        reason = "Independent client preservation is still running; a copy cannot be used until all SHA256 hashes pass."
    else:
        reason = f"No checksum-verified preserved client is accepted for server {server.version}; never launch the changing original."
    return VaultDecision(None, reason, observed_original_version, need_preserve, preserve_pending)


def require_snapshot_launch(
    selected_exe: Path,
    vault: Path,
    operations: Path,
    official: Optional[Path],
    server: Optional[ServerBuild],
) -> Snapshot:
    if server is None:
        raise ValueError("An accepted server build receipt is required.")
    for snapshot in read_vault(vault, operations, official_root=official):
        if (
            snapshot.verified
            and selected_exe.resolve() == snapshot.executable.resolve()
            and compare(snapshot.version,server).can_launch
        ):
            return snapshot
    raise ValueError("Refusing to launch unsealed, changing original, or incompatible retail client.")


def standard_windows_play_root() -> Path:
    """Writable play copies never share the immutable archive's volume."""
    if os.name == "nt":
        return Path("C:/WoW-Retail-Singleplayer/WorkingCopies")
    return Path.home() / ".wow-retail-singleplayer" / "working-copies"


def standard_windows_vault_root() -> Path:
    """No unverified fall back to another folder on the source drive."""
    if os.name == "nt":
        return Path("F:/WoW-Retail-Singleplayer/ClientSnapshots")
    return Path.home() / ".wow-retail-singleplayer" / "client-snapshots"


def queue_snapshot_on_windows(source_root: Path, vault_root: Path) -> dict:
    """Only queue isolated scheduled copy. Never copy 140GB inside UI thread."""
    if os.name != "nt":
        raise ValueError("Scheduled Windows owner-client snapshots require Windows.")
    import subprocess
    from shutil import which

    script = Path(__file__).resolve().parents[1] / "tools" / "Preserve-RetailClient.ps1"
    if not script.is_file():
        raise ValueError("Original source-only preservation helper is missing.")
    pwsh = which("pwsh")
    if not pwsh:
        raise ValueError("PowerShell 7 is needed for Windows scheduled client preservation.")
    args = [
        pwsh, "-NoProfile", "-NonInteractive", "-File", str(script),
        "-Mode", "Queue", "-ClientRoot", str(source_root),
        "-VaultRoot", str(vault_root),
    ]
    completed = subprocess.run(
        args, check=False, capture_output=True, text=True, timeout=90,
        creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
    )
    if completed.returncode != 0:
        raise ValueError("Client preservation refused by Windows safety preflight: "+completed.stderr[-500:])
    for line in reversed(completed.stdout.splitlines()):
        line = line.strip()
        if line.startswith("{"):
            try:
                payload=json.loads(line)
            except json.JSONDecodeError:
                continue
            if payload.get("qa") in {
                "CLIENT_SNAPSHOT_TASK_QUEUED",
                "CLIENT_SNAPSHOT_ALREADY_PRESERVED",
                "CLIENT_SNAPSHOT_ALREADY_RUNNING",
                "CLIENT_SNAPSHOT_ALREADY_PRESERVED_OR_RUNNING_R51",
            }:
                return payload
    raise ValueError("Client preservation did not provide an accepted queue receipt.")


def discover_original_client() -> Optional[Path]:
    """Read-only detection. Ambiguous Battle.net installations require selection."""
    if os.name != "nt":
        return None
    roots = [
        Path("C:/Games/World of Warcraft"),
        Path("D:/Games/World of Warcraft"),
        Path(os.environ.get("ProgramFiles(x86)", "C:/Program Files (x86)")) / "World of Warcraft",
        Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "World of Warcraft",
    ]
    found: dict[str, Path] = {}
    for root in roots:
        try:
            if (root / "_retail_" / "Wow.exe").is_file() and not _is_reparse(root):
                found[str(root.resolve()).casefold()] = root
        except (OSError,ValueError):
            continue
    return next(iter(found.values())) if len(found)==1 else None
