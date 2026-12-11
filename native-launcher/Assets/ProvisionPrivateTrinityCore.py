#!/usr/bin/env python3
"""Guarded Linux backend exported by the native launcher. No service activation,
SSH, sudo, owner contact or selected-client compatibility dependency."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import shutil
import stat
import subprocess
import sys
import tempfile

PIN = "2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"
BASE = {"auth": ("auth_database.sql", "429a105274a3c242c08ce416cca1610f87206809"),
        "characters": ("characters_database.sql", "41eed8a6cb531317a5a8243627d90742b36d152a")}
TDB_NAME = "TDB_full_1210.26091_2026_09_09.7z"
TDB_SHA = "fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5"
TDB_BYTES = 156449334
TDB_ENTRIES = {"world": "TDB_full_world_1210.26091_2026_09_09.sql",
               "hotfixes": "TDB_full_hotfixes_1210.26091_2026_09_09.sql"}
KINDS = ("auth", "characters", "world", "hotfixes")
KEYS = dict(zip(("LoginDatabaseInfo", "CharacterDatabaseInfo", "WorldDatabaseInfo", "HotfixDatabaseInfo"), KINDS))
class Refused(Exception):
    pass

def checked(path, directory=False):
    path = Path(path)
    if not path.is_absolute() or any(p.is_symlink() for p in (path, *path.parents)):
        raise Refused("UNSAFE_INPUT_PATH")
    if not (path.is_dir() if directory else path.is_file()):
        raise Refused("MISSING_INPUT")
    return path

def digest(path, algorithm="sha256"):
    h = hashlib.new(algorithm)
    with path.open("rb") as stream:
        if algorithm == "sha1":
            h.update(("blob %d\0" % path.stat().st_size).encode("ascii"))
        while chunk := stream.read(1024*1024):
            h.update(chunk)
    return h.hexdigest()

def verified_assets(base, archive):
    base = checked(base, True)
    files = {}
    for kind, (name, blob) in BASE.items():
        path = checked(base/name)
        if path.stat().st_size > 64*1024*1024 or digest(path, "sha1") != blob:
            raise Refused("ORIGINAL_BASE_SQL_BLOB_MISMATCH")
        files[kind] = path
    archive = checked(archive)
    if archive.name != TDB_NAME or archive.stat().st_size != TDB_BYTES or digest(archive) != TDB_SHA:
        raise Refused("OFFICIAL_TDB_DIGEST_MISMATCH")
    return files, archive

def verify_payload_manifest(payload, manifest, expected_manifest_sha, expected_package_sha):
    payload = checked(payload, True)
    manifest = checked(manifest)
    if not all(re.fullmatch(r"[a-fA-F0-9]{64}", v) for v in (expected_manifest_sha, expected_package_sha)):
        raise Refused("PAYLOAD_MANIFEST_DIGEST_REQUIRED")
    if manifest.stat().st_size > 8*1024*1024:
        raise Refused("PAYLOAD_MANIFEST_TOO_LARGE")
    raw=manifest.read_bytes()
    if hashlib.sha256(raw).hexdigest()!=expected_manifest_sha.lower():
        raise Refused("PAYLOAD_MANIFEST_DIGEST_MISMATCH")
    data=json.loads(raw)
    if not isinstance(data,dict) or set(data)!={"schema","package_sha256","files"} or data["schema"]!=1 or data["package_sha256"]!=expected_package_sha.lower():
        raise Refused("PAYLOAD_MANIFEST_PACKAGE_MISMATCH")
    files=data["files"]
    if not isinstance(files,list) or not 1<=len(files)<=20000:
        raise Refused("PAYLOAD_MANIFEST_FILE_LIMIT")
    expected={}
    folded=set()
    total=0
    for entry in files:
        if not isinstance(entry,dict) or set(entry)!={"path","bytes","sha256"}:
            raise Refused("PAYLOAD_MANIFEST_ENTRY_INVALID")
        name,size,sha=entry["path"],entry["bytes"],entry["sha256"]
        if not isinstance(name,str) or len(name)>512 or any(
            v in {".",".."} or not re.fullmatch(r"[A-Za-z0-9._-]{1,120}",v)
            or v.endswith(".") for v in name.split("/")):
            raise Refused("PAYLOAD_MANIFEST_PATH_INVALID")
        if name.casefold() in folded or type(size) is not int or size<0 or not isinstance(sha,str) or not re.fullmatch(r"[a-f0-9]{64}",sha):
            raise Refused("PAYLOAD_MANIFEST_ENTRY_INVALID")
        folded.add(name.casefold())
        total+=size
        if total>16*1024**3:
            raise Refused("PAYLOAD_MANIFEST_BYTE_LIMIT")
        expected[name]=(size,sha)
    actual=set()
    count=0
    for root,dirs,filenames in os.walk(payload,followlinks=False):
        for name in dirs+filenames:
            count+=1
            if count>20000:
                raise Refused("PAYLOAD_ENTRY_LIMIT")
            path=Path(root)/name
            if path.is_symlink() or not (path.is_dir() or path.is_file()):
                raise Refused("UNSAFE_PAYLOAD_ENTRY")
            if path.is_file():
                relative=path.relative_to(payload).as_posix()
                if relative not in expected or path.stat().st_size!=expected[relative][0] or digest(path)!=expected[relative][1]:
                    raise Refused("PAYLOAD_BYTES_MISMATCH")
                actual.add(relative)
    if actual!=set(expected):
        raise Refused("PAYLOAD_FILE_SET_MISMATCH")

def private_write(path, data):
    fd = os.open(path, os.O_CREAT|os.O_EXCL|os.O_WRONLY, 0o600)
    with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as f:
        f.write(data)

def validate_admin(path):
    path = checked(path)
    st = path.stat()
    if st.st_uid != os.getuid() or stat.S_IMODE(st.st_mode) != 0o600:
        raise Refused("ADMIN_OPTION_FILE_MUST_BE_OWNED_0600")
    fields = {}
    header = False
    for line in path.read_text(encoding="utf-8").splitlines():
        if line == "[client]" and not header and not fields:
            header = True
            continue
        if not header or "=" not in line:
            raise Refused("INVALID_ADMIN_OPTION_FILE")
        key, value = line.split("=", 1)
        if key not in {"user", "password", "socket"} or key in fields or not value:
            raise Refused("INVALID_ADMIN_OPTION_FILE")
        if not re.fullmatch(r"[A-Za-z0-9_./-]{1,256}", value):
            raise Refused("UNSUPPORTED_ADMIN_OPTION_VALUE")
        fields[key] = value
    if set(fields) != {"user","password","socket"} or not fields["socket"].startswith("/"):
        raise Refused("ADMIN_SOCKET_REQUIRED")
    return path

class Mysql:
    def __init__(self, client, admin):
        self.client = client
        self.admin = validate_admin(admin)
        self.env = {k:v for k,v in os.environ.items() if not k.startswith("MYSQL_")}

    def args(self, option, schema=None):
        args = [self.client, "--defaults-file="+str(option), "--no-login-paths", "--binary-mode", "--local-infile=0",
                "--batch", "--skip-column-names", "--connect-timeout=8", "--max-allowed-packet=256M"]
        if option==self.admin:
            args.append("--protocol=socket")
        else:
            args.extend(["--protocol=tcp","--host=127.0.0.1","--port=3306"])
        if schema:
            if not re.fullmatch(r"wowrs_[a-f0-9]{16}_(auth|characters|world|hotfixes)",schema):
                raise Refused("UNSAFE_SCHEMA_NAME")
            args.append("--database="+schema)
        return args

    def run_checked(self,args,reason,timeout,stdin=None,data=None,output=False):
        with tempfile.TemporaryFile() as errors:
            result=subprocess.run(args,stdin=stdin,input=data,stdout=subprocess.PIPE if output else subprocess.DEVNULL,
                                  stderr=errors,timeout=timeout,check=False,env=self.env)
            if result.returncode:
                errors.seek(0)
                match=re.search(rb"(?m)^ERROR ([0-9]{3,5})\b",errors.read(65536))
                raise Refused(reason+("_MYSQL_"+match.group(1).decode("ascii") if match else ""))
            return result.stdout.decode("utf-8",errors="strict").strip() if output else None

    def query(self, sql, option=None):
        return self.run_checked(self.args(option or self.admin),"DATABASE_OPERATION_FAILED",60,data=sql.encode(),output=True)

    def import_file(self, path, schema, option):
        with path.open("rb") as src:
            self.run_checked(self.args(option,schema),"BASE_IMPORT_FAILED",600,stdin=src)

    def import_tdb(self, archive, entry, schema, option):
        with subprocess.Popen(["7z", "x", "-so", "-bd", str(archive), entry],
                              stdout=subprocess.PIPE, stderr=subprocess.DEVNULL) as reader:
            try:
                self.run_checked(self.args(option,schema),"TDB_IMPORT_FAILED",1200,stdin=reader.stdout)
                reader.stdout.close()
                code = reader.wait(timeout=60)
                if code:
                    raise Refused("TDB_IMPORT_FAILED")
            finally:
                if reader.poll() is None:
                    reader.kill()
                    reader.wait()

def write_config(payload, work, instance, password):
    for service in ("worldserver", "bnetserver"):
        binary = checked(payload/"bin"/service)
        if binary.stat().st_size == 0:
            raise Refused("EMPTY_SERVER_BINARY")
        binary.chmod(0o700)
        template = checked(payload/"etc"/(service+".conf.dist"))
        if template.stat().st_size > 4*1024*1024:
            raise Refused("CONFIG_TOO_LARGE")
        config = template.read_text(encoding="utf-8")
        values = {k: '"127.0.0.1;3306;%s;%s;%s_%s"' % (instance,password,instance,v)
                  for k,v in KEYS.items() if service == "worldserver" or v == "auth"}
        values["BindIP"] = '"127.0.0.1"'
        values["Updates.EnableDatabases"] = "0"
        if service == "worldserver":
            values["Console.Enable"] = "0"
        for key,value in values.items():
            pattern = r"(?m)^[ \t]*"+re.escape(key)+r"[ \t]*=[^\n]*$"
            config, count = re.subn(pattern, lambda _: key+" = "+value, config)
            if count != 1:
                raise Refused("CONFIG_KEY_MISSING_OR_DUPLICATE")
        private_write(payload/"etc"/(service+".conf"), config)
        target = "%h/wowrs-instances/"+instance
        unit = ("[Unit]\nDescription=Private TrinityCore "+service+" "+instance+
                "\n[Service]\nType=simple\nWorkingDirectory="+target+
                "\nExecStart="+target+"/bin/"+service+" -c "+target+"/etc/"+service+".conf"+
                "\nUMask=0077\nNoNewPrivileges=true\nRestart=no\n[Install]\nWantedBy=default.target\n")
        private_write(work/(instance+"-"+service+".service"), unit)

def provision(payload, destination, database, importer, verify_payload, minimum=None):
    if minimum is None:
        minimum = dict(auth=10, characters=10, world=30, hotfixes=30)
    payload = checked(payload, True)
    destination = checked(destination, True)
    if destination.stat().st_uid != os.getuid() or stat.S_IMODE(destination.stat().st_mode) != 0o700:
        raise Refused("DESTINATION_MUST_BE_PRIVATE_0700")
    if destination.is_relative_to(payload) or payload.is_relative_to(destination):
        raise Refused("OVERLAPPING_PROVISIONING_PATHS")
    verify_payload(payload)
    instance = "wowrs_"+secrets.token_hex(8)
    final = destination/instance
    pending = destination/(instance+".part")
    if final.exists() or final.is_symlink():
        raise Refused("INSTANCE_EXISTS")
    pending.mkdir(mode=0o700)
    created = []
    account = False
    cleanup_ok = True
    password = secrets.token_hex(32)
    journal=pending/"ownership.jsonl"
    def record(action,name):
        fd=os.open(journal,os.O_CREAT|os.O_APPEND|os.O_WRONLY,0o600)
        with os.fdopen(fd,"a",encoding="utf-8") as stream:
            stream.write(json.dumps({"action":action,"name":name},sort_keys=True)+"\n")
            stream.flush()
            os.fsync(stream.fileno())
    try:
        entries=total=0
        for root, dirs, files in os.walk(payload, followlinks=False):
            for name in dirs+files:
                p = Path(root)/name
                if p.is_symlink() or not (p.is_dir() or p.is_file()):
                    raise Refused("UNSAFE_PAYLOAD_ENTRY")
                entries+=1
                if p.is_file():total+=p.stat().st_size
                if entries>20000 or total>16*1024**3:
                    raise Refused("PAYLOAD_LIMIT_EXCEEDED")
        shutil.copytree(payload, pending/"payload", symlinks=False)
        verify_payload(pending/"payload")
        for path in (pending/"payload").rglob("*"):
            path.chmod(0o700 if path.is_dir() else 0o600)
        (pending/"payload").chmod(0o700)
        write_config(pending/"payload", pending, instance, password)
        option = pending/"import-client.cnf"
        private_write(option, "[client]\nuser="+instance+"\npassword="+password+
                      "\nhost=127.0.0.1\nport=3306\nprotocol=tcp\n")
        if database.query("SELECT @@GLOBAL.partial_revokes;")!="0":
            raise Refused("UNSUPPORTED_MYSQL_GRANT_PATTERN_MODE")
        for kind in KINDS:
            schema = instance+"_"+kind
            record("create-intent",schema)
            database.query("CREATE DATABASE "+schema+" CHARACTER SET utf8mb4;")
            created.append(schema)
            record("create-confirmed",schema)
        record("account-intent",instance)
        database.query("CREATE USER '"+instance+"'@'127.0.0.1' IDENTIFIED BY '"+password+"';")
        account = True
        record("account-confirmed",instance)
        for schema in created:
            escaped = schema.replace("_", "\\_")
            database.query("GRANT ALL PRIVILEGES ON "+chr(96)+escaped+chr(96)+".* TO '"+instance+"'@'127.0.0.1';")
        counts = {}
        for kind in KINDS:
            schema = instance+"_"+kind
            importer(database,kind,schema,option)
            count = int(database.query("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='"+schema+"';",option))
            if count < minimum[kind]:
                raise Refused("INCOMPLETE_IMPORTED_SCHEMA")
            counts[kind] = count
        option.unlink()
        receipt = {"instance":instance,"tables":counts,"source_pin":PIN,
                   "official_tdb_sha256":TDB_SHA,"service_started":False,
                   "client_compatibility_verified":False}
        private_write(pending/"receipt.json",json.dumps(receipt,sort_keys=True)+"\n")
        for child in (pending/"payload").iterdir():
            if (pending/child.name).exists():
                raise Refused("PAYLOAD_LAYOUT_COLLISION")
            child.rename(pending/child.name)
        (pending/"payload").rmdir()
        if final.exists() or final.is_symlink():
            raise Refused("INSTANCE_EXISTS")
        pending.rename(final)
        return receipt
    except BaseException as error:
        reason=str(error) if isinstance(error,Refused) and re.fullmatch(r"[A-Z0-9_]{1,100}",str(error)) else "PROVISIONING_OPERATION_FAILED"
        if account:
            try:
                database.query("DROP USER '"+instance+"'@'127.0.0.1';")
            except Exception:
                cleanup_ok = False
        for schema in reversed(created):
            try:
                database.query("DROP DATABASE "+schema+";")
            except Exception:
                cleanup_ok = False
        records=[json.loads(line) for line in journal.read_text().splitlines()] if journal.exists() else []
        intents={(v["action"],v["name"]) for v in records}
        uncertain=any((action.replace("-intent","-confirmed"),name) not in intents
                      for action,name in intents if action.endswith("-intent"))
        if cleanup_ok and not uncertain:
            shutil.rmtree(pending)
        else:
            if (pending/"import-client.cnf").exists():
                (pending/"import-client.cnf").unlink()
            private_write(pending/"ROLLBACK-REVIEW.json",json.dumps({"instance":instance,"confirmed_created_schemas":created,
                          "account_created":account,"manual_review_required":True})+"\n")
        raise Refused(("PROVISIONING_REFUSED_ROLLBACK_REVIEW" if not cleanup_ok or uncertain else "PROVISIONING_REFUSED_ROLLED_BACK")+"_"+reason) from None

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--payload",type=Path,required=True)
    parser.add_argument("--payload-manifest",type=Path,required=True)
    parser.add_argument("--manifest-sha256",required=True)
    parser.add_argument("--package-sha256",required=True)
    parser.add_argument("--base-sql",type=Path,required=True)
    parser.add_argument("--tdb",type=Path,required=True)
    parser.add_argument("--admin-option-file",type=Path,required=True)
    parser.add_argument("--approve-private-instance",action="store_true")
    args = parser.parse_args()
    if not args.approve_private_instance or os.name!="posix" or os.getuid()==0:
        raise Refused("EXPLICIT_NONROOT_PRIVATE_INSTANCE_APPROVAL_REQUIRED")
    os.umask(0o077)
    files, archive = verified_assets(args.base_sql,args.tdb)
    client = shutil.which("mysql")
    if not client or not shutil.which("7z"):
        raise Refused("MYSQL_AND_7Z_REQUIRED")
    destination = Path.home()/"wowrs-instances"
    if not destination.exists():
        destination.mkdir(mode=0o700)
    db = Mysql(client,args.admin_option_file)
    def import_original(database,kind,schema,option):
        if kind in files:
            if digest(files[kind],"sha1") != BASE[kind][1]:
                raise Refused("BASE_SQL_CHANGED")
            database.import_file(files[kind],schema,option)
        else:
            if digest(archive) != TDB_SHA:
                raise Refused("TDB_CHANGED")
            database.import_tdb(archive,TDB_ENTRIES[kind],schema,option)
    def verify_payload(path):
        verify_payload_manifest(path,args.payload_manifest,args.manifest_sha256,args.package_sha256)
    print(json.dumps(provision(args.payload,destination,db,import_original,verify_payload),sort_keys=True))

if __name__=="__main__":
    try:
        main()
    except (Refused,OSError,ValueError,subprocess.SubprocessError) as error:
        print(str(error) if isinstance(error,Refused) else "PROVISIONING_REFUSED",file=sys.stderr)
        sys.exit(1)
