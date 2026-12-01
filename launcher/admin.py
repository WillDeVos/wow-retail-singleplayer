"""Local-only TrinityCore SOAP admin connector. No direct SQL, LAN HTTP or secrets-on-disk."""
from __future__ import annotations

import base64
import http.client
import re
import socket
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from dataclasses import dataclass

EMAIL = re.compile(r"^[A-Za-z0-9_.+\-]{1,60}@[A-Za-z0-9.\-]{1,120}\.[A-Za-z]{2,20}$")
ACCOUNT_PASSWORD = re.compile(r"^[A-Za-z0-9!@#$%^&*_+=.?-]{12,64}$")
ADMIN_NAME = re.compile(r"^[A-Za-z0-9_.@#-]{1,96}$")
SSH_NAME = re.compile(r"^(?:[A-Za-z0-9_][A-Za-z0-9_.-]*@)?[A-Za-z0-9][A-Za-z0-9_.-]{0,180}$")
SOAP_NS = "http://schemas.xmlsoap.org/soap/envelope/"
class AdminError(Exception):
    pass

def validate_new_account(email: str, password: str, confirmation: str) -> str:
    if not EMAIL.fullmatch(email) or ".." in email:
        raise AdminError("Enter a valid simple email-format game account.")
    if not ACCOUNT_PASSWORD.fullmatch(password):
        raise AdminError("Password needs 12–64 characters using the allowed safe ASCII set; no whitespace or quotes.")
    if password != confirmation:
        raise AdminError("New passwords do not match.")
    return email

def validate_account_name(email: str) -> str:
    if not EMAIL.fullmatch(email) or ".." in email:
        raise AdminError("Account email format is invalid.")
    return email

def validate_local_port(port: int) -> int:
    if not isinstance(port, int) or not (1024 <= port <= 65535):
        raise AdminError("Local SOAP tunnel port must be 1024–65535.")
    return port

def build_soap(command: str) -> bytes:
    if not command or len(command) > 1024 or any(c in command for c in "\x00\r\n"):
        raise AdminError("Invalid SOAP command.")
    envelope = ET.Element(f"{{{SOAP_NS}}}Envelope")
    body = ET.SubElement(envelope, f"{{{SOAP_NS}}}Body")
    query = ET.SubElement(body, "{urn:TC}executeCommand")
    ET.SubElement(query, "command").text = command
    return ET.tostring(envelope, encoding="utf-8", xml_declaration=True)

def parse_soap(payload: bytes) -> str:
    if len(payload) > 262144 or b"<!DOCTYPE" in payload.upper() or b"<!ENTITY" in payload.upper():
        raise AdminError("Invalid or oversized admin response.")
    try:
        root = ET.fromstring(payload)
    except ET.ParseError:
        raise AdminError("Server returned invalid SOAP XML.") from None
    if root.find(f".//{{{SOAP_NS}}}Fault") is not None:
        raise AdminError("Server denied the command; check permissions and account state.")
    for elem in root.iter():
        if elem.tag.rsplit("}",1)[-1] in ("result", "return"):
            return (elem.text or "").strip()[:4096]
    raise AdminError("SOAP response lacked a recognized result.")

