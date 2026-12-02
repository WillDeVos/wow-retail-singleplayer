"""Private per-user launcher preferences: no credentials or game files included."""
from __future__ import annotations

import json
import os
from pathlib import Path


def settings_path() -> Path:
    if os.name == "nt":
        base = Path(os.environ.get("LOCALAPPDATA", str(Path.home())))
    else:
        base = Path.home() / ".config"
    return base / "WoW-Retail-Singleplayer" / "launcher-settings.json"


def load_settings() -> dict:
    file = settings_path()
    try:
        if not file.is_file() or file.stat().st_size > 8192:
            return {}
        data = json.loads(file.read_text(encoding="utf-8"))
        if data.get("schema") != 1:
            return {}
        result = {}
        for key in ("original", "copies", "selected"):
            value = data.get(key)
            if isinstance(value, str) and len(value) < 2048:
                result[key] = value
        return result
    except (OSError, ValueError, UnicodeError, TypeError):
        return {}


def save_settings(*, original: str, copies: str, selected: str = "") -> None:
    data = {"schema": 1, "original": original, "copies": copies,
            "selected": selected}
    path = settings_path()
    path.parent.mkdir(parents=True, exist_ok=True)
    temp = path.with_suffix(".tmp")
    with temp.open("w", encoding="utf-8") as file:
        json.dump(data, file, ensure_ascii=False, indent=2)
        file.write("\n")
        file.flush()
        os.fsync(file.fileno())
    os.replace(temp, path)
