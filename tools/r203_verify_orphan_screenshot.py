"""Fail-closed independent R203 original-WPF orphan screenshot verification.

This receipt is SEPARATE from the nine R195 screenshots. Standard Python only.
"""
import hashlib
import json
from pathlib import Path
import re
import struct
import sys

IMAGE = "10-updates-orphan-diagnostic.png"
REPORT = "R203-ORPHAN-ORIGINAL-WPF-EVIDENCE.json"

def verify(directory: Path, source: str) -> dict:
    if re.fullmatch(r"[a-f0-9]{40}", source) is None:
        raise ValueError("Exact source SHA required")
    report = json.loads((directory / REPORT).read_text(encoding="utf-8-sig"))
    required_true = (
        "Passed", "SyntheticOnly", "RealOriginalWpf",
        "DedicatedHwndSource", "OrphanWarningVisible",
        "ReadonlyCopyTouchTargetFullyInsideViewport",
        "ExecutableRecoveryButtonHidden", "RedactedNoLocalPaths",
        "SyntheticFragmentDeleted",
    )
    for flag in required_true:
        if report.get(flag) is not True:
            raise ValueError(f"Original WPF orphan visual refusal: {flag}")
    for flag in ("PhysicalRp6Accepted", "OwnerInstallationModified"):
        if report.get(flag) is not False:
            raise ValueError(f"Unjustified physical/owner claim: {flag}")
    if report.get("SourceCommit") != source:
        raise ValueError("R203 screenshot source commit mismatch")
    if (report.get("TargetWidth"), report.get("TargetHeight")) != (1920,1080):
        raise ValueError("Orphan screenshot not full HD")
    if abs(report.get("LayoutZoom", 0)-2)>.001:
        raise ValueError("Orphan screenshot not RP6 200 percent source")
    if "dedicated-offscreen-HwndSource" not in report.get("RenderingMethod",""):
        raise ValueError("Not the original isolated WPF presentation surface")
    if report.get("CoverageSamplesChecked") != 16:
        raise ValueError("Missing complete original WPF pixel coverage")
    if report.get("DistinctSampledColors",0) < 15:
        raise ValueError("Blank or synthetic placeholder image refused")
    if {p.name for p in directory.glob("*.png")} != {IMAGE}:
        raise ValueError("R203 must be exactly ONE independent orphan image")
    png = (directory / IMAGE).read_bytes()
    if len(png) <= 10000 or len(png) != report.get("Bytes"):
        raise ValueError("Unexpected original WPF PNG size")
    if png[:8] != b"\x89PNG\r\n\x1a\n" or png[12:16] != b"IHDR":
        raise ValueError("Invalid source PNG header")
    if struct.unpack(">II",png[16:24])!=(1920,1080):
        raise ValueError("Unexpected captured dimensions")
    sha = hashlib.sha256(png).hexdigest()
    if sha != report.get("Sha256"):
        raise ValueError("Pixel SHA-256 does not match source receipt")
    out = directory / "R203-ORPHAN-SHA256SUMS"
    if out.exists():
        raise ValueError("Refuse to replace an existing evidence manifest")
    out.write_text(f"{sha}  {IMAGE}\n",encoding="ascii")
    return {
        "OriginalNativeWpf":True,
        "SourceCommit":source,
        "ScreenshotsAccepted":1,
        "IndependentFromR195Nine":True,
        "PhysicalRp6Accepted":False,
        "Sha256":sha,
    }

if __name__=="__main__":
    if len(sys.argv)!=3:
        raise SystemExit("usage: r203_verify_orphan_screenshot.py DIRECTORY EXACT_SOURCE_SHA")
    try:
        print(json.dumps(verify(Path(sys.argv[1]),sys.argv[2]),sort_keys=True))
    except (OSError,ValueError,TypeError,KeyError) as exc:
        raise SystemExit(f"R203_ORIGINAL_WPF_ORPHAN_PIXELS_REFUSED: {exc}")
