"""Emit a non-installing, digest-bound Winch asset bundle for the first berth."""
import argparse
from copy import deepcopy
import hashlib
import json
import math
from pathlib import Path
import re
import tempfile
import zipfile

from pier_candidate import DOCK_ID, v
from market_candidate import COUNTER_ID, SPEAKER_ID
from merchant_candidate import YARD_ID, HULL_ID
from harvest_candidate import ID as HARVEST, WICKSPRAT
from native_seed import measured_candidate, read_seed
from auto_berth_seed import measured_auto_candidate, read_auto_seed

MAX_SIZE = 8 * 1024 * 1024
KEYS = {
    "Assets/Docks/" + DOCK_ID + ".json",
    "Assets/POI/Dock/" + DOCK_ID + ".json",
    "Assets/POI/Harvest/" + HARVEST + ".json",
    "Assets/Localization/en.json",
    "Assets/GridConfigs/" + COUNTER_ID + ".json",
    "Assets/GridConfigs/" + YARD_ID + ".json",
    "Assets/Shops/" + COUNTER_ID + ".json",
    "Assets/Shops/" + YARD_ID + ".json",
}
FISH = (WICKSPRAT, "omnivareth.drownedledger.brassfin", "omnivareth.drownedledger.wake-eel")
CHART_DESK = "omnivareth.drownedledger.lastlight.chart-desk"
CHART_NODE = "DrownedLedger_LastLightChartDesk"
CHART_YARN = "Assets/Dialogues/DrownedLedgerChartDesk.yarn"
CHART_SOURCE = Path(__file__).resolve().parents[2] / "content/last-light/DrownedLedgerChartDesk.yarn"
CATALOG = tuple(path for fish in FISH for path in (
    f"Assets/Items/Fish/{fish}.json", f"Assets/Textures/{fish}.png",
))
ENGINE_IDS = tuple("omnivareth.drownedledger.engine.lantern-piston.r"+str(rank) for rank in range(3))
ENGINE_CATALOG = tuple(f"Assets/Items/Engines/{item}.json" for item in ENGINE_IDS)
ENGINE_PAIR_STOCK = {"itemData": ENGINE_IDS[0], "count": 2, "chance": 1}
NUM = r"([-+]?\d{1,6}\.\d{2})"
SOUNDING = re.compile(
    rf"\[Drowned Ledger\] Berth sounding v1: dockX={NUM} dockZ={NUM} "
    rf"berthX={NUM} berthZ={NUM} waterY={NUM} minDepth=([0-9]+\.[0-9]{{3}}) probes=15; advisory only\.$"
)
DLC = "[Drowned Ledger] All three gameplay DLC entitlements verified."


def depth_evidence(text):
    latest = text.rfind(DLC)
    if latest < 0 or "Survey inactive." in text[latest:]:
        raise ValueError("No latest all-DLC native session.")
    rows = [m for l in text[latest:].splitlines() if (m:=SOUNDING.search(l))]
    if not rows:
        raise ValueError("No usable native berth sounding in this session.")
    x, z, bx, bz, y, depth = map(float, rows[-1].groups())
    if depth <= 0 or math.dist((x,z),(bx,bz)) <= 0 or abs(y) > 50:
        raise ValueError("Invalid berth geometry or native depth.")
    return (x,z), (bx,bz), y


