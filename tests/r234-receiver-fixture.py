#!/usr/bin/env python3
"""Disposable receiver fixture. Executes a pinned synthetic subprocess, not SSH or MySQL.
The neighboring R233 job separately imports the actual official SQL."""
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import tempfile
import zipfile

assert os.environ.get("GITHUB_ACTIONS")=="true"
assert os.getuid()!=0
os.umask(0o077)
spec=importlib.util.spec_from_file_location("receiver",Path("native-launcher/Assets/ReceiveProvisioningBundle.py"))
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
# Fixture-only PATH entries satisfy the receiver prerequisite check. The
# synthetic child never invokes them; production invokes real mysql and 7z.
with tempfile.TemporaryDirectory() as temp:
    home=Path(temp)
    control=home/".wowrs";control.mkdir(mode=0o700)
    assets=control/"provisioning-assets";assets.mkdir()
    base=assets/"base";base.mkdir()
    for path in (base/"auth_database.sql",base/"characters_database.sql",assets/m.TDB,control/"mysql-provision.cnf"):
        path.write_text("fixture only")
    stage=home/"private-stage";stage.mkdir()
    tools=home/"tools";tools.mkdir()
    for name in ("mysql","7z"):
        p=tools/name;p.write_text("#!/bin/sh\nexit 1\n");p.chmod(0o700)
    os.environ["PATH"]=str(tools)+":"+os.environ["PATH"]
    child=b'import json\nprint(json.dumps({"instance":"wowrs_0000000000000000","tables":{"auth":39,"characters":132,"world":249,"hotfixes":482},"source_pin":"2ce3ec2216f642850f1aa6c9a7a93c99f07666e9","official_tdb_sha256":"fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5","service_started":False,"client_compatibility_verified":False}))\n'
    manifest=b'{"fixture":true}'
    sha=lambda b:hashlib.sha256(b).hexdigest()
    archive=stage/"wowrs_0000000000000000-transport-000000000000.zip"
    def build(extra=None):
        with zipfile.ZipFile(archive,"w") as z:
            z.writestr("payload/bin/worldserver",b"fixture")
            z.writestr("review/ProvisionPrivateTrinityCore.py",child)
            z.writestr("review/payload-manifest.json",manifest)
            if extra:z.writestr(extra,b"bad")
        return sha(archive.read_bytes())
    transfer=build()
    def receive(transfer_hash=transfer,script_hash=sha(child)):
        return m.receive(home,stage.name,archive.name,transfer_hash,sha(manifest),"a"*64,script_hash)
    def refused(fn,expected):
        try:fn()
        except m.Refused as error:assert str(error)==expected,str(error)
        else:raise AssertionError("expected refusal")
    refused(lambda:receive(),"MYSQL_CLIENT_LOGIN_PATH_ISOLATION_UNSUPPORTED")
    assert not (control/"provisioning-attempts").exists()
    # Synthetic capability fixture only; genuine client is tested in the SSH container.
    (tools/"mysql").write_text('#!/bin/sh\n[ "$*" = "--no-defaults --no-login-paths --version" ]\n')
    refused(lambda:receive("b"*64),"TRANSPORT_DIGEST_MISMATCH")
    refused(lambda:receive(transfer,"c"*64),"PROVISIONER_DIGEST_MISMATCH")
    bad=build("payload/../escape")
    refused(lambda:receive(bad),"UNSAFE_ARCHIVE_ENTRY")
    transfer=build()
    receipt=receive(transfer)
    assert receipt["tables"]["hotfixes"]==482 and not receipt["service_started"]
    refused(lambda:receive(transfer),"ATTEMPT_ALREADY_RECORDED")
    assert receipt["bundle_id"]=="wowrs_0000000000000000" and receipt["archive_sha256"]==transfer
    repacked=stage/"wowrs_0000000000000000-transport-111111111111.zip"
    archive.rename(repacked)
    archive=repacked
    different=build()
    # Force different transport bytes independently of ZIP timestamp resolution.
    with zipfile.ZipFile(archive,"a") as z:z.comment=b"repacked fixture"
    different=sha(archive.read_bytes())
    assert different!=transfer
    refused(lambda:receive(different),"ATTEMPT_ALREADY_RECORDED")
    assert len(list((control/"provisioning-attempts").iterdir()))==2
    assert not list(control.glob("receive-*"))
print("R234_RECEIVER_SYNTHETIC_PASS unsupported_client_refused_before_attempt=true archive_digest=true provisioner_digest=true traversal_refused=true replay_refused=true repack_refused=true context_bound_receipt=true subprocess_executed=true actual_ssh=false actual_mysql=false")
