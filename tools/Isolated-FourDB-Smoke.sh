#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Disposable GitHub-hosted ORIGINAL pinned TrinityCore four-database SQL QA.
# NO player data, owner DELL, retail client, worldserver or persistent databases.
set -Eeuo pipefail
if [[ "$GITHUB_ACTIONS" != true || "$RUNNER_OS" != Linux ||
      "$GITHUB_REPOSITORY" != "WillDeVos/wow-retail-singleplayer" ||
      "$GITHUB_ACTOR" != WillDeVos || "$GITHUB_REF" != refs/heads/main ||
      ! "$GITHUB_RUN_ID" =~ ^[0-9]{6,15}$ || -z "$RUNNER_TEMP" ]]; then
  echo 'REFUSE_NON_OWNER_NON_HOSTED_FOUR_DB_QA' >&2; exit 11
fi
if [[ $# != 2 && $# != 3 ]]; then
  echo 'USAGE_FOUR_DB_SOURCE_AND_OFFICIAL_ARCHIVE' >&2; exit 12
fi
source_dir="$1"
archive="$2"
pin="$(grep -Ex '[0-9a-f]{40}' config/upstream.lock)"
if [[ "$(git -C "$source_dir" rev-parse HEAD)" != "$pin" ||
      ! -f "$source_dir/sql/base/auth_database.sql" ||
      ! -f "$source_dir/sql/base/characters_database.sql" ||
      ! -f "$source_dir/sql/base/dev/DO_NOT_IMPORT_THESE_FILES.txt" ||
      "$(basename "$archive")" != "TDB_full_1210.26091_2026_09_09.7z" ||
      ! -f "$archive" ]]; then
  echo 'REFUSE_UNPINNED_SOURCE_OR_UNVERIFIED_TDB_ARCHIVE' >&2; exit 13
fi
python3 tools/verify_tdb_archive.py --archive "$archive" >/dev/null
work="$(mktemp -d "$RUNNER_TEMP/wowrs-fourdb-$GITHUB_RUN_ID-XXXXXXXX")"
chmod 700 "$work"
datadir="/var/lib/mysql/wowrs-fourdb-$GITHUB_RUN_ID"
if [[ ! -d /var/lib/mysql || -L /var/lib/mysql ||
      -e "$datadir" || -L "$datadir" ]]; then
  echo 'REFUSE_NONEMPTY_OR_LINKED_MYSQL_FOURDB_DATA_DIR' >&2; exit 14
fi
mysql_pid=''
parent_acl_added=0
cleanup() {
  set +e
  if [[ -n "$mysql_pid" ]]; then
    kill "$mysql_pid" 2>/dev/null
    wait "$mysql_pid" 2>/dev/null
  fi
  if [[ "$datadir" =~ ^/var/lib/mysql/wowrs-fourdb-[0-9]{6,15}$ &&
        ! -L "$datadir" && -d "$datadir" ]]; then
    find "$datadir" -xdev -mindepth 1 -delete
    sudo rmdir -- "$datadir"
  fi
  if [[ "$parent_acl_added" == 1 ]]; then
    sudo setfacl -x "u:$(id -un)" /var/lib/mysql
  fi
  if [[ "$work" == "$RUNNER_TEMP"/wowrs-fourdb-"$GITHUB_RUN_ID"-* &&
        -d "$work" && ! -L "$work" ]]; then
    rm -rf -- "$work"
  fi
}
trap cleanup EXIT
for tool in mysqld mysql mysqladmin python3 getfacl setfacl 7z; do
  command -v "$tool" >/dev/null || { echo 'MISSING_DISPOSABLE_FOUR_DB_TOOL' >&2; exit 15; }
done
if sudo getfacl -cp /var/lib/mysql | grep -Eq "^user:$(id -un):"; then
  echo 'REFUSE_EXISTING_MYSQL_PARENT_USER_ACL' >&2; exit 16
fi
sudo setfacl -m "u:$(id -un):--x" /var/lib/mysql
parent_acl_added=1
test -x /var/lib/mysql
sudo install -d -m 0700 -o "$(id -un)" -g "$(id -gn)" -- "$datadir"
test -d "$datadir" && test -w "$datadir"
test "$(stat -c '%u' "$datadir")" -eq "$(id -u)"
test -z "$(find "$datadir" -mindepth 1 -maxdepth 1 -print -quit)"
mysqld --no-defaults --initialize-insecure --datadir="$datadir" \
  --user="$(id -un)" --log-error="$datadir/initialize.log" >"$work/initialize.stderr" 2>&1 ||
  { echo 'ISOLATED_FOURDB_MYSQL_INITIALIZATION_FAILED' >&2; exit 20; }
mysqld --no-defaults --datadir="$datadir" --socket="$datadir/mysql.sock" \
  --pid-file="$datadir/mysql.pid" --skip-networking --max-allowed-packet=268435456 \
  --innodb-buffer-pool-size=268435456 --log-error="$datadir/mysql.log" >"$work/mysql.stderr" 2>&1 &
mysql_pid=$!
ok=0
for attempt in $(seq 1 80); do
  if mysqladmin --no-defaults --protocol=socket --socket="$datadir/mysql.sock" -uroot ping >/dev/null 2>&1; then
    ok=1; break
  fi
  kill -0 "$mysql_pid" 2>/dev/null || break
  sleep .25
done
[[ "$ok" == 1 ]] || { echo 'ISOLATED_FOURDB_MYSQL_NOT_RUNNING' >&2; exit 21; }
python3 - "$work/root.secret" <<'PYTHON'
import os,secrets,sys
value=''.join(secrets.choice('abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789') for _ in range(40))
fd=os.open(sys.argv[1],os.O_CREAT|os.O_EXCL|os.O_WRONLY,0o600)
with os.fdopen(fd,'w') as stream:
    stream.write(value)
PYTHON
rootpass="$(cat "$work/root.secret")"
printf "ALTER USER 'root'@'localhost' IDENTIFIED BY '%s';\n" "$rootpass" |
  mysql --no-defaults --protocol=socket --socket="$datadir/mysql.sock" -uroot >/dev/null
printf '[client]\nuser=root\npassword=%s\nsocket=%s\n' "$rootpass" "$datadir/mysql.sock" > "$work/mysql-client.cnf"
chmod 600 "$work/mysql-client.cnf"
unset rootpass
for category in auth characters world hotfixes; do
  db="wowrs_"$category"_"$GITHUB_RUN_ID
  [[ "$db" =~ ^wowrs_(auth|characters|world|hotfixes)_[0-9]{6,15}$ ]] ||
    { echo 'REFUSE_UNSAFE_FOURDB_SCHEMA_NAME' >&2; exit 22; }
  mysql --defaults-extra-file="$work/mysql-client.cnf" -e \
    "CREATE DATABASE $db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" >/dev/null
done
# Only original pinned base schemas; NEVER import the source's sql/base/dev files.
mysql --defaults-extra-file="$work/mysql-client.cnf" "wowrs_auth_$GITHUB_RUN_ID" \
  < "$source_dir/sql/base/auth_database.sql" >"$work/auth-import.log" 2>&1 ||
  { echo 'PINNED_AUTH_SQL_IMPORT_FAILED' >&2; exit 23; }
mysql --defaults-extra-file="$work/mysql-client.cnf" "wowrs_characters_$GITHUB_RUN_ID" \
  < "$source_dir/sql/base/characters_database.sql" >"$work/characters-import.log" 2>&1 ||
  { echo 'PINNED_CHARACTERS_SQL_IMPORT_FAILED' >&2; exit 24; }
# Stream two SHA-verified ORIGINAL public upstream compressed SQL files into
# isolated MySQL. No extracted .sql files or source DB content is persisted.
report_sql_error() {
  python3 - "$1" <<'PYTHON'
import json,re,sys
from pathlib import Path
p=Path(sys.argv[1])
data=p.read_text(encoding="utf-8",errors="replace")[:32768] if p.is_file() else ""
print(json.dumps({"mysql_error_codes":sorted(set(re.findall(r"ERROR ([0-9]{3,5})",data)))[:12],
                  "sql_error_output_redacted":True},sort_keys=True))
PYTHON
}
set +e
7z x -so "$archive" TDB_full_world_1210.26091_2026_09_09.sql 2>"$work/7z-world.stderr" |
  mysql --defaults-extra-file="$work/mysql-client.cnf" --max-allowed-packet=256M \
  "wowrs_world_$GITHUB_RUN_ID" >"$work/world-import.log" 2>&1
world_result=$?
set -e
if [[ "$world_result" != 0 ]]; then
  report_sql_error "$work/world-import.log"
  echo 'OFFICIAL_WORLD_SQL_STREAM_IMPORT_FAILED' >&2; exit 25
fi
set +e
7z x -so "$archive" TDB_full_hotfixes_1210.26091_2026_09_09.sql 2>"$work/7z-hotfix.stderr" |
  mysql --defaults-extra-file="$work/mysql-client.cnf" --max-allowed-packet=256M \
  "wowrs_hotfixes_$GITHUB_RUN_ID" >"$work/hotfix-import.log" 2>&1
hotfix_result=$?
set -e
if [[ "$hotfix_result" != 0 ]]; then
  report_sql_error "$work/hotfix-import.log"
  echo 'OFFICIAL_HOTFIX_SQL_STREAM_IMPORT_FAILED' >&2; exit 26
fi
python3 - "$work/mysql-client.cnf" "$GITHUB_RUN_ID" <<'PYTHON'
import json,re,subprocess,sys
config,runid=sys.argv[1:]
assert re.fullmatch(r"[0-9]{6,15}",runid)
result={}
for category in ("auth","characters","world","hotfixes"):
    db=f"wowrs_{category}_{runid}"
    query=f"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='{db}';"
    proc=subprocess.run(["mysql",f"--defaults-extra-file={config}","-N","-e",query],
                        capture_output=True,text=True,check=True)
    count=int(proc.stdout.strip())
    if count < (30 if category in ("world","hotfixes") else 10):
        raise SystemExit("REFUSE_EMPTY_OR_INCOMPLETE_OFFICIAL_"+category.upper()+"_DATABASE")
    result[category+"_tables"]=count
print(json.dumps({"qa":"DISPOSABLE_ORIGINAL_FOURDB_SQL_IMPORT","schema_counts":result,
                  "source_pin":"2ce3ec2216f642850f1aa6c9a7a93c99f07666e9",
                  "official_tdb_asset_sha256":"fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5",
                  "mysql_socket_only":True,"network_exposure":False,
                  "sql_files_extracted":False,"owner_database_touched":False,
                  "worldserver_started":False,"retail_client_login_verified":False},
                  sort_keys=True))
PYTHON
echo 'Original pinned auth/characters + verified official full world/hotfix SQL: all four isolated disposable MySQL schemas imported; no server or client.' >> "$GITHUB_STEP_SUMMARY"

# R41: exercise true logical BACKUP AND RESTORE of each new disposable database.
# These dump files NEVER leave the runner; no existing DELL/player data exists here.
command -v mysqldump >/dev/null || { echo 'MISSING_REAL_MYSQL_DUMP_CLIENT' >&2; exit 28; }
for category in auth characters world hotfixes; do
  from_db="wowrs_"$category"_"$GITHUB_RUN_ID
  restore_db="wowrs_restore_"$category"_"$GITHUB_RUN_ID
  [[ "$restore_db" =~ ^wowrs_restore_(auth|characters|world|hotfixes)_[0-9]{6,15}$ ]] ||
    { echo 'REFUSE_UNSAFE_RESTORE_DATABASE_NAME' >&2; exit 29; }
  dump="$work/$category.sql"
  mysqldump --defaults-extra-file="$work/mysql-client.cnf" --single-transaction \
    --routines --events --triggers --hex-blob --set-gtid-purged=OFF \
    --max-allowed-packet=256M "$from_db" > "$dump" 2>"$work/$category-backup.stderr" ||
    { echo "FOURDB_LOGICAL_BACKUP_FAILED_$category" >&2; exit 30; }
  test -s "$dump" || { echo "FOURDB_EMPTY_BACKUP_$category" >&2; exit 31; }
  sha256sum "$dump" > "$work/$category.sha256"
  (cd "$work" && sha256sum -c "$category.sha256") >/dev/null
  mysql --defaults-extra-file="$work/mysql-client.cnf" -e \
    "CREATE DATABASE $restore_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" >/dev/null
  mysql --defaults-extra-file="$work/mysql-client.cnf" --max-allowed-packet=256M \
    "$restore_db" < "$dump" >"$work/$category-restore.log" 2>&1 ||
    { report_sql_error "$work/$category-restore.log"; echo "FOURDB_LOGICAL_RESTORE_FAILED_$category" >&2; exit 32; }
done
# Independent restored structure and nonempty ACTUAL data parity samples.
python3 - "$work/mysql-client.cnf" "$GITHUB_RUN_ID" <<'PYTHON'
import json,re,subprocess,sys
config,runid=sys.argv[1:]
assert re.fullmatch(r"[0-9]{6,15}",runid)
def mysql(query):
    proc=subprocess.run(["mysql",f"--defaults-extra-file={config}","-N","-B","-e",query],
                        capture_output=True,text=True,check=True)
    return proc.stdout.strip()
receipt={}
for category in ("auth","characters","world","hotfixes"):
    original=f"wowrs_{category}_{runid}"
    restored=f"wowrs_restore_{category}_{runid}"
    query=lambda db:f"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='{db}';"
    count_a=int(mysql(query(original)))
    count_b=int(mysql(query(restored)))
    if count_a!=count_b or count_a < (30 if category in ("world","hotfixes") else 10):
        raise SystemExit("REFUSE_RESTORED_TABLE_COUNT_MISMATCH_"+category.upper())
    select=(f"SELECT TABLE_NAME FROM information_schema.tables WHERE TABLE_SCHEMA='{original}' "
            "AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_ROWS DESC,TABLE_NAME ASC LIMIT 6;")
    sample=[x for x in mysql(select).splitlines() if x]
    if len(sample)<1 or any(not re.fullmatch(r"[A-Za-z0-9_]+",x) for x in sample):
        raise SystemExit("REFUSE_UNSAFE_RESTORED_SAMPLE_TABLE_NAME")
    for table in sample:
        # Exact COUNT(*) of high-cardinality tables, NOT approximate TABLE_ROWS.
        before=int(mysql(f"SELECT COUNT(*) FROM {original}.{table};"))
        after=int(mysql(f"SELECT COUNT(*) FROM {restored}.{table};"))
        if before!=after:
            raise SystemExit("REFUSE_RESTORED_DATA_ROW_MISMATCH_"+category.upper())
    receipt[category]={"table_count":count_b,"sampled_exact_row_count_tables":len(sample)}
print(json.dumps({"qa":"DISPOSABLE_ORIGINAL_FOURDB_BACKUP_RESTORE",
                  "backup_sha256_verified":True,
                  "all_four_restored_separately":True,
                  "restored_schema_and_sampled_data_parity":receipt,
                  "source_pin":"2ce3ec2216f642850f1aa6c9a7a93c99f07666e9",
                  "mysql_socket_only":True,"network_exposure":False,
                  "owner_database_touched":False,"worldserver_started":False,
                  "retail_client_login_verified":False},sort_keys=True))
PYTHON
echo 'Four original isolated MySQL schemas backed up with local SHA256, restored to four separate ephemeral schemas, and verified for tables plus exact sampled row parity; no owner database touched.' >> "$GITHUB_STEP_SUMMARY"
if [[ $# == 3 ]]; then
  bin_dir="$3"
  test -x "$bin_dir/bin/worldserver" ||
    { echo 'REFUSE_MISSING_ORIGINAL_SOURCE_BUILT_WORLDSERVER' >&2; exit 33; }
  test -f "$bin_dir/config/worldserver.conf.dist" ||
    { echo 'REFUSE_MISSING_ORIGINAL_PINNED_WORLDSERVER_CONFIG' >&2; exit 34; }
  python3 tools/Worldserver-Database-Only-QA.py     --binary "$bin_dir/bin/worldserver"     --template "$bin_dir/config/worldserver.conf.dist"     --scratch "$work" --source "$source_dir"     --socket "$datadir/mysql.sock" --secret "$work/root.secret"     --mysql-client-config "$work/mysql-client.cnf" --run-id "$GITHUB_RUN_ID"
  echo 'Original source-built worldserver --update-databases-only exited successfully against all four private restored-capable databases; no game world or client started.' >> "$GITHUB_STEP_SUMMARY"
  # R46: ALSO back up and restore the POST-source-migration state, not only
  # pre-migration R41 snapshots. The original source-binary revision check
  # above MUST succeed before these writes are attempted.
  python3 tools/Verify-Migrated-FourDB-Restore.py     --run-id "$GITHUB_RUN_ID" --scratch "$work" --mysql-client-config "$work/mysql-client.cnf"
  echo 'POST-migration independent four-schema MySQL logical backups, SHA256 and all sampled row parity verified; no owner database touched.' >> "$GITHUB_STEP_SUMMARY"
fi
