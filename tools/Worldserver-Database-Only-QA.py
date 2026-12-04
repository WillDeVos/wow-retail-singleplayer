#!/usr/bin/env python3
"""Isolated source-built TrinityCore worldserver --update-databases-only acceptance.

DO NOT provide original player data or client assets. Only run from owner-only
disposable GitHub-hosted four-schema QA after original MySQL import+restore.
"""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys

PIN = "2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"
CATEGORIES = ("auth", "characters", "world", "hotfixes")
DATABASE_KEYS = {
    "auth": "LoginDatabaseInfo",
    "characters": "CharacterDatabaseInfo",
    "world": "WorldDatabaseInfo",
    "hotfixes": "HotfixDatabaseInfo",
}

class ProbeRefused(ValueError):
    pass

def config_from_original(template, dest, root, source, run_id, password, socket):
    if not re.fullmatch(r"[0-9]{6,15}", run_id):
        raise ProbeRefused("REFUSE_INVALID_HOSTED_RUN_ID")
    if any(x in password for x in (';', '"', '\n', '\r')) or len(password) != 40:
        raise ProbeRefused("REFUSE_UNSAFE_EPHEMERAL_MYSQL_PASSWORD")
    # The target Worldserver and MySQL run on Linux. pathlib.Path.__str__() on
    # Windows would otherwise put backslashes in a Unix-socket DSN. Validate
    # and render ONE explicit POSIX socket path for all four database entries.
    if not isinstance(socket, Path):
        raise ProbeRefused("REFUSE_UNSAFE_LINUX_SOCKET_PATH")
    socket_path = socket.as_posix()
    if (not socket_path.startswith("/var/lib/mysql/")
            or not socket_path.endswith(".sock")
            or any(part in ("", ".", "..") for part in socket_path.split("/")[1:])
            or any(char in socket_path for char in (';', '"', "'", "\\", "\n", "\r"))
            or any(ord(char) < 32 or ord(char) == 127 for char in socket_path)):
        raise ProbeRefused("REFUSE_UNSAFE_LINUX_SOCKET_PATH")
    values = {}
    for category in CATEGORIES:
        db = f"wowrs_{category}_{run_id}"
        values[DATABASE_KEYS[category]] = f'".;{socket_path};root;{password};{db}"'
    values.update({
        "Updates.EnableDatabases": "15",  # Original source-pinned updater on disposable 4 DBs ONLY
        "DataDir": f'"{root / "empty-owner-assets"}"',
        "LogsDir": f'"{root}"',
        "BindIP": '"127.0.0.1"',
        "WorldServerPort": "24885",
        "SourceDirectory": f'"{source}"',
        "RealmID": "1",
        "Console.Enable": "0",
    })
    counts = dict.fromkeys(values, 0)
    lines = []
    for line in Path(template).read_text(encoding="utf-8").splitlines():
        match = re.match(r"^([A-Za-z][A-Za-z0-9.]*)\s*=", line)
        if match and match.group(1) in values:
            key = match.group(1)
            counts[key] += 1
            line = f"{key} = {values[key]}"
        lines.append(line)
    if any(count != 1 for count in counts.values()):
        raise ProbeRefused("REFUSE_ORIGINAL_PINNED_WORLDSERVER_CONFIG_TEMPLATE_MISMATCH")
    fd = os.open(dest, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
    with os.fdopen(fd, "w", encoding="utf-8") as file:
        file.write("\n".join(lines)+"\n")
    return {"original_template_keys_verified": len(counts)}

def classify_error(logfile):
    text = Path(logfile).read_text(encoding="utf-8", errors="replace")[:1048576].lower()
    categories = {
        "config_or_argument": ("missing configuration", "unknown option", "not recognized"),
        "database_connection": ("can't connect to mysql", "unable to connect", "mysql server has gone away", "access denied"),
        "schema_missing_table": ("unknown table", "table doesn't exist", "doesn't exist", "error 1146"),
        "schema_missing_column": ("unknown column", "error 1054"),
        "schema_migration_failed": ("could not update the", "applying of file", "updatefetcher", "automatic database updates"),
        "database_schema": ("unknown table", "unknown column", "incorrect database", "doesn't exist", "unknown database", "sql error"),
        "owner_assets_missing": ("dbc", "db2", "map data", "unable to find data"),
        "missing_binary_dependency": ("cannot open shared object file", "not found"),
    }
    hits = [label for label, terms in categories.items() if any(term in text for term in terms)]
    errors = sorted(set(re.findall(r"(?:error|errno|code)\s*[:= ]\s*(\d{3,5})", text)))[:12]
    return {"diagnostic_categories": hits or ["redacted_unclassified"],
            "mysql_error_codes": errors,
            "log_contents_exposed": False}

def attest_original_git_revision(value, pinned_source_sha=PIN):
    """Match original first-party cmake/genrev.cmake --short=12 HEAD.

    Dirty source adds '+' in original CMake; source-built QA must be clean.
    Never substitute vague regex or approximate hash match for verified source.
    """
    if not re.fullmatch(r"[a-f0-9]{40}", pinned_source_sha):
        raise ProbeRefused("REFUSE_INVALID_ORIGINAL_SOURCE_PIN")
    if value != pinned_source_sha[:12]:
        raise ProbeRefused("REFUSE_ORIGINAL_WORLDSERVER_DATABASE_VERSION_REVISION_MISMATCH")
    return {"world_database_core_revision_matches_binary": True,
            "original_firstparty_git_hash_length": 12,
            "original_pinned_full_source_hash_verified": True}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--binary", required=True, type=Path)
    parser.add_argument("--template", required=True, type=Path)
    parser.add_argument("--scratch", required=True, type=Path)
    parser.add_argument("--source", required=True, type=Path)
    parser.add_argument("--socket", required=True, type=Path)
    parser.add_argument("--secret", required=True, type=Path)
    parser.add_argument("--run-id", required=True)
    parser.add_argument("--mysql-client-config", required=True, type=Path)
    args = parser.parse_args()
    env = os.environ
    if (env.get("GITHUB_ACTIONS") != "true" or env.get("RUNNER_OS") != "Linux"
        or env.get("GITHUB_REPOSITORY") != "WillDeVos/wow-retail-singleplayer"
        or env.get("GITHUB_ACTOR") != "WillDeVos"
        or env.get("GITHUB_REF") != "refs/heads/main"
        or env.get("GITHUB_RUN_ID") != args.run_id or os.geteuid() == 0):
        raise ProbeRefused("REFUSE_NON_OWNER_NON_STANDARD_HOSTED_WORLDSERVER_DATABASE_QA")
    if not re.fullmatch(r"[0-9]{6,15}", args.run_id):
        raise ProbeRefused("REFUSE_INVALID_HOSTED_RUN_ID")
    home = Path.home().resolve()
    temp = Path(env["RUNNER_TEMP"]).resolve()
    binary, source, root, sock, template, secret = (
        args.binary.resolve(strict=True), args.source.resolve(strict=True),
        args.scratch.resolve(strict=True), args.socket.resolve(strict=True),
        args.template.resolve(strict=True), args.secret.resolve(strict=True))
    if (binary.name != "worldserver" or not binary.is_file() or not os.access(binary, os.X_OK)
        or not binary.is_relative_to(home)
        or not source.is_relative_to(temp)
        or not root.is_relative_to(temp)
        or not sock.is_relative_to("/var/lib/mysql")
        or args.socket.is_symlink() or secret.parent != root
        or secret.stat().st_mode & 0o077 or template.name != "worldserver.conf.dist"
        or (source / "sql/base/dev/DO_NOT_IMPORT_THESE_FILES.txt").is_file() is False):
        raise ProbeRefused("REFUSE_UNTRUSTED_ORIGINAL_SOURCE_BINARY_SOCKET_OR_SECRET")
    pin = subprocess.run(["git", "-C", str(source), "rev-parse", "HEAD"],
                         capture_output=True, text=True, check=True).stdout.strip()
    if pin != PIN:
        raise ProbeRefused("REFUSE_UNPINNED_ORIGINAL_TRINITYCORE_SOURCE")
    password = secret.read_text(encoding="utf-8")
    info = config_from_original(template, root / "worldserver-db-only.conf", root,
                                source, args.run_id, password, sock)
    (root / "empty-owner-assets").mkdir(mode=0o700, exist_ok=False)
    process_env = dict(env)
    process_env.pop("MYSQL_UNIX_PORT", None)  # Original C++ socket option uses explicit path
    process_env["HOME"] = str(root)
    command = [str(binary), "--config", str(root / "worldserver-db-only.conf"),
               "--config-dir", str(root), "--update-databases-only"]
    logfile = root / "worldserver-db-only.log"
    with logfile.open("wb") as stream:
        try:
            result = subprocess.run(command, env=process_env, stdin=subprocess.DEVNULL,
                                    stdout=stream, stderr=subprocess.STDOUT,
                                    timeout=150, check=False)
        except subprocess.TimeoutExpired as exc:
            print(json.dumps({"worldserver_database_only_exit": "timeout",
                              **classify_error(logfile)}, sort_keys=True))
            raise ProbeRefused("REFUSE_ORIGINAL_WORLDSERVER_DATABASE_ONLY_TIMEOUT") from exc
    if result.returncode:
        print(json.dumps({"worldserver_database_only_exit": result.returncode,
                          **classify_error(logfile)}, sort_keys=True))
        raise ProbeRefused("REFUSE_ORIGINAL_WORLDSERVER_DATABASE_ONLY_NONZERO")
    query = "SELECT core_revision FROM wowrs_world_" + args.run_id + ".version LIMIT 1;"
    version = subprocess.run(
        ["mysql", f"--defaults-extra-file={args.mysql_client_config}", "-N", "-e", query],
        capture_output=True, text=True, check=True)
    revision = version.stdout.strip()
    original_revision=attest_original_git_revision(revision)
    print(json.dumps({
        "qa": "SOURCE_PINNED_ORIGINAL_WORLDSERVER_FOUR_DATABASE_ONLY",
        "actual_binary_executed": True,
        "original_source_sha": PIN,
        "four_schema_database_connections_verified": True,
        "database_only_flag_used": True,
        **original_revision,
        "database_migration_automatic": True,
        "migration_source_pin": PIN,
        "only_disposable_schema_migrations": True,
        "mysql_unix_socket_only": True,
        "world_network_listener_started": False,
        "game_world_loaded": False,
        "owner_client_assets_present": False,
        "owner_database_touched": False,
        "retail_client_login_verified": False,
        **info}, sort_keys=True))

if __name__ == "__main__":
    try:
        main()
    except (OSError, UnicodeError, ProbeRefused, subprocess.CalledProcessError) as exc:
        # Never output secret-bearing exception arguments or stdout.
        if isinstance(exc, ProbeRefused):
            raise SystemExit(f"WORLDSERVER_DATABASE_ONLY_REFUSED: {exc}")
        raise SystemExit("WORLDSERVER_DATABASE_ONLY_REFUSED: REDACTED_RUNTIME_FAILURE")
