#!/usr/bin/env python3
"""Read-only WoW client/server setup planner. Python stdlib; never edits game files."""
from __future__ import annotations
import argparse
import ipaddress
import json
import re
import sys
from pathlib import Path, PureWindowsPath

TOPOLOGIES = {
    "windows-all": ("Windows 11 x64", "local"),
    "windows-client-windows-server": ("Windows 11 x64", "lan"),
    "windows-client-ubuntu-server": ("Ubuntu 26.04 LTS x86-64", "lan"),
}
PORTS = (1119, 8081, 8085)

class SetupError(ValueError):
    pass

def endpoint(address: str, mode: str) -> str:
    if mode == "local":
        if address and address != "127.0.0.1":
            raise SetupError("Same-machine server must use 127.0.0.1.")
        return "127.0.0.1"
    if not address:
        raise SetupError("LAN server needs a private address or hostname.")
    try:
        addr = ipaddress.ip_address(address)
    except ValueError:
        if len(address) > 253 or not all(
            re.fullmatch(r"[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?", x)
            for x in address.split(".")
        ) or address.lower() in ("localhost", "localhost.localdomain"):
            raise SetupError("Invalid LAN hostname.")
        if re.fullmatch(r"[0-9.]+", address) or not (
            "." not in address or address.lower().endswith((".local", ".lan", ".home.arpa"))
        ):
            raise SetupError("Use a single-label private LAN hostname or .local/.lan/.home.arpa.")
        return address.lower()
    allowed = [ipaddress.ip_network(x) for x in ("10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16")]
    if not isinstance(addr, ipaddress.IPv4Address) or not any(addr in x for x in allowed):
        raise SetupError("LAN server must use RFC1918 IPv4, not public/loopback IP.")
    return str(addr)

def client_files(value: str) -> dict:
    p = Path(value).expanduser().resolve()
    if p.is_file() and p.name.lower() == "wow.exe":
        exe = p
    elif p.is_dir():
        exe = next((x for x in (p / "_retail_" / "Wow.exe", p / "Wow.exe") if x.is_file()), None)
        if exe is None:
            raise SetupError("No Wow.exe found in chosen directory or _retail_.")
    else:
        raise SetupError("Select an existing client folder or Wow.exe.")
    game = exe.parent
    root = game.parent if game.name.lower() == "_retail_" else game
    data = root / "Data"
    config = game / "WTF" / "Config.wtf"
    return {
        "client_root": str(root), "game_directory": str(game), "executable": str(exe),
        "publisher_data": str(data) if data.is_dir() else None,
        "config_file": str(config) if config.is_file() else None,
        "install_complete": False, "client_build_verified": False
    }

def inside(child: Path, parent: Path) -> bool:
    return child == parent or parent in child.parents

