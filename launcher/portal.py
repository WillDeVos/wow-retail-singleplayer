"""Safe, reversible client portal previews and explicit backups, no binary edits."""
from __future__ import annotations
import hashlib
import re
import shutil
import tempfile
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from tools.setup_wizard import endpoint

class PortalError(ValueError):
    pass

PORTAL = re.compile(r'(?im)^\s*SET\s+portal\s+"[^"\r\n]*"\s*$')
BACKUPROOT = Path.home() / ".wow-retail-singleplayer" / "client-config-backups"

@dataclass(frozen=True)
class PortalResult:
    changed: bool
    backup: Path
    config: Path

def preview(config: Path, address: str, mode: str) -> str:
    allowed = endpoint(address, mode)
    value = f'SET portal "{allowed}"'
    if config.exists():
        body = config.read_bytes().decode("utf-8-sig")
        found = PORTAL.findall(body)
        if len(found) > 1:
            raise PortalError("Multiple portal entries detected. Resolve manually before editing.")
        if found:
            return PORTAL.sub(value, body)
        return body.rstrip("\r\n") + "\n" + value + "\n"
    return value + "\n"

def apply(config: Path, game_dir: Path, address: str, mode: str, *,
          verified: bool, experimental_acknowledged: bool = False,
          backup_root: Path | None = None) -> PortalResult:
    if not verified and not experimental_acknowledged:
        raise PortalError("Version unknown/mismatch: explicit experimental acknowledgement is required.")
    path = config.resolve()
    game = game_dir.resolve()
    if path != game / "WTF" / "Config.wtf":
        raise PortalError("Only the chosen game folder's WTF/Config.wtf may be edited.")
    if not path.is_file():
        raise PortalError("Existing Config.wtf required; launcher never fabricates one.")
    if path.is_symlink() or game.is_symlink():
        raise PortalError("Refusing symbolic-link installation/config.")
    output = preview(path,address,mode)
    original_bytes = path.read_bytes()
    # Preserve the client's existing UTF-8 BOM if present; never silently
    # corrupt non-UTF-8 data with the replacement character.
    new_bytes = (b"\xef\xbb\xbf" if original_bytes.startswith(b"\xef\xbb\xbf") else b"") + output.encode("utf-8")
    if original_bytes == new_bytes:
        return PortalResult(False,path,path)
    target_backup = (backup_root or BACKUPROOT).expanduser().resolve()
    for location in (target_backup,*target_backup.parents):
        if (location / ".git").exists():
            raise PortalError("Never back up private game config inside Git.")
    if game == target_backup or game in target_backup.parents:
        raise PortalError("Never keep private backups inside the game.")
    target_backup.mkdir(parents=True,exist_ok=True)
    label = hashlib.sha256(str(path).encode("utf-8")).hexdigest()[:16]
    stamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    backup = target_backup / f"{label}-{stamp}-Config.wtf.backup"
    if backup.exists():
        raise PortalError("A backup already exists; retry after verifying.")
    backup.write_bytes(original_bytes)
    with tempfile.NamedTemporaryFile(mode="wb",dir=path.parent,
                                     prefix=".portal-",suffix=".tmp",
                                     delete=False) as handle:
        temp = Path(handle.name)
        handle.write(new_bytes)
    try:
        # Atomic file replacement, no game executable patches; backup first.
        temp.replace(path)
    finally:
        temp.unlink(missing_ok=True)
    return PortalResult(True,backup,path)

def restore(config: Path, game_dir: Path, backup: Path) -> None:
    game = game_dir.resolve()
    if config.resolve() != game / "WTF" / "Config.wtf":
        raise PortalError("Restore target isn't the selected client's Config.wtf.")
    backup = backup.resolve()
    if not backup.is_file() or backup.suffix != ".backup":
        raise PortalError("Select an existing .backup created by this application.")
    # Prevent arbitrary file copy via a malicious backup path.
    if not backup.is_relative_to(BACKUPROOT.resolve()):
        raise PortalError("Backup is outside the private launcher backup folder.")
    config.write_bytes(backup.read_bytes())