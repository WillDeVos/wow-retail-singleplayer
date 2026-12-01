"""GitHub package staging, verified ZIP extraction, private backup and local restore."""
from __future__ import annotations
import hashlib
import json
import os
import shutil
import stat
import subprocess
import sys
import uuid
import zipfile
from datetime import datetime, timezone, timedelta
from pathlib import Path, PurePosixPath
from launcher.update_feed import ReleaseAsset,UpdateError

class InstallationError(UpdateError):pass

def sha(path:Path)->str:
    h=hashlib.sha256()
    with path.open("rb") as f:
        for b in iter(lambda:f.read(1024*1024),b""):h.update(b)
    return h.hexdigest()

def safe_root(path:Path)->Path:
    p=path.expanduser().absolute()
    if p==Path(p.anchor):raise InstallationError("Cannot install to drive root.")
    for x in (p,*p.parents):
        if x.is_symlink() or (x/".git").exists():raise InstallationError("Refusing symlink/Git destination.")
    if p.name.lower() in ("_retail_","world of warcraft","wow","data","addons","interface","windows"):
        raise InstallationError("Install only to a dedicated component folder.")
    return p

def bits_download(asset:ReleaseAsset,folder:Path,*,runner=subprocess.run)->Path:
    if sys.platform!="win32":raise InstallationError("Windows file downloads require BITS.")
    folder=safe_root(folder)
    if not folder.is_dir():raise InstallationError("Staging folder missing.")
    target=folder/asset.name
    if target.exists():
        if target.stat().st_size==asset.size and sha(target)==asset.digest:return target
        raise InstallationError("Existing staged package hash mismatch.")
    script=Path(__file__).resolve().parents[1]/"tools"/"Download-GitHubAssetBits.ps1"
    if not script.is_file():raise InstallationError("Native BITS script unavailable.")
    command=["pwsh","-NoProfile","-NonInteractive","-File",str(script),
             "-Url",asset.url,"-Destination",str(target),
             "-Sha256",asset.digest,"-ExpectedBytes",str(asset.size)]
    try:
        result=runner(command,check=False,capture_output=True,text=True,timeout=3600)
    except (OSError,subprocess.TimeoutExpired):
        raise InstallationError("Native BITS failed.") from None
    if result.returncode or not target.is_file() or target.stat().st_size!=asset.size or sha(target)!=asset.digest:
        raise InstallationError("BITS package download failed SHA256/size validation.")
    return target

def package_manifest(asset:ReleaseAsset,archive:Path)->dict:
    if not archive.is_file() or archive.stat().st_size!=asset.size or sha(archive)!=asset.digest:
        raise InstallationError("Release asset digest/size mismatch.")
    try:
        with zipfile.ZipFile(archive) as z:
            infos=z.infolist()
            if len(infos)>1000 or not infos:raise InstallationError("Oversized/empty ZIP index.")
            members={};unique=set();total=0
            for i in infos:
                name=i.filename
                p=PurePosixPath(name)
                if (not name or name.startswith("/") or "\\" in name or ":" in name or
                    str(p)!=name.rstrip("/") or
                    any(x in (".","..") for x in p.parts) or
                    (i.external_attr>>16)&0o170000==stat.S_IFLNK or i.flag_bits & 1):
                    raise InstallationError("Unsafe ZIP path, symlink or encryption.")
                canon=name.rstrip("/").lower()
                if canon in unique:raise InstallationError("Duplicate archive filename.")
                unique.add(canon)
                if i.is_dir():continue
                total+=i.file_size
                if total>1_000_000_000 or (i.compress_size and i.file_size/i.compress_size>1000):
                    raise InstallationError("ZIP exceeds safe expansion bounds.")
                members[name]=i
            if "package.json" not in members or members["package.json"].file_size>65536:
                raise InstallationError("Missing or oversized package manifest.")
            m=json.loads(z.read("package.json"))
            if (m.get("schema")!=1 or m.get("product")!="wow-retail-singleplayer" or
                m.get("tag")!=asset.release_tag or m.get("component")!=asset.component):
                raise InstallationError("Wrong release package identity.")
            files=m.get("files")
            if not isinstance(files,dict) or not files or set(files)!=set(members)-{"package.json"}:
                raise InstallationError("Package file list differs from manifest.")
            for name,digest in files.items():
                if not isinstance(digest,str) or len(digest)!=64:
                    raise InstallationError("Missing individual file digest.")
                h=hashlib.sha256()
                with z.open(members[name]) as f:
                    for part in iter(lambda:f.read(1024*1024),b""):h.update(part)
                if h.hexdigest()!=digest.lower():
                    raise InstallationError("File digest differs from verified release manifest.")
            return m
    except (zipfile.BadZipFile,ValueError,TypeError,KeyError):
        raise InstallationError("Release archive invalid.") from None

def tree_hash(root:Path)->str:
    h=hashlib.sha256()
    for f in sorted(root.rglob("*")):
        if f.is_symlink():raise InstallationError("Symlinks not allowed in install/backup.")
        if f.is_file():
            h.update(str(f.relative_to(root)).replace("\\","/").encode())
            h.update(sha(f).encode())
    return h.hexdigest()

def atomic_json(path:Path,obj:dict)->None:
    temp=path.with_name(path.name+".tmp-"+uuid.uuid4().hex)
    try:
        fd=os.open(temp,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600)
        with os.fdopen(fd,"w",encoding="utf-8") as file:
            file.write(json.dumps(obj,indent=2,sort_keys=True)+"\n")
        os.replace(temp,path)
    finally:temp.unlink(missing_ok=True)

