#!/usr/bin/env bash
set -euo pipefail
test "$GITHUB_ACTIONS" = true
test "$RUNNER_OS" = Linux
id="$1"
root="$2"
[[ "$id" =~ ^[a-f0-9]{64}$ ]]
test "$(docker inspect -f '{{.Config.Image}}' "$id")" = mysql:8.4
# A sibling SSH container shares ONLY the hosted fixture DB network namespace
# and socket volume. The single SSH port is bound to the runner's loopback.
name="r234-ssh-$GITHUB_RUN_ID"
image="r234-ssh:$GITHUB_RUN_ID"
trap 'docker rm -f "$name" >/dev/null 2>&1 || true; docker image rm "$image" >/dev/null 2>&1 || true' EXIT
docker build -q -t "$image" tests/r234-ssh
socket_volume=$(docker inspect -f '{{range .Mounts}}{{if eq .Destination "/var/run/mysqld"}}{{if eq .Type "volume"}}{{.Name}}{{end}}{{end}}{{end}}' "$id")
test "$socket_volume" = r234-mysql-socket
docker run -d --name "$name" --network "container:$id" \
    --mount "type=volume,source=$socket_volume,target=/var/run/mysqld,readonly" "$image" >/dev/null
# Generate a one-use key in the hosted runner, never use a real owner key.
key="$root/fixture_ed25519"
ssh-keygen -q -t ed25519 -N '' -f "$key"
home=/home/wowrsfixture
docker exec "$name" sh -ec 'umask 077; mkdir -p /home/wowrsfixture/.ssh /home/wowrsfixture/.wowrs/provisioning-assets/base /home/wowrsfixture/private-stage'
docker cp "$key.pub" "$name:$home/.ssh/authorized_keys"
docker cp "$root/base/." "$name:$home/.wowrs/provisioning-assets/base/"
docker cp "$root/TDB_full_1210.26091_2026_09_09.7z" "$name:$home/.wowrs/provisioning-assets/"
printf '[client]\nuser=root\npassword=r233_disposable_root_only\nsocket=/var/run/mysqld/mysqld.sock\n' |
    docker exec -i "$name" sh -ec 'umask 077; cat > /home/wowrsfixture/.wowrs/mysql-provision.cnf'
docker exec "$name" sh -ec 'chown -R wowrsfixture:wowrsfixture /home/wowrsfixture; chmod 700 /home/wowrsfixture /home/wowrsfixture/.ssh /home/wowrsfixture/.wowrs /home/wowrsfixture/.wowrs/provisioning-assets /home/wowrsfixture/.wowrs/provisioning-assets/base /home/wowrsfixture/private-stage; chmod 600 /home/wowrsfixture/.ssh/authorized_keys /home/wowrsfixture/.wowrs/mysql-provision.cnf'
fingerprint=$(docker exec "$name" ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub -E sha256 | awk '{print $2}')
[[ "$fingerprint" =~ ^SHA256:[A-Za-z0-9+/]{43}$ ]]
# Ensure actual SQL connectivity under the unprivileged SSH account first.
docker exec -u wowrsfixture "$name" mysql --defaults-file="$home/.wowrs/mysql-provision.cnf" --no-login-paths --protocol=socket -N -B -e 'SELECT @@GLOBAL.partial_revokes;' | grep -Fx 0
dotnet run --project tests/r234-ssh/R234.Tests.csproj --configuration Release -- "$root" "$key" "$fingerprint"
# Independently verify the real DB and remote instance receipt without exposing config/password.
python3 - "$name" "$id" "$root/ssh-receipt.json" <<'PY'
import json,re,subprocess,sys
name,dbid,path=sys.argv[1:]
receipt=json.load(open(path))
instance,bundle=receipt["instance"],receipt["bundle"]
assert all(re.fullmatch(r"wowrs_[a-f0-9]{16}",v) for v in (instance,bundle))
home="/home/wowrsfixture"
root=home+"/wowrs-instances/"+instance
def run(*args):
    return subprocess.check_output(args,text=True).strip()
def query(sql):
    return run("docker","exec","-u","wowrsfixture",name,"mysql","--defaults-file="+home+"/.wowrs/mysql-provision.cnf","--no-login-paths","-N","-B","-e",sql)
for kind,count in receipt["tables"].items():
    assert kind in ("auth","characters","world","hotfixes")
    assert int(query("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='"+instance+"_"+kind+"';"))==count
assert query("SELECT v FROM r233_sentinel.keepme;")=="42"
assert run("docker","exec",name,"stat","-c","%a",root+"/bin/worldserver")=="700"
assert run("docker","exec",name,"stat","-c","%a",root+"/etc/worldserver.conf")=="600"
result=json.loads(run("docker","exec",name,"cat",home+"/.wowrs/provisioning-attempts/"+bundle+".result.json"))
assert result["instance"]==instance and result["archive_sha256"]==receipt["archive_sha256"]
assert result["manifest_sha256"]==receipt["manifest_sha256"] and not result["service_started"]
assert query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME IN ('auth','characters','world','hotfixes');")=="0"
print("R234_INDEPENDENT_REMOTE_POSTCONDITIONS_PASS tables=902 sentinel_preserved=true private_modes=true receipt_bound=true")
PY
