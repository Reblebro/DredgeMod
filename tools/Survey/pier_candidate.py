"""Emit a review-only Last Light dock and catch spot from corroborated sailing."""
import argparse
import hashlib
import json
import math
from pathlib import Path

import harvest_candidate

DOCK_ID = "omnivareth.drownedledger.lastlight.berth"
# Conservative envelope from all First Landfall mesh vertices, rounded up.
ISLAND_RADIUS = 22.0
# The dock faces seaward; Winch's prefab uses local +X toward its berth.
DOCK_OFFSET = -21.0
BERTH_OFFSET = 6.0
PORTS = {
    "last-light": ("lastlight", "Last Light", ISLAND_RADIUS, DOCK_OFFSET),
    "gallows-keys": ("gallowskeys", "Gallows Keys", 25., -24.),
    "bellmouth": ("bellmouth", "Bellmouth", 33., -32.),
}


def port_keys(port):
    if port not in PORTS:
        raise ValueError("Unknown Drowned Ledger port.")
    ns, name, bound, offset = PORTS[port]
    return "omnivareth.drownedledger." + ns, name, bound, offset


def v(x, y, z):
    return {k: round(a, 2) for k, a in zip(("x", "y", "z"), (x, y, z))}


def transform(origin, yaw, x, z):
    sine, cosine = math.sin(math.radians(yaw)), math.cos(math.radians(yaw))
    return (origin[0] + cosine*x + sine*z, origin[1] - sine*x + cosine*z)


def distance_to_segment(center, a, b):
    dx, dz = b[0]-a[0], b[1]-a[1]
    divisor = dx*dx + dz*dz
    if divisor == 0:
        return math.dist(center, a)
    t = max(0, min(1, ((center[0]-a[0])*dx + (center[1]-a[1])*dz)/divisor))
    return math.hypot(center[0]-a[0]-t*dx, center[1]-a[1]-t*dz)


def pier_candidate(text, center, water_y, yaw, cleared, port="last-light", circuit_pilot=False):
    prefix, name, bound, offset = port_keys(port)
    dock_id = prefix + ".berth"
    berth_offset = BERTH_OFFSET
    if circuit_pilot:
        if port != "last-light":
            raise ValueError("Only the first island has a scaled Steam circuit pilot.")
        bound, offset, berth_offset = 6.6, -7.8, 4.0
    if len(center) != 2 or not all(math.isfinite(a) and abs(a) <= 4900 for a in center):
        raise ValueError("Supply a measured finite terrain center inside the preview bounds.")
    if not math.isfinite(yaw) or not -360 <= yaw <= 360:
        raise ValueError("Heading must be finite and between -360 and 360.")
    if not math.isfinite(water_y) or abs(water_y) > 50:
        raise ValueError("Measured waterline is outside the native preview bounds.")
    harvest = harvest_candidate.candidate(text, water_y, cleared)
    marks, crossings = harvest_candidate.read_route(text)
    dock = transform(center, yaw, 0, offset)
    berth = transform(center, yaw, 0, offset-berth_offset)
    if math.dist(berth, (marks[0].x, marks[0].z)) > 9:
        raise ValueError("The proposed berth is not close to the surveyed departure.")
    fish = (marks[3].x, marks[3].z)
    if not 15 <= math.dist(berth, fish) <= 80:
        raise ValueError("The starter fish should be between 15 and 80 units from this berth.")
    traces = [(p.start, *(x[1] for x in p.points), p.end) for p in crossings]
    traces.append(tuple((m.x, m.z) for m in marks))
    for path in traces:
        if any(distance_to_segment(center, a, b) < bound + 2
               for a, b in zip(path, path[1:])):
            raise ValueError("A recorded part of the approach cuts through the island clearance buffer.")

    return pier_layout(text, center, water_y, yaw, port, circuit_pilot, berth_offset, dock, harvest)


def pier_layout(text, center, water_y, yaw, port, circuit_pilot, berth_offset, dock, harvest):
    prefix, name, _, _ = port_keys(port)
    dock_id = prefix + ".berth"
    dock_poi = {
        "prefab": "MAKESHIFT", "dockData": dock_id,
        "location": v(dock[0], water_y, dock[1]), "rotation": v(0, (yaw+90) % 360, 0),
        "poiOffset": v(2.5 if circuit_pilot else 4.5, 0, 0),
        "collider": {"colliderType": "SPHERE", "radius": 2},
        "dockSlots": [{"position": v(berth_offset, 0, 0), "rotation": v(0, 180, 0)}],
        "safeZone": {"position": v(berth_offset, 0, 0), "radius": 8},
        "storage": {"enabled": True, "hasOverflow": False,
                    "position": v(-1.25, .6, -.35), "vCam": v(1, 2.5, 4.5)},
    }
    harvest_id = harvest["id"] if port == "last-light" else prefix + ".starter-harvest-pilot"
    return {
        "status": "private-review-only-never-auto-install",
        "port": port,
        "circuitPilot": circuit_pilot,
        "evidenceSha256": hashlib.sha256(text.encode("utf-8")).hexdigest(),
        "terrainPreview": {"center": v(center[0], water_y, center[1]), "yaw": yaw},
        "assets": {
            f"Assets/Docks/{dock_id}.json": {"dockNameKey": dock_id+".name"},
            f"Assets/POI/Dock/{dock_id}.json": dock_poi,
            "Assets/Localization/en.json": {dock_id+".name": name},
            f"Assets/POI/Harvest/{harvest_id}.json": harvest["runtimeData"],
        },
        "notVerified": ["world boundary", "clearance between samples", "native docking",
                        "market", "save and uninstall behavior"],
    }


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("log", type=Path)
    p.add_argument("--center-x", type=float, required=True)
    p.add_argument("--center-z", type=float, required=True)
    p.add_argument("--water-y", type=float, required=True)
    p.add_argument("--yaw", type=float, required=True)
    p.add_argument("--port", choices=PORTS, default="last-light")
    p.add_argument("--circuit-pilot", action="store_true")
    p.add_argument("--confirm-clear-water", action="store_true")
    a = p.parse_args()
    try:
        if a.log.stat().st_size > 8 * 1024 * 1024:
            raise ValueError("Use only the latest session log (maximum 8 MiB).")
        text = a.log.read_text(encoding="utf-8-sig", errors="replace")
        print(json.dumps(pier_candidate(text, (a.center_x, a.center_z), a.water_y,
                                        a.yaw, a.confirm_clear_water, a.port, a.circuit_pilot), indent=2))
    except (OSError, ValueError) as exc:
        p.exit(2, f"Pier candidate: {exc}\n")


if __name__ == "__main__":
    main()