def generate(topology, client_path, server_address="", server_dir=None,
             server_data=None, output=None):
    if topology not in TOPOLOGIES:
        raise SetupError("Choose windows-all, windows-client-windows-server or windows-client-ubuntu-server.")
    os_name, mode = TOPOLOGIES[topology]
    client = client_files(client_path)
    host = endpoint(server_address.strip(), mode)
    server_install = None
    if server_dir:
        if topology == "windows-client-windows-server":
            if not PureWindowsPath(server_dir).is_absolute() or server_dir.startswith("\\"):
                raise SetupError("Remote Windows server directory needs a drive-absolute path.")
            server_install = server_dir
        else:
            sp = Path(server_dir).expanduser().resolve()
            if not sp.is_dir():
                raise SetupError("Same-machine server directory must already exist.")
            server_install = str(sp)
    server_data_dir = None
    if server_data:
        if topology == "windows-client-ubuntu-server":
            if not server_data.startswith("/") or "\n" in server_data or "\r" in server_data:
                raise SetupError("Ubuntu DataDir needs absolute Linux path.")
            server_data_dir = server_data
        elif topology == "windows-client-windows-server":
            if not PureWindowsPath(server_data).is_absolute() or server_data.startswith("\\"):
                raise SetupError("Remote Windows server DataDir needs a drive-absolute path.")
            server_data_dir = server_data
        else:
            dp = Path(server_data).expanduser().resolve()
            if not dp.is_dir():
                raise SetupError("Same-machine DataDir must already exist.")
            server_data_dir = str(dp)
    out = Path(output).expanduser().resolve() if output else (
        Path.home() / ".wow-retail-singleplayer" / "local-setup"
    ).resolve()
    if inside(out, Path(client["client_root"])) or (
        server_install and inside(out, Path(server_install))
    ):
        raise SetupError("Never write setup files inside client/server installation.")
    for p in (out, *out.parents):
        if (p / ".git").exists():
            raise SetupError("Never place private setup files in any Git checkout.")
    portal = 'SET portal "' + host + '"'
    profile = {
        "schema": 1, "topology": topology, "server_os": os_name, "realm_address": host,
        "server_install_directory": server_install, "server_data_directory": server_data_dir,
        "client": client, "portal_preview": portal, "network_tcp_ports_for_review": PORTS,
        "is_local_only": mode == "local", "client_compatibility_verified": False,
        "full_server_built": False, "client_modified": False, "server_modified": False,
        "account_created": False,
    }
    text = "\n".join([
        "# Private visitor setup plan",
        "", "Layout: " + topology + " | server OS: " + os_name,
        "Client exe: " + client["executable"], "Realm endpoint: " + host,
        "Server install: " + (server_install or "[choose after build]"),
        "Server DataDir: " + (server_data_dir or "[choose prepared folder after extraction]"),
        "",
        "## 1. Confirm real prerequisites",
        "- This project has NOT built a retail-compatible full server or verified a client build.",
        "- Check the exact pinned TrinityCore supported build before configuring or launching.",
        "- Obtain the retail client separately; do not copy any game client/data to GitHub.",
        "",
        "## 2. Configure server and LAN AFTER a real server build",
        "- The authentication database stays on server loopback, not exposed to the LAN.",
        "- Review upstream worldserver.conf.dist and bnetserver.conf.dist for exact settings.",
        "- In auth.realmlist set address to: " + host + " (verify pinned schema).",
        "- Review bnetserver TCP 1119/8081 and worldserver 8085; verify pinned revision.",
        "- On LAN, restrict inbound game ports to your trusted client(s). No WAN forwarding.",
        "",
        "## 3. Client connection — PREVIEW ONLY",
        "- TrinityCore master documents: " + portal,
        "- Confirm client build compatibility and appropriate client launcher first.",
        "- Preserve/back up WTF/Config.wtf; do not patch game executables.",
        "- Official guide: https://trinitycore.info/install/Client-Setup",
        "- Portal text alone does NOT make an arbitrary Battle.net retail client connect.",
        "",
        "## 4. Player accounts (owner server console, no passwords saved)",
        "- For TrinityCore master, use bnetaccount create <email> <strong-password>.",
        "- Enter the secret directly in the authorized worldserver console; no scripts/logs.",
        "- Give regular players no GM permissions. Never expose admin/DB APIs to clients.",
        "- The future butler will not manage accounts or perform GM commands.",
        "",
        "## 5. Client and server data paths",
        "- Publisher Data directory exists: " + str(client["publisher_data"] is not None),
        "- Extract matching data with legally obtained exact-source upstream tools, privately.",
        "- Master needs appropriate maps, dbc/db2, gt, vmaps, etc.; set worldserver DataDir.",
        "- For Ubuntu server, privately transfer prepared data; never put data in GitHub.",
        "",
        "## Outcome",
        "- Only a plan was written: NO client/server edits, downloads, account creation,",
        "  database changes, server starts, network connection or legal-compatibility claims."
    ]) + "\n"
    return profile, text, out

def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--topology", choices=TOPOLOGIES)
    parser.add_argument("--client-path")
    parser.add_argument("--server-address", default="")
    parser.add_argument("--server-dir")
    parser.add_argument("--server-data")
    parser.add_argument("--output")
    parser.add_argument("--interactive", action="store_true")
    parser.add_argument("--browse-client", action="store_true", help="Open a local directory picker")
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args(argv)
    if args.browse_client and not args.client_path:
        try:
            from tkinter import Tk, filedialog
            window = Tk()
            window.withdraw()
            try:
                args.client_path = filedialog.askdirectory(title="Select your existing World of Warcraft folder") or None
            finally:
                window.destroy()
        except (ImportError, OSError, RuntimeError) as err:
            print("SETUP_REFUSED: GUI file picker unavailable: " + str(err), file=sys.stderr)
            return 2
    if args.interactive:
        if not args.topology:
            print("1) Windows all-in-one\n2) Windows client + Windows server\n3) Windows client + Ubuntu server")
            args.topology = {"1": "windows-all", "2": "windows-client-windows-server",
                             "3": "windows-client-ubuntu-server"}.get(input("Choose [1-3]: ").strip())
        args.client_path = args.client_path or input("Existing game directory or Wow.exe: ").strip().strip('"')
        if args.topology in TOPOLOGIES and TOPOLOGIES[args.topology][1] == "lan":
            args.server_address = args.server_address or input("Server LAN hostname/private IP: ").strip()
        args.server_data = args.server_data or input("Server DataDir (optional, Enter skips): ").strip() or None
    try:
        profile, text, out = generate(args.topology, args.client_path, args.server_address,
                                      args.server_dir, args.server_data, args.output)
        if args.dry_run:
            print(json.dumps({"valid": True, "topology": profile["topology"],
                              "no_files_written": True, "ready_to_launch": False}))
        else:
            out.mkdir(parents=True, exist_ok=True)
            (out / "setup-profile.json").write_text(json.dumps(profile, indent=2) + "\n", encoding="utf-8")
            (out / "setup-plan.md").write_text(text, encoding="utf-8")
            (out / "client-portal-preview.txt").write_text(
                "# PREVIEW ONLY. Verify compatible client and launcher first.\n"
                + profile["portal_preview"] + "\n", encoding="utf-8")
            print(json.dumps({"plan_created": True, "output_directory": str(out),
                              "client_modified": False, "server_modified": False,
                              "ready_to_launch": False}))
        return 0
    except (SetupError, OSError, TypeError) as err:
        print("SETUP_REFUSED: " + str(err), file=sys.stderr)
        return 2

if __name__ == "__main__":
    sys.exit(main())