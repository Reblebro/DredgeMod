"""Add Last Light’s native sale counter to an eligible pier review draft."""
import argparse
import json
import re
from pathlib import Path

from pier_candidate import DOCK_ID, pier_candidate, port_keys, v

COUNTER_ID = "omnivareth.drownedledger.lastlight.fish-counter"
COUNTER_KEY = COUNTER_ID + ".name"
GRID = "OMNIVARETH_DROWNEDLEDGER_LASTLIGHT_FISH_COUNTER"
SPEAKER_ID = re.compile(r"[A-Za-z0-9_.-]{1,80}")


def add_market(review, speaker):
    if not SPEAKER_ID.fullmatch(speaker):
        raise ValueError("Supply the verified native fishmonger speaker ID (not its display name).")
    if review["status"] != "private-review-only-never-auto-install":
        raise ValueError("The native market requires a reviewed pier envelope.")
    assets = review["assets"]
    prefix, _, _, _ = port_keys(review.get("port", "last-light"))
    dock_id = prefix + ".berth"
    counter = prefix + ".fish-counter"
    grid = prefix.upper().replace(".", "_") + "_FISH_COUNTER"
    title = counter + ".name"
    dock = assets[f"Assets/POI/Dock/{dock_id}.json"]
    if "markets" in dock:
        raise ValueError("A sale counter is already configured on this berth.")

    # Use Winch's normal MarketDestination trading path. No forced dialogue,
    # new wallet, boost, shop inventory, or repair service in the first test.
    dock["markets"] = [{
        "id": counter, "titleKey": title,
        "icon": "FishIcon", "alwaysShow": True, "isIndoors": False,
        "speakerData": speaker,
        "position": v(-1.50, 1.05, -1.25),
        "vCam": v(5.5, 3, -4), "lookAtTarget": v(0, .35, 0),
        "itemTypesBought": ["GENERAL"], "itemSubtypesBought": ["FISH"],
        "allowBulkSell": True,
        "bulkItemTypesBought": ["GENERAL"], "bulkItemSubtypesBought": ["FISH"],
        "sellValueModifier": .5,
        "allowSellIfGridFull": True, "allowRepairs": False, "allowStorageAccess": False,
        "marketTabs": [{"gridKey": grid, "titleKey": title,
                        "tabSprite": "FishIcon", "isUnlockedBasedOnDialogue": False}],
    }]
    assets["Assets/Localization/en.json"][title] = "Fish Counter"
    assets[f"Assets/GridConfigs/{counter}.json"] = {
        "gridKey": grid, "columns": 6, "rows": 6,
        "mainItemType": "GENERAL", "mainItemSubtype": "FISH",
    }
    assets[f"Assets/Shops/{counter}.json"] = {"gridKey": grid, "alwaysInStock": []}
    review["marketAcceptance"] = [
        "Open the native sale counter without a quest or dialogue requirement.",
        "Sell one Wicksprat: item leaves cargo once and the native wallet credits once.",
        "Bulk-sell fish: retain trinkets, equipment, and anything stored ashore.",
        "Close, re-open, dock again and reload: no free stock or duplicate credits.",
        "Remove the preview on a copied save and prove that it still opens.",
    ]
    return review


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("log", type=Path)
    for key in ("center-x", "center-z", "water-y", "yaw"):
        p.add_argument("--"+key, type=float, required=True)
    p.add_argument("--native-speaker", required=True, help="Fishmonger ID verified against the native registry.")
    p.add_argument("--confirm-clear-water", action="store_true")
    a = p.parse_args()
    try:
        if a.log.stat().st_size > 8 * 1024 * 1024:
            raise ValueError("Use a survey log below 8 MiB.")
        log = a.log.read_text(encoding="utf-8-sig", errors="replace")
        pier = pier_candidate(log, (a.center_x, a.center_z), a.water_y, a.yaw, a.confirm_clear_water)
        print(json.dumps(add_market(pier, a.native_speaker), indent=2))
    except (OSError, ValueError) as exc:
        p.exit(2, f"Market candidate: {exc}\n")


if __name__ == "__main__":
    main()
