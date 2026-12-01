"""CLI for update checking and explicitly approved, backed-up Windows server packages."""
from __future__ import annotations
import argparse
import json
import sys
from pathlib import Path
from launcher.update_feed import check_updates,UpdateError
from launcher.update_install import (InstallationError,bits_download,package_manifest,
    install_server_windows,restore_server_windows)

def run(argv=None)->int:
    parser=argparse.ArgumentParser(description=__doc__)
    commands=parser.add_subparsers(dest="action",required=True)
    commands.add_parser("check",help="Read-only stable GitHub Release check")
    download=commands.add_parser("stage",help="Download and SHA256-verify a selected release via Windows BITS")
    download.add_argument("--component",required=True)
    download.add_argument("--stage-dir",required=True)
    install=commands.add_parser("install-server-windows",help="Backup and atomically update a STOPPED Windows server")
    install.add_argument("--archive",required=True)
    install.add_argument("--target",required=True)
    install.add_argument("--private-root",required=True)
    install.add_argument("--db-backup-receipt",required=True)
    install.add_argument("--server-stopped",action="store_true")
    install.add_argument("--yes",action="store_true",help="Owner explicitly accepts planned update")
    ubuntu=commands.add_parser("install-server-ubuntu",help="Run ON Ubuntu to update a stopped Ubuntu server")
    for parameter in ("--archive","--target","--private-root","--db-backup-receipt"):
        ubuntu.add_argument(parameter,required=True)
    ubuntu.add_argument("--server-stopped",action="store_true")
    ubuntu.add_argument("--yes",action="store_true")
    restore=commands.add_parser("restore-server-windows",help="Restore a private server file backup")
    restore.add_argument("--receipt",required=True)
    restore.add_argument("--private-root",required=True)
    restore.add_argument("--server-stopped",action="store_true")
    restore.add_argument("--yes",action="store_true")
    restore_ubuntu=commands.add_parser("restore-server-ubuntu",help="Restore previous server files ON Ubuntu")
    restore_ubuntu.add_argument("--receipt",required=True)
    restore_ubuntu.add_argument("--private-root",required=True)
    restore_ubuntu.add_argument("--server-stopped",action="store_true")
    restore_ubuntu.add_argument("--yes",action="store_true")
    ns=parser.parse_args(argv)
    try:
        if ns.action in ("restore-server-windows","restore-server-ubuntu"):
            restore_server_windows(Path(ns.receipt),private_root=Path(ns.private_root),
                                   confirm=ns.yes,server_stopped=ns.server_stopped)
            print(json.dumps({"restored":True,"database_restored":False}))
            return 0
        release, assets=check_updates()
        if ns.action=="check":
            print(json.dumps({"release":release.tag if release else None,
                              "notes":release.notes[:2500] if release else "",
                              "available":[a.component for a in assets],
                              "server_available":bool(release and any(a.component.startswith("server-") for a in assets)),
                              "retail_client_updates_from_github":False},indent=2))
            return 0
        if not release:
            raise UpdateError("No stable published GitHub Release exists; no files downloaded.")
        if ns.action=="stage":
            asset=next((x for x in assets if x.component==ns.component),None)
            if not asset:raise UpdateError("Requested verified update asset not available.")
            archive=bits_download(asset,Path(ns.stage_dir))
            manifest=package_manifest(asset,archive)
            print(json.dumps({"staged":True,"component":asset.component,
                              "tag":asset.release_tag,"sha256":asset.digest,
                              "files":len(manifest["files"]),
                              "installed":False},indent=2))
            return 0
        if ns.action in ("install-server-windows","install-server-ubuntu"):
            kind="server-ubuntu" if ns.action=="install-server-ubuntu" else "server-windows"
            asset=next((x for x in assets if x.component==kind),None)
            if asset is None:raise UpdateError("No verified matching-platform server Release asset is available.")
            receipt=install_server_windows(asset,Path(ns.archive),Path(ns.target),
                private_root=Path(ns.private_root),
                db_receipt=Path(ns.db_backup_receipt),confirm=ns.yes,
                server_stopped=ns.server_stopped)
            print(json.dumps({"updated":True,"component":kind,
                              "receipt":str(receipt),"database_changed":False},indent=2))
            return 0
    except (UpdateError,InstallationError,OSError) as exc:
        print("UPDATE_REFUSED: "+str(exc),file=sys.stderr)
        return 2
    return 2

if __name__=="__main__":
    sys.exit(run())