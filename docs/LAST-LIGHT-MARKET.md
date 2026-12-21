# Last Light in Stellar Basin

This review build continues Last Light for Steam DREDGE 1.5.3 (build 2879, Steam build 20206241) and Winch 0.6.2. It requires Blackstone Key, The Pale Reach and The Iron Rig. It keeps the berth and progression IDs used by existing Last Light saves. Use a paired private game and save copy.

## Play the loop

1. Look for the amber beacon at Last Light in open water east-southeast of the **Research Outpost**. Approach from the outside of the basin. Sail straight out from the berth to find **Starwater Shoal**, marked by a spiral current and blue and violet stars. Bring a coastal rod. The shoal never runs out of fish.
2. Dock at Last Light and sell your catch at the **Fishmonger**. Sale prices follow DREDGE's native market and freshness rules.
3. Open **Charts & Workshop** and choose **Upgrade the shoal or file catch reports**. Each chart shows its price, the new catch, and the rod you need. The game keeps your balance and rank if the shoal cannot be verified.
4. Buy two Lantern Pistons at the **Shipyard** and put both undamaged engines in **My Storage**. Close Storage, open **Charts & Workshop**, file your catch reports, and select **Merge Lantern Pistons from storage**. The quote lists the donor slots, thrust and 60-credit fee. The first donor's slot receives the upgraded engine. Return to the Shipyard to install it in an engine slot.

Cash pays for fish charts and Shipyard items. Catch reports pay workshop credits for merges and equipment at the bench. The Fishmonger sale and reporting can both count the same catch.

| Chart | Price | Catch | Rod |
| --- | ---: | --- | --- |
| Starter | Free | Red Snapper ($13, day), Firefly Squid ($15, night) | Coastal |
| 1 | $40 | Coral Grouper (day), Glowing Octopus (night), both $40 | Shallow |
| 2 | $110 | Mahi Mahi ($60) | Advanced oceanic |
| 3 | $280 | Hammerhead Shark ($175) | Oceanic |
| 4 | $620 | Parallax Eel ($900) | Oceanic |
| 5 | $1,400 | Eventide Ray ($1,600) | Oceanic |

Fish prices in the chart are base values. Hammerhead is the highest-priced repeatable non-aberrant rod catch in the installed game catalogue. Its native Gazing Shark aberration has a $425 base value. The original exotic trophy locations keep their usual rules. The two new species appear after Hammerhead and both are worth more than Gazing Shark.

Existing copied Last Light saves retain their paid chart rank, credits, reports and cargo. A save made at Last Light opens at the relocated berth. Earlier mod fish remain registered for cargo compatibility.

## Install into a paired copy

Close DREDGE. Verify the ZIP against the SHA-256 published with it before running the installer. Extract `install-last-light.py` from the ZIP, then run it with `install --stage /path/to/private-copy --archive /path/to/zip --sha256 <digest>`. A private copy contains `game`, `prefix`, `proton`, `runtime`, and matching profile markers. The installer prints the launch command and any previous mod backup ID. Both the installer and launcher check the Steam build, Winch version, private paths and DREDGE Steam Cloud state. Steam must be running for its native DLC ownership check.

Run the same installer with `rollback --stage /path/to/private-copy --backup <ID>` to restore the previous mod, or `uninstall --stage /path/to/private-copy` to move the mod out of the copy. Rollback and uninstall retain saves. Keep a pre-mod copy of your saves if you want to return to the original game after equipping mod items or leaving your boat at a mod dock.

## Build

```sh
bash tools/Steam/build_last_light_market.sh
```
