"""Read-only Last Light authoring tools. Never writes a DREDGE or Winch folder."""
import argparse
import json
import math
import re
import sys
from dataclasses import dataclass
from pathlib import Path

MARK = re.compile(
    r"\[Drowned Ledger\] Survey (\d{1,4}): x=([-+]?\d{1,7}\.\d\d) "
    r"y=([-+]?\d{1,7}\.\d\d) z=([-+]?\d{1,7}\.\d\d)\s*$"
)
START = "[Drowned Ledger] All three gameplay DLC entitlements verified."
STOP = "[Drowned Ledger] Survey inactive."
PREFIX = "omnivareth.drownedledger."
ROLES = ("dock", "approach", "channel", "fishing-ground")
# These are conservative project heuristics, not an engine collision check.
MIN_LEG = 15
MAX_LEG = 450
MAX_HEIGHT_SPREAD = 8


@dataclass(frozen=True)
class Mark:
    n: int
    x: float
    y: float
    z: float


def parse_marks(text):
    """Read only the latest session. Refuse missing/reset/mixed mark sequences."""
    marks = []
    eligible = False
    for line in text.splitlines():
        if START in line:
            eligible, marks = True, []
        elif STOP in line or "[Drowned Ledger] Survey mark refused" in line:
            eligible, marks = False, []
        elif "[Drowned Ledger] Survey " in line and eligible:
            m = MARK.search(line)
            if not m:
                raise ValueError("Malformed survey mark.")
            n, x, y, z = m.groups()
            n = int(n)
            if n != len(marks) + 1:
                raise ValueError("Survey marks missing or out of order. Start one fresh run.")
            marks.append(Mark(n, float(x), float(y), float(z)))
    if not eligible:
        raise ValueError("No latest session with all three required DLCs verified.")
    if len(marks) != len(ROLES):
        raise ValueError("Need exactly four F8 marks in one session (dock, approach, channel, fishing ground).")
    return marks


def chart(marks):
    if len(marks) != len(ROLES):
        raise ValueError("Need exactly four marks.")
    if any(m.n != i or not all(math.isfinite(v) for v in (m.x, m.y, m.z))
           for i, m in enumerate(marks, start=1)):
        raise ValueError("Invalid coordinates or order.")
    legs = [math.hypot(b.x - a.x, b.z - a.z) for a, b in zip(marks, marks[1:])]
    if not all(MIN_LEG <= d <= MAX_LEG for d in legs):
        raise ValueError("Each leg must span 15–450 world units.")
    if max(p.y for p in marks) - min(p.y for p in marks) > MAX_HEIGHT_SPREAD:
        raise ValueError("Height spread looks inconsistent with ocean samples.")
    if any(math.hypot(marks[i].x - marks[j].x, marks[i].z - marks[j].z) < MIN_LEG
           for i in range(len(marks)) for j in range(i+2, len(marks))):
        raise ValueError("Route doubles back onto an older marker.")
    return {
        "id": PREFIX + "lastlight",
        "status": "candidate-only-manual-sailing-required",
        "requiredDlc": ["Blackstone Key", "The Pale Reach", "The Iron Rig"],
        "positions": {role: {"x": mark.x, "y": mark.y, "z": mark.z}
                      for role, mark in zip(ROLES, marks)},
        "legWorldUnits": [round(d, 2) for d in legs],
    }


def fish_index(catalog):
    if catalog.get("status") != "authoring-only" or catalog.get("siteStatus") != "unsurveyed":
        raise ValueError("Unexpected catalog lifecycle state.")
    fish = catalog.get("fish", [])
    if len(fish) != 3:
        raise ValueError("Last Light starter catalog must contain three fish.")
    ids = set()
    rows = []
    localization = {}
    for f in fish:
        fid = f["id"]
        if not isinstance(fid, str) or not fid.startswith(PREFIX) or not re.fullmatch(r"[a-z0-9.\-]+", fid) or fid in ids:
            raise ValueError("Bad or duplicate fish ID.")
        ids.add(fid)
        if not all(isinstance(f[k], str) and f[k].strip() for k in ("name", "description")):
            raise ValueError("Missing English fish text.")
        for key in ("value", "minSize", "maxSize"):
            if type(f[key]) is not int or f[key] <= 0:
                raise ValueError("Price and sizes must be positive integers.")
        if f["minSize"] > f["maxSize"]:
            raise ValueError("Size range inverted.")
        if type(f["day"]) is not bool or type(f["night"]) is not bool or not (f["day"] or f["night"]):
            raise ValueError("Fish needs at least one valid time.")
        shape = f["shape"]
        if not 1 <= len(shape) <= 2 or not all(isinstance(row, str) and re.fullmatch(r"X{1,2}",row) for row in shape) or len(set(map(len,shape))) != 1:
            raise ValueError("Invalid starter cargo shape.")
        if f["difficulty"] not in {"VERY_EASY", "EASY", "MEDIUM"}:
            raise ValueError("Unexpected starter difficulty.")
        rgb = f["swatch"]
        if len(rgb) != 3 or not all(type(v) is int and 0 <= v <= 255 for v in rgb):
            raise ValueError("Invalid RGB swatch.")
        name_key, desc_key = fid + ".name", fid + ".desc"
        localization.update({name_key: f["name"], desc_key: f["description"]})
        rows.append({
            "id": fid, "itemNameKey": name_key, "itemDescriptionKey": desc_key,
            "itemType": "GENERAL", "itemSubtype": "FISH", "sprite": fid,
            "itemColor": dict(zip(("r", "g", "b", "a"), [*rgb, 20])),
            "tooltipTextColor": dict(zip(("r", "g", "b", "a"), [*rgb, 255])),
            "value": f["value"], "dimensions": shape, "squishFactor": 1,
            "zonesFoundIn": "OPEN_OCEAN", "day": f["day"], "night": f["night"],
            "minSizeCentimeters": f["minSize"], "maxSizeCentimeters": f["maxSize"],
            "harvestMinigameType": "FISHING_RADIAL", "perSpotMin": 2, "perSpotMax": 4,
            "harvestPOICategory": "FISH_SMALL", "harvestableType": "COASTAL",
            "harvestDifficulty": f["difficulty"], "canBeCaughtByRod": True, "canBeCaughtByNet": False,
        })
    # No automatic export to Assets: runtime icon, location, and entitlement
    # gating still have to be verified together before the entries may load.
    return {"status": "authoring-only-not-a-winch-package", "fish": rows, "english": localization}


def main():
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="command", required=True)
    sub.add_parser("chart").add_argument("log", type=Path)
    sub.add_parser("fish").add_argument("catalog", type=Path)
    a = p.parse_args()
    try:
        if a.command == "chart":
            if a.log.stat().st_size > 8 * 1024 * 1024:
                raise ValueError("Use only the latest session log (maximum 8 MiB).")
            result = chart(parse_marks(a.log.read_text(encoding="utf-8-sig", errors="replace")))
        else:
            result = fish_index(json.loads(a.catalog.read_text(encoding="utf-8")))
    except (OSError, ValueError, KeyError, TypeError) as e:
        p.exit(2, f"Last Light: {e}\n")
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
