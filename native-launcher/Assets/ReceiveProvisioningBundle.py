#!/usr/bin/env python3
"""Fixed, non-root SSH entry point. No service activation, sudo or network downloads."""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import sys
import tempfile
import zipfile

MAX_BYTES=16*1024**3
MAX_ENTRIES=20002
TDB="TDB_full_1210.26091_2026_09_09.7z"
class Refused(Exception):
    pass

def owned(path,directory=False,private=False):
    if not path.is_absolute() or any(p.is_symlink() for p in (path,*path.parents)):
        raise Refused("UNSAFE_PATH")
    info=path.stat()
    if info.st_uid!=os.getuid() or not (stat.S_ISDIR(info.st_mode) if directory else stat.S_ISREG(info.st_mode)):
        raise Refused("UNSAFE_OWNER_OR_TYPE")
    if info.st_mode&0o022 or (private and info.st_mode&0o077):
        raise Refused("UNSAFE_PERMISSIONS")
    return path

def digest(stream):
    h=hashlib.sha256()
    while chunk:=stream.read(1024*1024):
        h.update(chunk)
    return h.hexdigest()

def validate_receipt(raw):
    if len(raw)>16384:
        raise Refused("RECEIPT_TOO_LARGE")
    try:
        data=json.loads(raw)
    except (ValueError,UnicodeError):
        raise Refused("INVALID_RECEIPT") from None
    if not isinstance(data,dict) or not re.fullmatch(r"wowrs_[a-f0-9]{16}",str(data.get("instance",""))):
        raise Refused("INVALID_RECEIPT")
    tables=data.get("tables")
    if (not isinstance(tables,dict) or set(tables)!={"auth","characters","world","hotfixes"}
        or any(type(v) is not int or v<10 or v>100000 for v in tables.values())
        or tables["world"]<30 or tables["hotfixes"]<30
        or data.get("source_pin")!="2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"
        or data.get("official_tdb_sha256")!="fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5"
        or data.get("service_started") is not False
        or data.get("client_compatibility_verified") is not False):
        raise Refused("INVALID_RECEIPT")
    return {"instance":data["instance"],"tables":tables,"service_started":False,
            "client_compatibility_verified":False}

