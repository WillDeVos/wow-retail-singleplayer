#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Disposable AUTH-only acceptance on FREE native Ubuntu GitHub-hosted runner.
# No user/production database, account creation, Blizzard data or worldserver.
set -Eeuo pipefail
if [[ "$(printenv GITHUB_ACTIONS)" != true || "$(printenv RUNNER_OS)" != Linux ||
      "$(printenv GITHUB_REPOSITORY)" != "WillDeVos/wow-retail-singleplayer" || "$(id -u)" == 0 ]]; then
  echo "REFUSE_AUTH_QA_OUTSIDE_STANDARD_UNPRIVILEGED_GITHUB_UBUNTU" >&2; exit 10
fi
if [[ $# != 2 ]]; then echo "NEED_PINNED_BIN_AND_SOURCE_DIR" >&2; exit 11; fi
bin_dir="$(realpath -e -- "$1")"
source_dir="$(realpath -e -- "$2")"
temp="$(realpath -e -- "$RUNNER_TEMP")"
home="$(realpath -e -- "$HOME")"
case "$bin_dir/" in "$home/"*) ;; *) echo "REFUSE_UNVERIFIED_QA_BINARY_DIR" >&2; exit 12;; esac
case "$source_dir/" in "$temp/"*) ;; *) echo "REFUSE_NONPRIVATE_SOURCE_DIR" >&2; exit 13;; esac
pin="$(grep -Ex '[0-9a-f]{40}' "$GITHUB_WORKSPACE/config/upstream.lock")"
if [[ "$(git -C "$source_dir" rev-parse HEAD)" != "$pin" ||
      ! -x "$bin_dir/bin/bnetserver" || ! -f "$source_dir/sql/base/auth_database.sql" ||
      ! -f "$source_dir/sql/base/characters_database.sql" ||
      ! -f "$source_dir/sql/base/dev/DO_NOT_IMPORT_THESE_FILES.txt" ||
      ! -f "$bin_dir/config/bnetserver.conf.dist" ]]; then
  echo "REFUSE_SOURCE_PIN_OR_REAL_BINARY_MISMATCH" >&2; exit 14
fi
for tool in mysqld mysql mysqladmin openssl python3 getfacl setfacl; do
  command -v "$tool" >/dev/null || { echo "REQUIRED_NATIVE_MYSQL_OR_TLS_BINARY_MISSING" >&2; exit 15; }
done
root="$(mktemp -d "$RUNNER_TEMP/wowrs-auth-qa-XXXXXXXX")"
chmod 700 "$root"
# Unique private MySQL scratch child under standard distro data area,
# only on a DISPOSABLE GitHub-hosted runner; no owner host data touched.
mysql_datadir="/var/lib/mysql/wowrs-auth-qa-$GITHUB_RUN_ID"
if [[ ! "$GITHUB_RUN_ID" =~ ^[0-9]{6,15}$ || ! -d /var/lib/mysql ||
      -L /var/lib/mysql || -e "$mysql_datadir" || -L "$mysql_datadir" ]]; then
  echo "REFUSE_NONISOLATED_DISPOSABLE_MYSQL_DATA_DIRECTORY" >&2; exit 16
fi
parent_acl_added=0
mysqld_pid=''
bnet_pid=''
cleanup() {
  set +e
  if [[ -n "$bnet_pid" ]]; then kill "$bnet_pid" 2>/dev/null; wait "$bnet_pid" 2>/dev/null; fi
  if [[ -n "$mysqld_pid" ]]; then kill "$mysqld_pid" 2>/dev/null; wait "$mysqld_pid" 2>/dev/null; fi
  if [[ "$mysql_datadir" =~ ^/var/lib/mysql/wowrs-auth-qa-[0-9]{6,15}$ &&
        ! -L "$mysql_datadir" && -d "$mysql_datadir" ]]; then
    find "$mysql_datadir" -xdev -mindepth 1 -delete
    sudo rmdir -- "$mysql_datadir"
  fi
  # Undo ONLY the ACL entry this disposable test added to its parent.
  if [[ "$parent_acl_added" == 1 ]]; then
    sudo setfacl -x "u:$(id -un)" /var/lib/mysql
  fi
  rm -rf -- "$root"
}
trap cleanup EXIT
# Refuse to alter a preexisting named ACL. Grant only execute/traverse to
# the current hosted runner user, not read/list or write on the parent.
if sudo getfacl -cp /var/lib/mysql | grep -Eq "^user:$(id -un):"; then
  echo "REFUSE_EXISTING_MYSQL_PARENT_USER_ACL" >&2; exit 17
