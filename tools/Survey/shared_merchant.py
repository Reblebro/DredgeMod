"""Combine surveyed island docks around one verified native Traveling Merchant."""
import argparse
from copy import deepcopy
import json
import math
from pathlib import Path

from market_candidate import SPEAKER_ID
from merchant_candidate import merchant
from pier_candidate import PORTS, port_keys

MAX_INPUT = 8 * 1024 * 1024


def assemble(speaker, ports):
    if not isinstance(speaker, str) or not SPEAKER_ID.fullmatch(speaker):
        raise ValueError("Use a verified native Traveling Merchant speaker ID.")
    if set(ports) != set(PORTS):
        raise ValueError("Need one reviewed berth for each island; cannot create a missing route.")
    assets, layout, stock_seen = {}, {}, set()
    for port in PORTS:
        data = ports[port]
        source, stock = data["pier"], data["stock"]
        if source.get("port") != port:
            raise ValueError("A survey draft was assigned to the wrong island.")
        if stock_seen.intersection(stock):
            raise ValueError("Use distinct gear at each port; don't duplicate seller stock.")
        review = merchant(deepcopy(source), speaker, stock)
        stock_seen.update(stock)
        prefix, _, radius, _ = port_keys(port)
        center = review["terrainPreview"]["center"]
        point = (float(center["x"]), float(center["z"]))
        if not all(math.isfinite(i) for i in point) or any(
            math.dist(point, p["center"]) <= radius+p["radius"]+5 for p in layout.values()
        ):
            raise ValueError("World centers overlap or leave too little space.")
        layout[port] = {
            "center": point, "radius": radius, "boatUpgrade": prefix+".hull-upgrades",
            "speaker": speaker, "equipment": list(stock), "routeEvidence": review["evidenceSha256"],
        }
        for path, body in review["assets"].items():
            if path == "Assets/Localization/en.json":
                english = assets.setdefault(path, {})
                if set(english).intersection(body):
                    raise ValueError("Duplicate localization identity across port drafts.")
                english.update(body)
            elif path in assets:
                raise ValueError("Duplicate native asset path.")
            else:
                assets[path] = body
    if len({x["routeEvidence"] for x in layout.values()}) != len(layout):
        raise ValueError("Do not reuse one port's survey as evidence of a different port.")
    return {
        "status": "private-review-only-uninstalled",
        "speaker": speaker, "routeBetweenPortsVerified": False,
        "ports": layout, "assets": assets,
        "doNotShipUntil": ["same-world sail between all three live docks",
                           "native sales, purchase, hull upgrade and copied-save removal at each port"],
    }


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("plan", type=Path, help="Local JSON: nativeSpeaker and three ports with pier review and stock IDs")
    a = p.parse_args()
    try:
        if a.plan.stat().st_size > MAX_INPUT:
            raise ValueError("Use a plan below 8 MiB.")
        data = json.loads(a.plan.read_text(encoding="utf-8-sig"))
        print(json.dumps(assemble(data["nativeSpeaker"], data["ports"]), indent=2))
    except (OSError, ValueError, KeyError, TypeError) as exc:
        p.exit(2, f"Traveling Merchant drafts: {exc}\n")


if __name__ == "__main__":
    main()
