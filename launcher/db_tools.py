"""Local server-side, four-database backup and disposable restore verification.

Does not upgrade schemas, patch production, store credentials, or connect remotely.
Run only on the database host with authorized client tools and an existing protected
MySQL/MariaDB defaults file. Never store that file in a Git repository.
"""
from __future__ import annotations
import gzip
import json
import os
import re
import shutil
import subprocess
import sys
import uuid
from datetime import datetime,timezone
from pathlib import Path
from launcher.update_install import InstallationError,safe_root,sha,atomic_json

DATABASES=("auth","characters","world","hotfixes")
class DatabaseError(InstallationError):pass

def credentials_file(path:Path)->Path:
    p=path.expanduser().absolute()
    if not p.is_file() or p.is_symlink() or p.stat().st_size>32768:
        raise DatabaseError("An existing protected MySQL defaults file is required.")
    for parent in (p.parent,*p.parents):
        if (parent/".git").exists():raise DatabaseError("Never load database secrets from Git.")
    if sys.platform!="win32" and p.stat().st_mode & 0o077:
        raise DatabaseError("Credential file must be mode 0600 on Linux.")
    return p

def backup_all(*,folder:Path,defaults_file:Path,server_stopped:bool,
               confirmed:bool,dump_command:str="mysqldump")->Path:
    if not (server_stopped and confirmed):
        raise DatabaseError("Stop the worldserver and explicitly approve four-database backup.")
    dest=safe_root(folder)
    if dest.exists() and any(dest.iterdir()):
        raise DatabaseError("Select a new EMPTY private backup folder.")
    creds=credentials_file(defaults_file)
    dest.mkdir(parents=True,exist_ok=True,mode=0o700)
    if sys.platform!="win32":dest.chmod(0o700)
    records={}
    for name in DATABASES:
        path=dest/(name+".sql.gz")
        args=[dump_command,"--defaults-extra-file="+str(creds),"--single-transaction",
              "--quick","--routines","--events","--triggers","--hex-blob",name]
        try:
            fd=os.open(path,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600)
            with os.fdopen(fd,"wb") as file:
                with gzip.GzipFile(fileobj=file,mode="wb") as zipped:
                    proc=subprocess.Popen(args,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,
                                          stderr=subprocess.DEVNULL,shell=False)
                    assert proc.stdout is not None
                    shutil.copyfileobj(proc.stdout,zipped,1024*1024)
                    exitcode=proc.wait(timeout=1800)
            if exitcode!=0 or path.stat().st_size<100:
                raise DatabaseError("Database backup failed; do not upgrade this server.")
            records[name]={"path":str(path.resolve()),"sha256":sha(path),"size":path.stat().st_size}
        except (OSError,subprocess.TimeoutExpired) as exc:
            raise DatabaseError("Database backup failed; do not upgrade.") from None
    receipt=dest/"db-backup-receipt.json"
    atomic_json(receipt,{"schema":1,"dumps":records,"worldserver_stopped":True,
                         "restore_test_passed":False,"timestamp_utc":datetime.now(timezone.utc).isoformat(),
                         "restore_tested_schemas":[]})
    return receipt

def test_disposable_restore(*,receipt:Path,defaults_file:Path,confirmed:bool,
                            mysql_command:str="mysql")->Path:
    """Import each backup to unique temporary DB, verify tables, drop only those DBs."""
    if not confirmed:raise DatabaseError("Disposable database restore test requires explicit approval.")
    creds=credentials_file(defaults_file)
    path=receipt.expanduser().resolve()
    obj=json.loads(path.read_text(encoding="utf-8"))
    dumps=obj.get("dumps",{})
    if obj.get("schema")!=1 or set(dumps)!=set(DATABASES):
        raise DatabaseError("All four TrinityCore master databases must be present.")
    nonce=uuid.uuid4().hex[:8]
    checked=[]
    for name in DATABASES:
        source=Path(dumps[name]["path"])
        if not source.is_file() or sha(source)!=dumps[name]["sha256"]:
            raise DatabaseError("Private backup failed checksum verification.")
        disposable="wowrs_restore_"+name+"_"+nonce
        if not re.fullmatch(r"wowrs_restore_(auth|characters|world|hotfixes)_[0-9a-f]{8}",disposable):
            raise DatabaseError("Unsafe disposable database name.")
        connection=[mysql_command,"--defaults-extra-file="+str(creds)]
        created=False
        try:
            command=subprocess.run(connection+["-e","CREATE DATABASE " + disposable],
                                   stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,
                                   stderr=subprocess.DEVNULL,timeout=60,check=False)
            if command.returncode:raise DatabaseError("Could not create disposable restore schema.")
            created=True
            with gzip.open(source,"rb") as zipped:
                proc=subprocess.Popen(connection+["--database="+disposable],
                                      stdin=subprocess.PIPE,stdout=subprocess.DEVNULL,
                                      stderr=subprocess.DEVNULL,shell=False)
                assert proc.stdin is not None
                shutil.copyfileobj(zipped,proc.stdin,1024*1024)
                proc.stdin.close()
                if proc.wait(timeout=1800):
                    raise DatabaseError("SQL dump failed to restore into disposable schema.")
            result=subprocess.run(connection+["-N","-e",
              "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='"+disposable+"'"],
              stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,timeout=60,check=False)
            if result.returncode or int(result.stdout.strip() or b"0")<=0:
                raise DatabaseError("Restored database did not contain readable tables.")
            checked.append(name)
        finally:
            if created:
                cleared=subprocess.run(connection+["-e","DROP DATABASE "+disposable],
                  stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,
                  timeout=60,check=False)
                if cleared.returncode:
                    raise DatabaseError("Could not remove disposable test database; manual cleanup required.")
    obj["restore_test_passed"]=set(checked)==set(DATABASES)
    obj["restore_tested_schemas"]=checked
    obj["restore_verified_utc"]=datetime.now(timezone.utc).isoformat()
    atomic_json(path,obj)
    return path

def main(argv=None):
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action",choices=("backup","test-restore"))
    parser.add_argument("--folder",required=True)
    parser.add_argument("--defaults-file",required=True)
    parser.add_argument("--server-stopped",action="store_true")
    parser.add_argument("--yes",action="store_true")
    ns=parser.parse_args(argv)
    try:
        if ns.action=="backup":
            path=backup_all(folder=Path(ns.folder),defaults_file=Path(ns.defaults_file),
                            server_stopped=ns.server_stopped,confirmed=ns.yes)
        else:
            path=test_disposable_restore(receipt=Path(ns.folder)/"db-backup-receipt.json",
                                         defaults_file=Path(ns.defaults_file),confirmed=ns.yes)
        print(json.dumps({"completed":True,"receipt":str(path),
                          "database_schema_migration_performed":False}))
        return 0
    except (DatabaseError,OSError) as exc:
        print("DATABASE_UPDATE_REFUSED: "+str(exc),file=sys.stderr)
        return 2

if __name__=="__main__":
    sys.exit(main())