fi
sudo setfacl -m "u:$(id -un):--x" /var/lib/mysql
parent_acl_added=1
test -x /var/lib/mysql || { echo "MYSQL_PARENT_TRAVERSE_NOT_GRANTED" >&2; exit 18; }
# Elevated mkdir/rmdir ONLY for a uniquely named child on ephemeral GitHub runner.
sudo install -d -m 0700 -o "$(id -un)" -g "$(id -gn)" -- "$mysql_datadir"
test -d "$mysql_datadir" && test -w "$mysql_datadir"
test "$(stat -c '%u' "$mysql_datadir")" -eq "$(id -u)"
test -z "$(find "$mysql_datadir" -mindepth 1 -maxdepth 1 -print -quit)"
mysqld --no-defaults --initialize-insecure --datadir="$mysql_datadir" --user="$(id -un)" \
  --log-error="$mysql_datadir/mysql-init.log" >"$root/mysql-init.stderr" 2>&1 ||
  {
    # Never print raw logs: private logs may contain paths or runtime configuration.
    # Emit only numeric MySQL error IDs and fixed, nonsecret category labels.
    python3 - "$mysql_datadir/mysql-init.log" "$root/mysql-init.stderr" <<'PYMYSQL'
import json,re,sys
from pathlib import Path
data="\n".join(Path(x).read_text(encoding="utf-8",errors="replace")[:32768]
    for x in sys.argv[1:] if Path(x).is_file()).lower()
codes=sorted(set(re.findall(r"\[my-(\d{6})\]",data)))[:12]
labels={
 "filesystem_permission_or_confinement":("permission denied","apparmor","operation not permitted","access denied"),
 "data_directory_not_empty":("data directory has files","data directory exists"),
 "filesystem_write_failed":("cannot create","can't create","cannot write"),
 "unknown_mysql_option":("unknown option","unknown variable"),
 "missing_runtime_resource":("no such file or directory","not found","cannot open"),
}
categories=[key for key,terms in labels.items() if any(term in data for term in terms)]
print(json.dumps({"mysql_init_error_ids":codes,"mysql_init_categories":categories or ["other_redacted"],"raw_logs_exposed":False},sort_keys=True))
PYMYSQL
    echo "ISOLATED_MYSQL_INIT_FAILED" >&2
    exit 20
  }
mysqld --no-defaults --datadir="$mysql_datadir" --socket="$mysql_datadir/mysql.sock" \
  --pid-file="$mysql_datadir/mysql.pid" --bind-address=127.0.0.1 --port=33077 \
  --skip-name-resolve --log-error="$mysql_datadir/mysql.log" >/dev/null 2>&1 &
mysqld_pid=$!
ok=0
for attempt in $(seq 1 50); do
  if mysqladmin --no-defaults --protocol=socket --socket="$mysql_datadir/mysql.sock" -uroot ping >/dev/null 2>&1; then ok=1; break; fi
  kill -0 "$mysqld_pid" 2>/dev/null || break
  sleep .3
done
[[ "$ok" == 1 ]] || { echo "ISOLATED_MYSQL_NOT_RUNNING" >&2; exit 21; }
python3 - "$root" <<'PY'
import os,secrets,sys
from pathlib import Path
for name in ('root','app'):
    value=''.join(secrets.choice('abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789') for _ in range(40))
    path=Path(sys.argv[1])/(name+'.secret')
    fd=os.open(path,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600)
    with os.fdopen(fd,'w') as stream:stream.write(value)
PY
rootpass="$(cat "$root/root.secret")"
apppass="$(cat "$root/app.secret")"
printf "ALTER USER 'root'@'localhost' IDENTIFIED BY '%s';\n" "$rootpass" |
  mysql --no-defaults --protocol=socket --socket="$mysql_datadir/mysql.sock" -uroot >/dev/null
cat > "$root/mysql-root.cnf" <<EOF
[client]
user=root
password=$rootpass
socket=$mysql_datadir/mysql.sock
EOF
chmod 600 "$root/mysql-root.cnf"
unset rootpass
db="wowrs_auth_$GITHUB_RUN_ID"
[[ "$db" =~ ^wowrs_auth_[0-9]{6,15}$ ]] ||
  { echo "UNSAFE_TEMP_AUTH_SCHEMA" >&2; exit 22; }
printf "CREATE DATABASE \`%s\` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci; CREATE USER 'wowrsqa'@'127.0.0.1' IDENTIFIED BY '%s'; GRANT ALL PRIVILEGES ON \`%s\`.* TO 'wowrsqa'@'127.0.0.1';\n" "$db" "$apppass" "$db" |
  mysql --defaults-extra-file="$root/mysql-root.cnf" >/dev/null
mysql --defaults-extra-file="$root/mysql-root.cnf" "$db" < "$source_dir/sql/base/auth_database.sql" >/dev/null
tables="$(mysql --defaults-extra-file="$root/mysql-root.cnf" -N -e "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$db';")"
[[ "$tables" =~ ^[0-9]+$ && "$tables" -ge 10 ]] ||
  { echo "PINNED_AUTH_DATABASE_SCHEMA_IMPORT_FAILED" >&2; exit 23; }