def db_backups_verified(receipt:Path,private_root:Path)->bool:
    try:
        obj=json.loads(receipt.read_text(encoding="utf-8"))
        if obj.get("schema")!=1 or obj.get("restore_test_passed") is not True:
            return False
        if obj.get("worldserver_stopped") is not True:return False
        recorded=datetime.fromisoformat(str(obj.get("timestamp_utc","")))
        if recorded.tzinfo is None:return False
        elapsed=datetime.now(timezone.utc)-recorded.astimezone(timezone.utc)
        if elapsed < timedelta(minutes=-5) or elapsed > timedelta(hours=24):
            return False
        dumps=obj.get("dumps",{})
        if set(dumps)!= {"auth","characters","world","hotfixes"}:return False
        for item in dumps.values():
            p=Path(item["path"]).expanduser().resolve()
            if not p.is_relative_to(private_root.resolve()) or not p.is_file():
                return False
            if sha(p)!=item["sha256"]:return False
        return True
    except (OSError,ValueError,KeyError,TypeError):return False

def install_server_windows(asset:ReleaseAsset,archive:Path,target:Path,*,private_root:Path,
                           db_receipt:Path|None,server_stopped:bool,confirm:bool)->Path:
    """Only stopped Windows server; DB backups must have actually passed restore tests."""
    if asset.component not in ("server-windows","server-ubuntu"):
        raise InstallationError("Only verified Windows/Ubuntu server binary components have local apply support.")
    if not (confirm and server_stopped):
        raise InstallationError("Require explicit owner approval and stopped server.")
    target=safe_root(target);state=safe_root(private_root)
    if target==state or target in state.parents or state in target.parents:
        raise InstallationError("Keep private backups independent of install directory.")
    if not db_receipt or not db_backups_verified(db_receipt,state):
        raise InstallationError("Four verified database dumps and restore test are required.")
    manifest=package_manifest(asset,archive)
    if target.exists() and not target.is_dir():raise InstallationError("Target is not a directory.")
    target.parent.mkdir(parents=True,exist_ok=True)
    state.mkdir(parents=True,exist_ok=True,mode=0o700)
    if sys.platform!="win32":state.chmod(0o700)
    backup=state/"backups"/(asset.component+"-"+uuid.uuid4().hex)
    backup.parent.mkdir(parents=True,exist_ok=True,mode=0o700)
    if sys.platform!="win32":backup.parent.chmod(0o700)
    existed=target.is_dir()
    if existed:
        old_hash=tree_hash(target)
        shutil.copytree(target,backup)
        if tree_hash(backup)!=old_hash:
            raise InstallationError("Backup integrity failed.")
    else:backup.mkdir()
    new=target.parent/(target.name+".candidate-"+uuid.uuid4().hex)
    previous=target.parent/(target.name+".previous-"+uuid.uuid4().hex)
    try:
        new.mkdir()
        with zipfile.ZipFile(archive) as z:
            for name,digest in manifest["files"].items():
                dest=new.joinpath(*PurePosixPath(name).parts)
                dest.parent.mkdir(parents=True,exist_ok=True)
                with z.open(name) as original,dest.open("wb") as out:
                    shutil.copyfileobj(original,out,1024*1024)
                if sha(dest)!=digest.lower():
                    raise InstallationError("Staged extraction SHA256 mismatch.")
        if existed:os.replace(target,previous)
        try:os.replace(new,target)
        except Exception:
            if previous.exists() and not target.exists():os.replace(previous,target)
            raise
        receipt=backup.parent/(backup.name+".receipt.json")
        atomic_json(receipt,{"schema":1,"component":asset.component,"tag":asset.release_tag,
                 "target":str(target),"backup":str(backup),"was_installed":existed,
                 "backup_sha256":tree_hash(backup),"status":"applied",
                 "time_utc":datetime.now(timezone.utc).isoformat(),
                 "db_backup_receipt":str(db_receipt),"asset_sha256":asset.digest})
        if previous.exists():shutil.rmtree(previous)
        return receipt
    except Exception:
        if new.exists():shutil.rmtree(new)
        if previous.exists() and not target.exists():os.replace(previous,target)
        raise
def restore_server_windows(receipt:Path,*,private_root:Path,confirm:bool,
                           server_stopped:bool)->None:
    if not (confirm and server_stopped):
        raise InstallationError("Require approval and fully stopped server for restore.")
    state=safe_root(private_root).resolve()
    receipt=receipt.expanduser().resolve()
    if not receipt.is_relative_to(state) or not receipt.name.endswith(".receipt.json"):
        raise InstallationError("Untrusted restore receipt.")
    record=json.loads(receipt.read_text(encoding="utf-8"))
    if record.get("schema")!=1 or record.get("status")!="applied":
        raise InstallationError("Restore receipt is invalid or already used.")
    # Windows path aliases and junction-normalized drive components can differ
    # after serialization: compare canonical resolved paths, never raw strings.
    target=safe_root(Path(record["target"])).resolve()
    backup=safe_root(Path(record["backup"])).resolve()
    if not backup.is_relative_to(state):
        raise InstallationError("Restore backup directory is outside the private state root.")
    if not backup.is_dir():
        raise InstallationError("Private backup directory is missing.")
    if tree_hash(backup)!=record["backup_sha256"]:
        raise InstallationError("Private backup contents did not match the saved SHA256 receipt.")
    hold=target.parent/(target.name+".rollback-hold-"+uuid.uuid4().hex)
    if target.exists():os.replace(target,hold)
    try:
        if record["was_installed"]:
            shutil.copytree(backup,target)
            if tree_hash(target)!=record["backup_sha256"]:
                raise InstallationError("Restored file hash mismatch.")
        record["status"]="restored"
        atomic_json(receipt,record)
    except Exception:
        if target.exists():shutil.rmtree(target)
        if hold.exists():os.replace(hold,target)
        raise
    if hold.exists():shutil.rmtree(hold)