def receive(home,folder,name,archive_sha,manifest_sha,package_sha,provisioner_sha):
    if not re.fullmatch(r"[A-Za-z0-9._-]{1,120}",folder) or folder.startswith(".") or ".." in folder:
        raise Refused("INVALID_STAGING_FOLDER")
    if not re.fullmatch(r"wowrs_[a-f0-9]{16}-transport-[a-f0-9]{12}\.zip",name):
        raise Refused("INVALID_TRANSPORT_NAME")
    if not all(re.fullmatch(r"[a-f0-9]{64}",v) for v in (archive_sha,manifest_sha,package_sha,provisioner_sha)):
        raise Refused("INVALID_DIGEST")
    owned(home,True)
    control=owned(home/".wowrs",True,True)
    assets=owned(control/"provisioning-assets",True,True)
    base=owned(assets/"base",True,True)
    tdb=owned(assets/TDB)
    admin=owned(control/"mysql-provision.cnf",private=True)
    for sql in ("auth_database.sql","characters_database.sql"):
        owned(base/sql)
    staging=owned(home/folder,True)
    archive=owned(staging/name)
    client=shutil.which("mysql")
    if not client or not shutil.which("7z"):
        raise Refused("REQUIRED_TOOLS_MISSING")
    # Check the credential-isolation option before recording an attempt.
    # No connection, credentials or SQL are used for this local capability probe.
    probe=subprocess.run([client,"--no-defaults","--no-login-paths","--version"],
                         stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,
                         timeout=15,check=False,
                         env={k:v for k,v in os.environ.items() if not k.startswith("MYSQL_")})
    if probe.returncode!=0:
        raise Refused("MYSQL_CLIENT_LOGIN_PATH_ISOLATION_UNSUPPORTED")
    attempts=control/"provisioning-attempts"
    attempts.mkdir(mode=0o700,exist_ok=True)
    owned(attempts,True,True)
    # Stable prepared bundle identity survives a new ZIP name or compression.
    bundle_id=name.split("-transport-",1)[0]
    marker=attempts/(bundle_id+".json")
    if marker.exists() or marker.is_symlink():
        raise Refused("ATTEMPT_ALREADY_RECORDED")
    with tempfile.TemporaryDirectory(prefix="receive-",dir=control) as tmp:
        work=Path(tmp)
        # Rehash and read ZIP using the same open handle, not a second path.
        fd=os.open(archive,os.O_RDONLY|os.O_NOFOLLOW)
        with os.fdopen(fd,"rb") as stream:
            info=os.fstat(stream.fileno())
            if not stat.S_ISREG(info.st_mode) or info.st_uid!=os.getuid() or info.st_mode&0o022 or not 0<info.st_size<=MAX_BYTES:
                raise Refused("INVALID_ARCHIVE_FILE")
            if digest(stream)!=archive_sha:
                raise Refused("TRANSPORT_DIGEST_MISMATCH")
            stream.seek(0)
            with zipfile.ZipFile(stream) as z:
                entries=z.infolist()
                if not 3<=len(entries)<=MAX_ENTRIES:
                    raise Refused("ARCHIVE_ENTRY_LIMIT")
                seen=set()
                total=0
                for item in entries:
                    path=item.filename
                    parts=path.split("/")
                    if (len(path)>520 or len(parts)<2 or any(
                        not re.fullmatch(r"[A-Za-z0-9._-]{1,120}",p) or p in {".",".."} or p.endswith(".") for p in parts)
                        or path.casefold() in seen or item.is_dir()
                        or ((item.external_attr>>16)&0xf000) not in (0,stat.S_IFREG)
                        or item.flag_bits&1):
                        raise Refused("UNSAFE_ARCHIVE_ENTRY")
                    if not (parts[0]=="payload" or path in {"review/payload-manifest.json","review/ProvisionPrivateTrinityCore.py"}):
                        raise Refused("UNEXPECTED_ARCHIVE_ENTRY")
                    total+=item.file_size
                    if total>MAX_BYTES+12*1024**2:
                        raise Refused("ARCHIVE_EXPANSION_LIMIT")
                    seen.add(path.casefold())
                    dest=work.joinpath(*parts)
                    dest.parent.mkdir(parents=True,exist_ok=True,mode=0o700)
                    count=0
                    with z.open(item) as src,dest.open("xb") as out:
                        while chunk:=src.read(1024*1024):
                            count+=len(chunk)
                            if count>item.file_size:
                                raise Refused("ARCHIVE_LENGTH_MISMATCH")
                            out.write(chunk)
                    if count!=item.file_size:
                        raise Refused("ARCHIVE_LENGTH_MISMATCH")
        script=owned(work/"review/ProvisionPrivateTrinityCore.py",private=True)
        manifest=owned(work/"review/payload-manifest.json",private=True)
        with script.open("rb") as f:
            if script.stat().st_size>4*1024**2 or digest(f)!=provisioner_sha:
                raise Refused("PROVISIONER_DIGEST_MISMATCH")
        with manifest.open("rb") as f:
            if manifest.stat().st_size>8*1024**2 or digest(f)!=manifest_sha:
                raise Refused("MANIFEST_DIGEST_MISMATCH")
        # A persistent no-overwrite marker is created BEFORE starting SQL.
        # It is deliberately retained even on failure/timeout. Do not retry
        # blindly; the provisioning backend keeps its own DDL ownership journal.
        fd=os.open(marker,os.O_WRONLY|os.O_CREAT|os.O_EXCL|os.O_NOFOLLOW,0o600)
        with os.fdopen(fd,"w",encoding="utf-8") as f:
            f.write(json.dumps({"bundle_id":bundle_id,"archive_sha256":archive_sha,
                                "manifest_sha256":manifest_sha,"package_sha256":package_sha,
                                "provisioner_sha256":provisioner_sha,"attempt_started":True},sort_keys=True)+"\n")
            f.flush();os.fsync(f.fileno())
        # No shell, admin password, arbitrary remote argument, or service command.
        # The real backend independently checks all SQL and payload provenance.
        command=[sys.executable,"-I",str(script),"--payload",str(work/"payload"),
                 "--payload-manifest",str(manifest),"--manifest-sha256",manifest_sha,
                 "--package-sha256",package_sha,"--base-sql",str(base),"--tdb",str(tdb),
                 "--admin-option-file",str(admin),"--approve-private-instance"]
        with tempfile.TemporaryFile() as output:
            result=subprocess.run(command,stdout=output,stderr=subprocess.DEVNULL,timeout=3900,check=False)
            if result.returncode:
                raise Refused("BACKEND_REFUSED_REVIEW_REMOTE_JOURNAL")
            output.seek(0)
            receipt=validate_receipt(output.read(16385))
        # Bind the returned receipt to the exact approved transfer and bundle.
        receipt.update({"bundle_id":bundle_id,"archive_sha256":archive_sha,"manifest_sha256":manifest_sha})
        # Separate exclusive result record, never overwrite the attempt marker.
        with (attempts/(bundle_id+".result.json")).open("x",encoding="utf-8") as f:
            json.dump(receipt,f,sort_keys=True)
            f.flush();os.fsync(f.fileno())
        return receipt

def main():
    if len(sys.argv)!=7 or os.name!="posix" or os.getuid()==0:
        raise Refused("NONROOT_FIXED_ARGUMENTS_REQUIRED")
    os.umask(0o077)
    print(json.dumps(receive(Path.home(),*sys.argv[1:]),sort_keys=True))

if __name__=="__main__":
    try:
        main()
    except (Refused,OSError,ValueError,zipfile.BadZipFile,subprocess.SubprocessError) as error:
        print(str(error) if isinstance(error,Refused) else "REMOTE_PROVISIONING_REFUSED_REVIEW_ATTEMPT",file=sys.stderr)
        sys.exit(1)
