"""Print one review-only Winch Harvest POI from a two-way DREDGE survey."""
import argparse
from dataclasses import dataclass, field
import json
import math
from pathlib import Path
import re

import last_light

LINE = "[Drowned Ledger] "
NUM = r"([-+]?\d{1,7}\.\d\d)"
POS = rf"x={NUM} z={NUM}"
START = re.compile(rf"Sail trace start {POS}; F7 ends\.$")
POINT = re.compile(rf"Sail trace point (\d{{1,4}}): {POS}$")
END = re.compile(
    rf"Sail trace sampled=(True|False) n=(\d{{1,4}}) distance={NUM} "
    rf"maxStep={NUM} {POS}; not a terrain or docking pass\.$"
)
ID = "omnivareth.drownedledger.lastlight.wicksprat-pilot"
WICKSPRAT = "omnivareth.drownedledger.wicksprat"


@dataclass
class Crossing:
    start: tuple
    end: tuple = ()
    points: list = field(default_factory=list)
    marks: list = field(default_factory=list)
    samples: int = 0
    distance: float = 0
    max_step: float = 0


def near(a, b, distance=12):
    return math.dist(a, b) <= distance


def parse_trace(text, marks):
    eligible = False
    active = None
    trips = []
    marked = []
    for raw in text.splitlines():
        if LINE not in raw:
            continue
        line = raw.split(LINE, 1)[1].strip()
        if last_light.START in raw:
            eligible, active, trips, marked = True, None, [], []
            continue
        if last_light.STOP in raw or "Survey mark refused" in line:
            eligible, active, trips, marked = False, None, [], []
            continue
        if not eligible:
            continue
        mark = last_light.MARK.search(raw)
        begin = START.fullmatch(line)
        point = POINT.fullmatch(line)
        end = END.fullmatch(line)
        if mark:
            n = int(mark[1])
            marked.append(n)
            if active:
                active.marks.append(n)
        elif begin:
            if active or len(trips) == 2:
                raise ValueError("Need exactly two completed F7 traces in a fresh session.")
            if not trips and marked != [1]:
                raise ValueError("Mark F8 #1 at the departure before starting the outbound trace.")
            active = Crossing(tuple(map(float, begin.groups())))
        elif point:
            if not active:
                raise ValueError("Sail breadcrumb outside a trace.")
            n = int(point[1])
            if n <= (active.points[-1][0] if active.points else 1):
                raise ValueError("Sail breadcrumbs out of sequence.")
            active.points.append((n, tuple(map(float, point.groups()[1:]))))
        elif end:
            if not active or not active.points or end[1] != "True":
                raise ValueError("Need a complete, moving F7 trace with at least one breadcrumb in each direction.")
            samples, distance, step = int(end[2]), float(end[3]), float(end[4])
            active.end = (float(end[5]), float(end[6]))
            observed = [(1, active.start), *active.points, (samples, active.end)]
            segments = [(j - i, math.dist(p, q))
                        for (i, p), (j, q) in zip(observed, observed[1:])]
            # Native counters round to two decimals. Even after rounding and
            # ignoring height, the boat cannot cover more than the stated
            # maximum step times the number of sample transitions.
            allowed_step = step + 0.0051
            if (not 20 <= samples <= 4502 or active.points[-1][0] >= samples or
                    not 25 <= distance <= 41000 or not 0 <= step <= 34 or
                    math.dist(active.start, active.end) < 9.98 or
                    sum(length for _, length in segments) > distance + 0.03 * len(observed) or
                    distance > (samples - 1) * allowed_step + 0.0051 or
                    any(length > count * allowed_step + 0.015
                        for count, length in segments)):
                raise ValueError("Sail trace counters or distance are inconsistent.")
            active.samples, active.distance, active.max_step = samples, distance, step
            trips.append(active)
            active = None
        elif line.startswith("Sail trace"):
            raise ValueError("The latest trace was refused, incomplete, or uses an unknown format.")
    if not eligible or active or len(trips) != 2:
        raise ValueError("Need two completed traces in the latest DLC-verified session.")
    out, back = trips
    dock, fishing = (marks[0].x, marks[0].z), (marks[3].x, marks[3].z)
    if out.marks != [2, 3, 4] or back.marks:
        raise ValueError("Record approach, channel and fishing marks during the outbound run only.")
    if not (near(out.start, dock) and near(out.end, fishing) and
            near(back.start, fishing) and near(back.end, dock)):
        raise ValueError("Outbound and return endpoints must match the same two F8 anchors.")
    return trips


def read_route(text):
    latest = text.rfind(last_light.START)
    if latest < 0:
        raise ValueError("No latest session with all three required DLCs verified.")
    text = text[latest:]
    marks = last_light.parse_marks(text)
    last_light.chart(marks)
    return marks, parse_trace(text, marks)


def route_report(text):
    marks, trips = read_route(text)
    return {
        "status": "trace-consistent-not-clearance",
        "route": last_light.chart(marks),
        "crossings": {
            name: {"samples": trip.samples, "distance": trip.distance,
                   "maxStep": trip.max_step, "breadcrumbs": len(trip.points)}
            for name, trip in zip(("outbound", "return"), trips)
        },
        "stillRequired": ["Check clear water both ways in DREDGE.",
                          "Measure waterline Y separately from the boat height."],
    }


def candidate(text, water_y, cleared):
    if not cleared:
        raise ValueError("Manually check the same-world route both ways and verify safe clear water first.")
    if water_y is None or not math.isfinite(water_y) or abs(water_y) > 10_000:
        raise ValueError("Supply a measured finite waterline height.")
    marks, _ = read_route(text)
    p = marks[3]
    if abs(p.y - water_y) > 8:
        raise ValueError("Measured waterline disagrees with the F8 boat sample.")
    return {
        "status": "private-review-candidate-not-installed",
        "id": ID,
        "suggestedPath": f"Assets/POI/Harvest/{ID}.json",
        "runtimeData": {
            "location": {"x": p.x, "y": water_y, "z": p.z},
            "harvestableParticlePrefab": "MediumRoundFishParticles",
            "items": [WICKSPRAT], "nightItems": [WICKSPRAT],
            "startStock": 2, "maxStock": 2,
            "doesRestock": False, "usesTimeSpecificStock": False,
        },
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("log", type=Path)
    parser.add_argument("--check-route", action="store_true",
                        help="Summarize the route without generating placement data.")
    parser.add_argument("--water-y", type=float)
    parser.add_argument("--confirm-clear-water", action="store_true")
    args = parser.parse_args()
    if args.check_route and (args.water_y is not None or args.confirm_clear_water):
        parser.error("--check-route cannot be combined with placement options.")
    try:
        if args.log.stat().st_size > 8 * 1024 * 1024:
            raise ValueError("Use only the latest session log (maximum 8 MiB).")
        text = args.log.read_text(encoding="utf-8-sig", errors="replace")
        result = route_report(text) if args.check_route else candidate(text, args.water_y, args.confirm_clear_water)
        print(json.dumps(result, indent=2))
    except (OSError, ValueError) as exc:
        parser.exit(2, f"Harvest candidate: {exc}\n")


if __name__ == "__main__":
    main()
