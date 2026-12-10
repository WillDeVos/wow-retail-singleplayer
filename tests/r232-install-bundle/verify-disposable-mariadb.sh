#!/usr/bin/env bash
set -euo pipefail
# No network destination or owner credentials. Docker exec targets ONLY
# the service container ID supplied by the isolated hosted workflow.
test "$GITHUB_ACTIONS" = true
id="$1"
root="$2"
[[ "$id" =~ ^[a-f0-9]{64}$ ]]
instance=$(cat "$root/instance.txt")
[[ "$instance" =~ ^wowrs_[a-f0-9]{16}$ ]]
rootdb() { docker exec -i "$id" mariadb -uroot -pr232_disposable_root_only --batch --skip-column-names "$@"; }
playerdb() { docker exec -i "$id" mariadb --protocol=TCP -h127.0.0.1 -u"$instance" -pr232_disposable_user_only --batch --skip-column-names "$@"; }
near=$(printf '%s' "$instance" | tr '_' x)_auth
rootdb -e "CREATE DATABASE r232_sentinel; CREATE TABLE r232_sentinel.keepme (v INT); INSERT INTO r232_sentinel.keepme VALUES (42); CREATE DATABASE $near;"
rootdb < "$root/create-databases.sql"
rootdb -e "CREATE USER '$instance'@'127.0.0.1' IDENTIFIED BY 'r232_disposable_user_only';"
rootdb < "$root/grant-database-access.sql"
for kind in auth characters world hotfixes; do
    schema="$instance"_"$kind"
    test "$(rootdb -e "SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='$schema';")" = 1
    grep -F "127.0.0.1;3306;$instance;REVIEW_DB_PASSWORD;$schema" "$root/worldserver.conf.review" >/dev/null
    playerdb -e "CREATE TABLE $schema.r232_fixture (v INT); INSERT INTO $schema.r232_fixture VALUES (17);"
    test "$(playerdb -e "SELECT v FROM $schema.r232_fixture;")" = 17
done
grep -F "127.0.0.1;3306;$instance;REVIEW_DB_PASSWORD;$instance"_auth "$root/bnetserver.conf.review" >/dev/null
if playerdb -e "SELECT v FROM r232_sentinel.keepme;" >/dev/null 2>&1; then exit 1; fi
if playerdb -e "CREATE TABLE $near.escape (v INT);" >/dev/null 2>&1; then exit 1; fi
if rootdb < "$root/create-databases.sql" >/dev/null 2>&1; then exit 1; fi
test "$(rootdb -e 'SELECT v FROM r232_sentinel.keepme;')" = 42
test "$(rootdb -e "SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME IN ('auth','characters','world','hotfixes');")" = 0
echo 'R232_DISPOSABLE_MARIADB_PASS schemas=4 grants=4 existing_data_preserved=true repeat_refused=true unrelated_access_denied=true owner_host_contact=false'