def checked_assets(review, log):
    if review.get("status") != "private-review-only-never-auto-install" or review.get("port") != "last-light" or review.get("circuitPilot") is not True:
        raise ValueError("Supply the review-only first berth envelope.")
    if review.get("evidenceSha256") != hashlib.sha256(log.encode("utf-8")).hexdigest():
        raise ValueError("The review is not bound to this exact survey log.")
    root = review["assets"]
    if set(root) != KEYS:
        raise ValueError("First berth must have exactly the expected native asset files.")
    dock = root[f"Assets/POI/Dock/{DOCK_ID}.json"]
    if dock["dockData"] != DOCK_ID or dock["prefab"] != "MAKESHIFT" or len(dock["dockSlots"]) != 1:
        raise ValueError("Unexpected dock or slot configuration.")
    mode = review.get("measuredSeed")
    measured = mode in {"one-approach-v2","auto-pontoon-v3"}
    if mode == "auto-pontoon-v3":
        proof_dock, proof_slot, proof_fish, water, _, proof_speaker, proof_stock = read_auto_seed(log)
    elif measured:
        _, proof_dock, proof_slot, proof_fish, water, proof_speaker, proof_stock = read_seed(log)
    else:
        proof_dock, proof_slot, water = depth_evidence(log)
    p = dock["location"]
    r = dock["rotation"]
    a = dock["dockSlots"][0]["position"]
    if not all(math.isfinite(float(v)) for v in (p["x"],p["y"],p["z"],r["y"],a["x"],a["z"])):
        raise ValueError("Non-finite dock placement.")
    s, c = math.sin(math.radians(r["y"])), math.cos(math.radians(r["y"]))
    slot = (p["x"]+a["x"]*c+a["z"]*s, p["z"]-a["x"]*s+a["z"]*c)
    tolerance, height_tolerance = (.025, .025) if measured else (2., .25)
    if (math.dist((p["x"],p["z"]),proof_dock) > tolerance or
        math.dist(slot,proof_slot) > tolerance or abs(p["y"]-water) > height_tolerance):
        raise ValueError("The generated dock and boat slot don't match the native sounding.")
    (buyer,), (yard,), (upgrades,) = dock["markets"], dock["shipyards"], dock["upgraders"]
    speaker = buyer["speakerData"]
    if not SPEAKER_ID.fullmatch(speaker) or {buyer["id"],yard["id"],upgrades["id"]} != {COUNTER_ID,YARD_ID,HULL_ID} or any(
        m["speakerData"] != speaker for m in (yard,upgrades)
    ) or not yard["allowRepairs"]:
        raise ValueError("The same native merchant must provide all three services.")
    if buyer["itemSubtypesBought"] != ["FISH"] or buyer["bulkItemSubtypesBought"] != ["FISH"]:
        raise ValueError("The first market buys fish only.")
    fish = root[f"Assets/POI/Harvest/{HARVEST}.json"]
    if measured:
        location = fish["location"]
        if (math.dist((location["x"],location["z"]),proof_fish) > .025 or
            abs(location["y"]-water) > .025 or speaker != proof_speaker or
            root[f"Assets/Shops/{YARD_ID}.json"]["alwaysInStock"] != proof_stock):
            raise ValueError("The fishing spot or merchant differs from the measured seed.")
    if (fish["items"] != [WICKSPRAT] or fish["nightItems"] != [WICKSPRAT] or
        fish["startStock"] != 2 or fish["maxStock"] != 2 or fish["doesRestock"] is not False):
        raise ValueError("Expected the bounded two-catch Wicksprat pilot.")
    return root


