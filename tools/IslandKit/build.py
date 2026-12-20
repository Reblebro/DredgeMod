"""Build original Last Light island terrain in local authoring coordinates."""
import argparse
import json
import math
from pathlib import Path

N = 32
AREAS = (
    dict(id="last-light", name="Last Light", center=(0, 28), radius=15, height=5,
         approach=(0, -1), pier=(0, 13), catch_area=(-20, -3), price=[18, 45],
         services=["starter fish market", "cold storage", "quiet mooring"]),
    dict(id="gallows-keys", name="Gallows Keys", center=(85, 54), radius=17, height=9,
         approach=(85, 21), pier=(85, 37), catch_area=(68, 19), price=[58, 180],
         services=["reef fish market", "reef tackle", "Gilded Wake: optional fictional-credit casino"]),
    dict(id="bellmouth", name="Bellmouth", center=(178, 80), radius=22, height=15,
         approach=(178, 40), pier=(178, 58), catch_area=(155, 39), price=[260, 950],
         services=["deepwater market", "powered winch", "tow berth"]),
)
ROUTE = ((0, -1), (85, -1), (85, 21), (178, 21), (178, 40))
# The shoreline sits between the first two rings at local water height Y=0.
RINGS = ((1.28, -6.0), (1.08, -0.9), (.90, .7), (.63, .35), (.28, .84))


def mesh(area, seed):
    """Closed terrain hull; Y up. Pier and buildings are separate assets."""
    points = []
    for ring, (scale, level) in enumerate(RINGS):
        for i in range(N):
            t = 2 * math.pi * i / N
            # A notch facing the south approach. Ring-to-ring profiles remain nested.
            cove = max(0., math.cos(t - 1.5 * math.pi)) ** 8
            shape = 1 + .10 * math.cos(3*t+seed) + .05 * math.sin(7*t+seed) - .17*cove
            r = area["radius"] * scale * shape
            h = level if ring < 3 else area["height"] * level
            if ring >= 3:
                h *= 1 + .16 * math.sin(2*t + seed)
            points.append((r*math.cos(t), h, r*math.sin(t)))
    top = len(points) + 1
    bottom = top + 1
    points += [(0, area["height"], 0), (0, -6, 0)]
    faces = []
    for i in range(N):
        j = (i+1) % N
        faces += [(bottom, i+1, j+1)]
        for ring in range(len(RINGS)-1):
            a, b = ring*N+i+1, ring*N+j+1
            faces += [(a, a+N, b+N), (a, b+N, b)]
        faces += [((len(RINGS)-1)*N+i+1, top, (len(RINGS)-1)*N+j+1)]
    return points, faces


def point_segment(point, a, b):
    dx, dz = b[0]-a[0], b[1]-a[1]
    k = max(0, min(1, ((point[0]-a[0])*dx + (point[1]-a[1])*dz)/(dx*dx+dz*dz)))
    return math.hypot(point[0]-a[0]-k*dx, point[1]-a[1]-k*dz)


def output():
    assets = {}
    rows = []
    for i, area in enumerate(AREAS):
        points, faces = mesh(area, i*.73)
        file = area["id"]+".obj"
        assets[file] = (f'# {area["name"]}: local authoring terrain, metres not calibrated\n'
                        + "".join("v %.4f %.4f %.4f\n" % p for p in points)
                        + "".join("f %d %d %d\n" % f for f in faces))
        # Conservative envelope includes submerged slopes; not a live map check.
        bound = max(math.hypot(x,z) for x,_,z in points)
        clearance = min(point_segment(area["center"], a, b) for a,b in zip(ROUTE, ROUTE[1:])) - bound
        rows.append(dict(area, terrain=file, envelope=round(bound,3),
                         routeClearance=round(clearance,3)))
    assets["island-chain.json"] = json.dumps({
        "state": "authoring-only-not-in-native-package",
        "coordinates": "local X/Z, Y up, water Y=0; no native-world origin assigned",
        "gate": "all three gameplay DLCs; a clear native continuous route is still required",
        "requiredDlc": ["Blackstone Key", "The Pale Reach", "The Iron Rig"],
        "route": ROUTE, "areas": rows,
        "economy": {"values": "proposed fish sale ranges, not native wallet changes",
                    "gambling": "optional, fictional credits only; no gear is casino-exclusive"},
    }, ensure_ascii=False, indent=2)+"\n"
    return assets


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("directory", type=Path)
    p.add_argument("--check", action="store_true")
    a = p.parse_args()
    if not a.check:
        a.directory.mkdir(parents=True, exist_ok=True)
    for name, data in output().items():
        file = a.directory / name
        if a.check:
            if not file.is_file() or file.read_text() != data:
                p.exit(2, f"Generated asset is missing or stale: {file}\n")
        else:
            file.write_text(data)
    print("Island kit matches deterministic source." if a.check else "Wrote three island meshes and the route manifest.")


if __name__ == "__main__":
    main()