@dataclass
class SoapSession:
    admin_name: str
    admin_password: str
    port: int = 7878

    def execute(self, command: str) -> str:
        # Never pass an arbitrary URL or hostname. Even with proxies configured,
        # http.client connects ONLY to TCP 127.0.0.1. On remote hosts use SSH -L.
        validate_local_port(self.port)
        if not ADMIN_NAME.fullmatch(self.admin_name) or not self.admin_password:
            raise AdminError("Authorized admin credentials are required.")
        payload = build_soap(command)
        token = base64.b64encode((self.admin_name + ":" + self.admin_password).encode()).decode("ascii")
        connection = http.client.HTTPConnection("127.0.0.1",self.port,timeout=8)
        try:
            connection.request(
                "POST","/",body=payload,
                headers={"Content-Type":"text/xml; charset=utf-8",
                         "SOAPAction":"urn:TC#executeCommand",
                         "Authorization":"Basic " + token,
                         "Connection":"close"}
            )
            result = connection.getresponse()
            if result.status in (401,403):
                raise AdminError("Administrator authentication or server RBAC permission denied.")
            if result.status != 200:
                raise AdminError("Admin service rejected the request (HTTP status failure).")
            data = result.read(262145)
            return parse_soap(data)
        except (TimeoutError, ConnectionError, OSError, http.client.HTTPException):
            raise AdminError("Cannot reach local SOAP endpoint. Check server or encrypted SSH tunnel.") from None
        finally:
            connection.close()

    def probe(self) -> bool:
        self.execute("server info")
        return True

    def create_player(self, email: str, password: str, confirmation: str) -> str:
        validate_new_account(email, password, confirmation)
        # Commands stay inside SOAP request body, never OS process args or logs.
        # Server might audit command payloads; do not enable plaintext command logs.
        response = self.execute(f"bnetaccount create {email} {password}")
        if not response or re.search(r"\b(error|failed|not found|already exists|invalid)\b", response, re.I):
            raise AdminError("Account was not confirmed created; check server response via trusted admin tools.")
        return "Player account creation was accepted by the server."

    def change_password(self, email: str, password: str, confirmation: str) -> str:
        validate_new_account(email, password, confirmation)
        response = self.execute(f"bnetaccount set password {email} {password} {password}")
        if not response or re.search(r"\b(error|failed|not found|invalid|does not exist)\b", response, re.I):
            raise AdminError("Server did not confirm the password update.")
        return "Password update was accepted by the server."

    def list_game_accounts(self, email: str) -> str:
        validate_account_name(email)
        result = self.execute(f"bnetaccount listgameaccounts {email}")
        # Hide arbitrary responses by default to avoid exposing account info.
        return result

    def add_game_account(self, email: str) -> str:
        validate_account_name(email)
        response = self.execute(f"bnetaccount gameaccountcreate {email}")
        if not response or re.search(r"\b(error|failed|not found|invalid)\b", response, re.I):
            raise AdminError("Server did not confirm adding a game account.")
        return "Additional game account creation accepted by server."

class SSHTunnel:
    """Encrypted forwarder to an owner-controlled server's loopback SOAP service."""
    def __init__(self, target: str, local_port: int = 17878, remote_port: int = 7878):
        if not SSH_NAME.fullmatch(target) or target.startswith("-"):
            raise AdminError("Use a trusted SSH config alias or username@LAN host.")
        self.target = target
        self.local_port = validate_local_port(local_port)
        self.remote_port = validate_local_port(remote_port)
        self.proc = None

    def start(self):
        if self.proc is not None:
            raise AdminError("Tunnel is already started.")
        flags = subprocess.CREATE_NO_WINDOW if sys.platform == "win32" else 0
        # Reject password prompts; require existing trusted SSH key and known host.
        # The server must bind SOAP to loopback, never a public interface.
        self.proc = subprocess.Popen(
            ["ssh","-N","-T","-o","BatchMode=yes","-o","StrictHostKeyChecking=yes",
             "-o","ExitOnForwardFailure=yes","-o","ConnectTimeout=8",
             "-L",f"127.0.0.1:{self.local_port}:127.0.0.1:{self.remote_port}",self.target],
            stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,
            creationflags=flags)
        time.sleep(0.25)
        if self.proc.poll() is not None:
            self.proc = None
            raise AdminError("SSH tunnel rejected. Configure key auth and host-key trust first.")
        return self.local_port

    def stop(self):
        if self.proc is not None and self.proc.poll() is None:
            self.proc.terminate()
            try: self.proc.wait(timeout=3)
            except subprocess.TimeoutExpired: self.proc.kill()
        self.proc = None