# Source-matched SECOND database, no worldserver, world/hotfix data or proprietary assets.
# Important: never import sql/base/dev/world_database.sql or hotfixes_database.sql.
characters_db="wowrs_characters_$GITHUB_RUN_ID"
[[ "$characters_db" =~ ^wowrs_characters_[0-9]{6,15}$ ]] ||
  { echo "REFUSE_UNSAFE_CHARACTER_DATABASE_NAME" >&2; exit 25; }
printf 'CREATE DATABASE `%s` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;\n' "$characters_db" |
  mysql --defaults-extra-file="$root/mysql-root.cnf" >/dev/null
mysql --defaults-extra-file="$root/mysql-root.cnf" "$characters_db" < "$source_dir/sql/base/characters_database.sql" >/dev/null ||
  { echo "PINNED_CHARACTERS_DATABASE_SCHEMA_IMPORT_FAILED" >&2; exit 26; }
characters_tables="$(mysql --defaults-extra-file="$root/mysql-root.cnf" -N -e "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$characters_db';")"
[[ "$characters_tables" =~ ^[0-9]+$ && "$characters_tables" -ge 10 ]] ||
  { echo "PINNED_CHARACTERS_TABLE_COUNT_INVALID" >&2; exit 27; }
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=localhost' \
  -keyout "$root/key.pem" -out "$root/cert.pem" > /dev/null 2>&1
cat "$root/key.pem" "$root/cert.pem" > "$root/bnetserver.cert.pem"
chmod 600 "$root/"*.pem
python3 - "$bin_dir/config/bnetserver.conf.dist" "$root/bnetserver.conf" "$root" "$db" <<'PY'
import os,re,sys
from pathlib import Path
src,dst,root,db=sys.argv[1:]
pwd=(Path(root)/'app.secret').read_text()
values={'LoginDatabaseInfo':f'"127.0.0.1;33077;wowrsqa;{pwd};{db}"',
'BindIP':'"127.0.0.1"','BattlenetPort':'21119',
'LoginREST.Port':'28081','LoginREST.LocalAddress':'127.0.0.1',
'LoginREST.ExternalAddress':'127.0.0.1',
'CertificatesFile':f'"{root}/bnetserver.cert.pem"',
'LogsDir':f'"{root}"','SourceDirectory':f'"{os.environ["RUNNER_TEMP"]}/trinitycore-pinned-auth-source"',
'Updates.EnableDatabases':'0'}
counts={key:0 for key in values}
new=[]
for line in Path(src).read_text(encoding='utf-8').splitlines():
    m=re.match(r'^([A-Za-z][A-Za-z0-9.]*)\s*=',line)
    if m and m.group(1) in values:
        key=m.group(1)
        counts[key]+=1
        line=key+' = '+values[key]
    new.append(line)
if any(n!=1 for n in counts.values()):
    raise SystemExit('REFUSE_PINNED_AUTH_CONFIG_TEMPLATE_MISMATCH')
fd=os.open(dst,os.O_CREAT|os.O_EXCL|os.O_WRONLY,0o600)
with os.fdopen(fd,'w') as file:file.write('\n'.join(new)+'\n')
PY
unset apppass
"$bin_dir/bin/bnetserver" --config "$root/bnetserver.conf" --config-dir "$root" \
  >"$root/bnetserver.log" 2>&1 &
bnet_pid=$!
if ! python3 - "$bnet_pid" <<'PY'
import os,socket,sys,time
pid=int(sys.argv[1])
for attempt in range(80):
    try:os.kill(pid,0)
    except ProcessLookupError:break
    try:
        with socket.create_connection(('127.0.0.1',21119),timeout=.5):
            sys.exit(0)
    except OSError:time.sleep(.25)
sys.exit(1)
PY
then
  echo "BNETSERVER_LOCAL_AUTH_LISTENER_NOT_VERIFIED" >&2
  # Never print raw logs: private config includes ephemeral credentials.
  exit 24
fi
python3 - "$pin" "$tables" "$characters_tables" <<'PY'
import json,sys
print(json.dumps({'qa':'ISOLATED_BNETSERVER_ONLY','trinitycore_source_sha':sys.argv[1],
'auth_schema_tables':int(sys.argv[2]),'characters_schema_tables':int(sys.argv[3]),
'characters_schema_verified':True,'world_schema_imported':False,'hotfix_schema_imported':False,
'mysql':'new_runner_private_datadir',
'auth_database_connected':True,'bind_address':'127.0.0.1','port':21119,
'local_auth_listener_observed':True,'worldserver_started':False,
'client_login_verified':False,'owner_database_touched':False},sort_keys=True))
PY
echo "Real pinned bnetserver started against isolated temporary MySQL auth schema and bound only 127.0.0.1:21119; no real client login/worldserver." >> "$GITHUB_STEP_SUMMARY"