def bundle_bytes(review, log, catalog, renewable=False, engine_pilot=False):
    assets = deepcopy(checked_assets(review, log))
    dock = assets[f"Assets/POI/Dock/{DOCK_ID}.json"]
    if dock.get("characters"):
        raise ValueError("Refusing unexpected pre-existing dock dialogue.")
    dock["characters"] = [{
        "id": CHART_DESK, "titleKey": CHART_DESK+".name", "alwaysShow": True,
        "speakerData": dock["markets"][0]["speakerData"], "speakerRootNodeOverride": CHART_NODE,
        "position": v(.7, 1.1, 1.75), "vCam": v(5, 3.1, 4.4), "lookAtTarget": v(0, .4, 0),
        "isIndoors": False, "icon": "FishIcon",
    }]
    assets["Assets/Localization/en.json"][CHART_DESK+".name"] = "Charts & Workshop"
    localization = json.loads((catalog/"Assets/Localization/en.json").read_text())
    items = FISH + ENGINE_IDS if engine_pilot else FISH
    labels = {item + "." + key for item in items for key in ("name", "desc")}
    if engine_pilot:
        # Stock only the starter. Upgraded items are never handed to a new save
        # or sold; the guarded workshop will eventually own their creation.
        yard = assets[f"Assets/Shops/{YARD_ID}.json"]["alwaysInStock"]
        if any(i in yard for i in ENGINE_IDS):
            raise ValueError("Engine pilot already appears in reviewed native stock.")
        # A merge needs two separate units. Winch's string shorthand
        # defaults to one, so keep one stock row with an explicit count.
        yard.append(dict(ENGINE_PAIR_STOCK))
    if any(not isinstance(localization.get(key), str) or not localization[key].strip() for key in labels):
        raise ValueError("Original ranked catch text is incomplete.")
    native_text = {key: localization[key] for key in sorted(labels)}
    payload = {k: json.dumps(v,indent=2,allow_nan=False).encode() for k,v in assets.items()}
    if renewable:
        path = f"Assets/POI/Harvest/{HARVEST}.json"
        data = dict(assets[path], doesRestock=True)
        payload[path] = json.dumps(data,indent=2,allow_nan=False).encode()
    payload["Assets/Localization/en.json"] = json.dumps({**assets["Assets/Localization/en.json"], **native_text},
                                                         indent=2,allow_nan=False).encode()
    for path in CATALOG + (ENGINE_CATALOG if engine_pilot else ()):
        asset = catalog/path
        if asset.is_symlink() or not asset.is_file() or asset.stat().st_size > MAX_SIZE:
            raise ValueError("Missing original ranked catch asset.")
        payload[path] = asset.read_bytes()
    payload[CHART_YARN] = CHART_SOURCE.read_bytes()
    payload["PRIVATE-BERTH-RECEIPT.json"] = json.dumps({
        "status":"review-artifact-not-an-installer",
        "surveySha256": review["evidenceSha256"],
        "shoalRestock": "native-cadence" if renewable else "disabled",
        "enginePilot": "lantern-piston-v1" if engine_pilot else "disabled",
        "restockMustTest": ["deplete, leave, wait in-game, and catch again without reloading"]
                           if renewable else [],
        "files": {path:hashlib.sha256(data).hexdigest() for path,data in sorted(payload.items())},
        "mustTest":["DLC gate","copy-only profile","sail to berth","rest","native sale and buy",
                    "Chart Desk through native dock UI; no workshop hotkey",
                    "ranked shoal catches through the stock fishing minigame",
                    "save/reopen on berth","remove add-on and recover at stock dock"],
    },indent=2).encode()
    return payload


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("review",type=Path, help="Review JSON or a literal dash to use a measured F3 seed.")
    p.add_argument("survey_log",type=Path)
    p.add_argument("output",type=Path)
    p.add_argument("--renewable", action="store_true", help="Opt into ordinary native shoal recovery for a copied-save test.")
    p.add_argument("--auto-berth", action="store_true", help="Use a v3 candidate recorded at a stock pontoon.")
    p.add_argument("--engine-pilot",action="store_true",help="Include the opt-in three-rank native engine catalog.")
    a=p.parse_args()
    try:
        live = a.review == Path("-")
        if a.auto_berth and not live:
            raise ValueError("--auto-berth requires a live log with review set to dash.")
        if any(x.stat().st_size > MAX_SIZE for x in ((a.survey_log,) if live else (a.review,a.survey_log))):
            raise ValueError("Review and log must each be below 8 MiB.")
        out=a.output.resolve()
        if a.output.is_symlink() or out.exists() or out.suffix != ".zip" or any(
            part.lower() in {"steamapps","mods"} for part in out.parts[:-1]
        ):
            raise ValueError("Choose a new ZIP outside every Steam or Mods folder.")
        log = a.survey_log.read_text(encoding="utf-8-sig")
        review = (measured_auto_candidate(log) if a.auto_berth else measured_candidate(log)) if live else json.loads(a.review.read_text(encoding="utf-8-sig"))
        data=bundle_bytes(review, log,
                          Path(__file__).resolve().parents[2]/"content/native-catalog", renewable=a.renewable, engine_pilot=a.engine_pilot)
        with tempfile.TemporaryFile() as tmp:
            with zipfile.ZipFile(tmp,"w",zipfile.ZIP_DEFLATED) as z:
                for path,contents in sorted(data.items()): z.writestr(path,contents)
            tmp.seek(0)
            with out.open("xb") as saved: saved.write(tmp.read())
        print(f"Private review bundle only: {out}")
    except (OSError,TypeError,KeyError,ValueError) as exc:
        p.exit(2, f"Berth review: {exc}\n")


if __name__ == "__main__":
    main()
