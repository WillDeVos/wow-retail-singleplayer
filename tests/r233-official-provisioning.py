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

class ContainerMysql:
    def args(self,option=None,schema=None):
        args=["docker","exec","-i",container,"mysql","--binary-mode","--local-infile=0","-N","-B","--max-allowed-packet=256M"]
        if option:
            data=Path(option).read_bytes()
            subprocess.run(["docker","exec","-i",container,"sh","-c","umask 077; cat > /tmp/r233-client.cnf"],input=data,check=True)
            args.insert(5,"--defaults-file=/tmp/r233-client.cnf")
        else:
            args.insert(5,"--defaults-file=/tmp/r233-root.cnf")
        if schema:args.append("--database="+schema)
        return args
    def query(self,sql,option=None):
        p=subprocess.run(self.args(option),input=sql.encode(),stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,timeout=60)
        if p.returncode:raise m.Refused("FIXTURE_DB_OPERATION_FAILED")
        return p.stdout.decode().strip()
    def import_file(self,path,schema,option):
        with path.open("rb") as f:
            p=subprocess.run(self.args(option,schema),stdin=f,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,timeout=600)
        if p.returncode:raise m.Refused("FIXTURE_IMPORT_FAILED")
    def import_tdb(self,archive,entry,schema,option):
        with subprocess.Popen(["7z","x","-so","-bd",str(archive),entry],stdout=subprocess.PIPE,stderr=subprocess.DEVNULL) as source:
            p=subprocess.run(self.args(option,schema),stdin=source.stdout,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,timeout=1200)
            source.stdout.close()
            if p.returncode or source.wait(timeout=60):raise m.Refused("FIXTURE_TDB_IMPORT_FAILED")

subprocess.run(["docker","exec","-i",container,"sh","-c","umask 077; cat > /tmp/r233-root.cnf"],input=b"[client]\nuser=root\npassword=r233_disposable_root_only\n",check=True)
os.umask(0o077)
files,archive=m.verified_assets(root/"base",root/m.TDB_NAME)
db=ContainerMysql()
db.query("CREATE DATABASE r233_sentinel; CREATE TABLE r233_sentinel.keepme(v INT); INSERT INTO r233_sentinel.keepme VALUES(42);")
payload=root/"payload"
(payload/"bin").mkdir(parents=True)
(payload/"etc").mkdir()
for service in ("worldserver","bnetserver"):
    (payload/"bin"/service).write_text("synthetic executable fixture")
    keys={k:'"example"' for k,v in m.KEYS.items() if service=="worldserver" or v=="auth"}
    keys["BindIP"]='"0.0.0.0"'
    keys["Updates.EnableDatabases"]="15"
    if service=="worldserver": keys["Console.Enable"]="1"
    (payload/"etc"/(service+".conf.dist")).write_text("\n".join(k+" = "+v for k,v in keys.items())+"\n")
dest=root/"instances";dest.mkdir(mode=0o700)
def actual_import(database,kind,schema,option):
    if kind in files:database.import_file(files[kind],schema,option)
    else:database.import_tdb(archive,m.TDB_ENTRIES[kind],schema,option)
def fail_import(database,kind,schema,option):
    if kind=="characters":raise m.Refused("INJECTED_IMPORT_FAILURE")
    database.import_file(files[kind],schema,option)
try:
    m.provision(payload,dest,db,fail_import)
    raise AssertionError("rollback fixture unexpectedly passed")
except m.Refused:
    assert not list(dest.iterdir())
    assert db.query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME LIKE 'wowrs%';")=="0"
    assert db.query("SELECT COUNT(*) FROM mysql.user WHERE User LIKE 'wowrs%';")=="0"
receipt=m.provision(payload,dest,db,actual_import)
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
assert db.query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME IN ('auth','characters','world','hotfixes');")=="0"
print("R233_OFFICIAL_FOUR_SCHEMA_IMPORT_PASS "+json.dumps(receipt["tables"],sort_keys=True)+" rollback=true sentinel_preserved=true private_modes=true service_started=false owner_host_contact=false")
subprocess.run(["docker","exec",container,"rm","-f","/tmp/r233-client.cnf","/tmp/r233-root.cnf"],check=True)
