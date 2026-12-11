#!/usr/bin/env python3
"""Exercise actual guarded backend with official SQL in disposable MySQL."""
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess
import sys

assert os.environ.get("GITHUB_ACTIONS")=="true"
container=sys.argv[1]
assert re.fullmatch(r"[a-f0-9]{64}",container)
root=Path(sys.argv[2])
spec=importlib.util.spec_from_file_location("provision",Path("native-launcher/Assets/ProvisionPrivateTrinityCore.py"))
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)

class ContainerMysql(m.Mysql):
    # Route production client argv into the disposable container only.
    def args(self,option,schema=None):
        args=super().args(option,schema)
        subprocess.run(["docker","exec","-i",container,"sh","-c","umask 077; cat > /tmp/r233-client.cnf"],
                       input=Path(option).read_bytes(),check=True)
        args[1]="--defaults-file=/tmp/r233-client.cnf"
        return ["docker","exec","-i",container]+args

os.umask(0o077)
files,archive=m.verified_assets(root/"base",root/m.TDB_NAME)
admin=root/"admin.cnf"
m.private_write(admin,"[client]\nuser=root\npassword=r233_disposable_root_only\nsocket=/var/run/mysqld/mysqld.sock\n")
db=ContainerMysql("mysql",admin)
db.query("CREATE DATABASE r233_sentinel; CREATE TABLE r233_sentinel.keepme(v INT); INSERT INTO r233_sentinel.keepme VALUES(42);")
payload=root/"payload"
(payload/"bin").mkdir(parents=True)
(payload/"etc").mkdir()
template_blobs={"worldserver":"ad7a0a08f4b1238abca96169587d16d69c62e03b",
                "bnetserver":"6527ba48bbbe23ed4667565d58855cbc0dee3ec9"}
for service in ("worldserver","bnetserver"):
    (payload/"bin"/service).write_text("synthetic executable fixture")
    template=root/"templates"/(service+".conf.dist")
    assert m.digest(template,"sha1")==template_blobs[service]
    (payload/"etc"/template.name).write_bytes(template.read_bytes())
manifest=root/"payload-manifest.json"
package_sha="a"*64
entries=[{"path":path.relative_to(payload).as_posix(),"bytes":path.stat().st_size,"sha256":m.digest(path)}
         for path in sorted(payload.rglob("*")) if path.is_file()]
m.private_write(manifest,json.dumps({"schema":1,"package_sha256":package_sha,"files":entries}))
manifest_sha=m.digest(manifest)
def verify_payload(path):
    m.verify_payload_manifest(path,manifest,manifest_sha,package_sha)
verify_payload(payload)
binary=payload/"bin"/"worldserver"
original=binary.read_bytes()
binary.write_bytes(original+b"changed")
try:
    verify_payload(payload)
    raise AssertionError("tamper accepted")
except m.Refused:
    pass
binary.write_bytes(original)
dest=root/"instances";dest.mkdir(mode=0o700)
def actual_import(database,kind,schema,option):
    if kind in files:database.import_file(files[kind],schema,option)
    else:database.import_tdb(archive,m.TDB_ENTRIES[kind],schema,option)
def fail_import(database,kind,schema,option):
    if kind=="characters":raise m.Refused("INJECTED_IMPORT_FAILURE")
    database.import_file(files[kind],schema,option)
try:
    m.provision(payload,dest,db,fail_import,verify_payload)
    raise AssertionError("rollback fixture unexpectedly passed")
except m.Refused as error:
    assert str(error).endswith("_INJECTED_IMPORT_FAILURE"),str(error)
    assert not list(dest.iterdir())
    assert db.query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME LIKE 'wowrs%';")=="0"
    assert db.query("SELECT COUNT(*) FROM mysql.user WHERE User LIKE 'wowrs%';")=="0"
receipt=m.provision(payload,dest,db,actual_import,verify_payload)
instance=receipt["instance"]
final=dest/instance
assert receipt["source_pin"]==m.PIN and not receipt["service_started"]
assert all(v>=10 for v in receipt["tables"].values())
assert (final/"bin"/"worldserver").stat().st_mode&0o777==0o700
assert (final/"etc"/"worldserver.conf").stat().st_mode&0o777==0o600
assert not (final/"import-client.cnf").exists()
config=(final/"etc"/"worldserver.conf").read_text()
assert 'BindIP = "127.0.0.1"' in config and "Updates.EnableDatabases = 0" in config
assert db.query("SELECT v FROM r233_sentinel.keepme;")=="42"
line=next(v for v in config.splitlines() if v.startswith("LoginDatabaseInfo = "))
fields=line.split('"')[1].split(";")
assert len(fields)==5 and fields[2]==instance and re.fullmatch(r"[a-f0-9]{64}",fields[3])
option=root/"restricted.cnf"
m.private_write(option,"[client]\nuser="+instance+"\npassword="+fields[3]+"\n")
near=instance.replace("_","x")+"_auth"
db.query("CREATE DATABASE "+near+";")
for statement in ("SELECT v FROM r233_sentinel.keepme;","CREATE TABLE "+near+".escape(v INT);"):
    try:
        db.query(statement,option)
        raise AssertionError("unrelated access accepted")
    except m.Refused as error:
        assert "_MYSQL_" in str(error)
option.unlink()
assert db.query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME IN ('auth','characters','world','hotfixes');")=="0"
print("R233_OFFICIAL_FOUR_SCHEMA_IMPORT_PASS "+json.dumps(receipt["tables"],sort_keys=True)+" rollback=true sentinel_preserved=true unrelated_access_denied=true private_modes=true payload_tamper_refused=true original_templates=true service_started=false owner_host_contact=false")
admin.unlink()
subprocess.run(["docker","exec",container,"rm","-f","/tmp/r233-client.cnf"],check=True)
