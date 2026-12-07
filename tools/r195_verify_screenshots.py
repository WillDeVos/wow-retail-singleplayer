"""Fail-closed R195 source-pinned PNG and receipt check; standard Python only."""
import hashlib
import json
from pathlib import Path
import re
import struct
import sys

NAMES = (
    "01-overview", "02-client", "03-updates", "04-server",
    "05-console", "06-backups", "07-players", "08-settings",
    "09-desktop-overview"
)
PNG_HEADER = b"\x89PNG\r\n\x1a\n"

def verify(folder: Path, expected_sha: str) -> dict:
    if not re.fullmatch(r"[a-f0-9]{40}", expected_sha):
        raise ValueError("Exact source SHA required")
    report_file = folder / "R195-ORIGINAL-WPF-EVIDENCE.json"
    manifest = json.loads(report_file.read_text(encoding="utf-8-sig"))
    for name in ("Passed", "SyntheticOnly", "RealOriginalWpf", "DedicatedHwndSource"):
        if manifest.get(name) is not True:
            raise ValueError(f"Missing original-WPF acceptance flag: {name}")
    if manifest.get("PhysicalRp6Accepted") is not False:
        raise ValueError("R195 must never claim physical RP6 verification")
    if manifest.get("SourceCommit") != expected_sha:
        raise ValueError("Screenshot source SHA differs from CI exact commit")
    if manifest.get("TargetWidth") != 1920 or manifest.get("TargetHeight") != 1080:
        raise ValueError("Source target is not exactly 1920x1080")
    if manifest.get("ImagesExpected") != len(NAMES):
        raise ValueError("Wrong screenshot count in source receipt")
    if "dedicated-offscreen-HwndSource" not in manifest.get("RenderingMethod", ""):
        raise ValueError("Not the isolated original WPF renderer")
    records = manifest.get("Images", ())
    if [r.get("Name") for r in records] != list(NAMES):
        raise ValueError("Original eight workspaces + desktop image are required in order")
    if set(p.name for p in folder.glob("*.png")) != set(n+".png" for n in NAMES):
        raise ValueError("Unexpected or missing screenshot file")
    receipts = []
    for index, record in enumerate(records):
        path = folder / (NAMES[index]+".png")
        content = path.read_bytes()
        if len(content) <= 10000 or len(content) != record.get("Bytes"):
            raise ValueError(f"Empty or incorrectly sized PNG for {path.name}")
        if content[:8] != PNG_HEADER or content[12:16] != b"IHDR":
            raise ValueError(f"Invalid PNG IHDR header: {path.name}")
        width, height = struct.unpack(">II", content[16:24])
        if (width, height) != (1920,1080) or (width,height) != (
            record.get("Width"), record.get("Height")
        ):
            raise ValueError(f"Non-Full-HD original image: {path.name}")
        digest = hashlib.sha256(content).hexdigest()
        if digest != record.get("Sha256"):
            raise ValueError(f"SHA-256 mismatch: {path.name}")
        if record.get("DistinctSampledColors",0) < 15:
            raise ValueError(f"Blank or nearly blank WPF page: {path.name}")
        if record.get("CoverageSamplesChecked") != 16:
            raise ValueError(f"Unverified full-canvas alpha coverage: {path.name}")
        zoom = record.get("LayoutZoom")
        expected_zoom = 2 if index < 8 else 1
        if abs(zoom - expected_zoom) > 0.001:
            raise ValueError(f"Wrong original source scale for {path.name}")
        expected_dip = (960,540) if index < 8 else (1920,1080)
        if abs(record.get("RootRenderWidthDip",0)-expected_dip[0]) > 1 or \
           abs(record.get("RootRenderHeightDip",0)-expected_dip[1]) > 1:
            raise ValueError(f"Source RenderSize constrained by desktop: {path.name}")
        if abs(record.get("RootDesiredWidth",0)-1920) > 1 or \
           abs(record.get("RootDesiredHeight",0)-1080) > 1:
            raise ValueError(f"Original WPF DesiredSize not full HD: {path.name}")
        receipts.append(f"{digest}  {path.name}")
    out = folder / "R195-SHA256SUMS"
    if out.exists():
        raise ValueError("Never overwrite an existing screenshot receipt")
    out.write_text("\n".join(receipts)+"\n", encoding="ascii")
    return {"SourceCommit": expected_sha, "ScreenshotsAccepted":len(records),
            "OriginalWpf":True, "SyntheticOnly":True,
            "PhysicalRp6Accepted":False}

if __name__ == "__main__":
    if len(sys.argv)!=3:
        raise SystemExit("usage: r195_verify_screenshots.py PATH EXACT_SOURCE_SHA")
    try:
        print(json.dumps(verify(Path(sys.argv[1]),sys.argv[2]),sort_keys=True))
    except (OSError,ValueError,TypeError,KeyError) as exc:
        raise SystemExit(f"R195_ORIGINAL_WPF_SCREENSHOT_REFUSED: {exc}")
