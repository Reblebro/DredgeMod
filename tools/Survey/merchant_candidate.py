"""Build Last Light's traveling merchant review draft from native IDs."""
import argparse
import json
from pathlib import Path

from market_candidate import SPEAKER_ID, add_market
from pier_candidate import DOCK_ID, pier_candidate, port_keys, v

YARD_ID = "omnivareth.drownedledger.lastlight.traveling-merchant"
HULL_ID = "omnivareth.drownedledger.lastlight.hull-upgrades"
YARD_GRID = "OMNIVARETH_DROWNEDLEDGER_LASTLIGHT_YARD"


def merchant(review, speaker, stock):
    if (not 1 <= len(stock) <= 8 or len(set(stock)) != len(stock) or
            any(not SPEAKER_ID.fullmatch(x) for x in stock)):
        raise ValueError("Provide one to eight distinct, verified native equipment item IDs.")
    review = add_market(review, speaker)
    prefix, _, _, _ = port_keys(review.get("port", "last-light"))
    dock_id = prefix + ".berth"
    yard_id = prefix + ".traveling-merchant"
    hull_id = prefix + ".hull-upgrades"
    yard_grid = prefix.upper().replace(".", "_") + "_YARD"
    assets = review["assets"]
    dock = assets[f"Assets/POI/Dock/{dock_id}.json"]
    assets[f"Assets/Docks/{dock_id}.json"]["speakers"] = [speaker]
    dock["shipyards"] = [{
        "id": yard_id, "titleKey": yard_id+".name",
        "speakerData": speaker, "icon": "WheelIcon",
        "alwaysShow": True, "isIndoors": False,
        "position": v(-1.3, 1.1, 1.7), "vCam": v(5, 3, 4.5), "lookAtTarget": v(0, .35, 0),
        "allowRepairs": True, "allowBulkSell": False,
        "itemTypesBought": ["EQUIPMENT"],
        "itemSubtypesBought": ["ENGINE","ROD","LIGHT","NET","POT"],
        "marketTabs": [{"gridKey": yard_grid, "titleKey": yard_id+".name",
                        "tabSprite": "WheelIcon", "isUnlockedBasedOnDialogue": False}],
    }]
    dock["upgraders"] = [{
        "id": hull_id, "titleKey": hull_id+".name", "alwaysShow": True,
        "icon": "GeneralEquipmentIcon", "speakerData": speaker, "isIndoors": False,
        "position": v(-2.7, 1.20, -1.55), "vCam": v(6.0, 3.1, -4.4), "lookAtTarget": v(0, .5, 0),
    }]
    assets[f"Assets/GridConfigs/{yard_id}.json"] = {
        "gridKey": yard_grid, "columns": 8, "rows": 8,
        "mainItemType": "EQUIPMENT", "mainItemSubtype": "ENGINE",
    }
    assets[f"Assets/Shops/{yard_id}.json"] = {
        "gridKey": yard_grid, "alwaysInStock": list(stock),
    }
    assets["Assets/Localization/en.json"].update({
        yard_id+".name": "Traveling Merchant",
        hull_id+".name": "Boat Upgrades",
    })
    review["merchantAcceptance"] = [
        "Resolve the actual traveling merchant speaker and every stock ID in the installed game.",
        "Sell fish once through her Fish Counter, then buy and equip one legitimate part.",
        "Open Boat Upgrades: retain base game material, hull tier, and storage rules.",
        "Verify repairs affect only the native boat and normal stock prices apply.",
        "Complete reload and uninstall checks using a copied save.",
    ]
    return review


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("log", type=Path)
    for key in ("center-x", "center-z", "water-y", "yaw"):
        p.add_argument("--"+key, type=float, required=True)
    p.add_argument("--native-speaker", required=True)
    p.add_argument("--native-stock", action="append", required=True)
    p.add_argument("--confirm-clear-water", action="store_true")
    p.add_argument("--circuit-pilot", action="store_true")
    a = p.parse_args()
    try:
        if a.log.stat().st_size > 8 * 1024 * 1024:
            raise ValueError("Use a survey log below 8 MiB.")
        log = a.log.read_text(encoding="utf-8-sig", errors="replace")
        pier = pier_candidate(log, (a.center_x, a.center_z), a.water_y, a.yaw, a.confirm_clear_water, circuit_pilot=a.circuit_pilot)
        print(json.dumps(merchant(pier, a.native_speaker, a.native_stock), indent=2))
    except (OSError, ValueError) as exc:
        p.exit(2, f"Merchant candidate: {exc}\n")


if __name__ == "__main__":
    main()
