# Last Light Market

This review build continues Last Light for Steam DREDGE 1.5.3 (build 2879, Steam build 20206241) and Winch 0.6.2. It requires Blackstone Key, The Pale Reach and The Iron Rig. It keeps the berth and progression IDs used by existing Last Light saves. Use a paired private game and save copy.

## Play the loop

1. Bring a coastal rod and fish the shoal just outside Last Light's berth. The starting catch is Wicksprat, with a listed value of $45. The shoal refills on DREDGE's normal schedule.
2. Dock at Last Light and sell your catch at the **Fishmonger**. Sale prices follow DREDGE's native market and freshness rules.
3. Open **Charts & Workshop** and choose **Upgrade the shoal or file catch reports**. Buy the $60 Brassfin chart to catch fish worth $58. The $140 eel chart then unlocks Lamplight Eel ($70, day) and Wake Eel ($72, night) at the same spot. The game keeps your balance and rank if the shoal cannot be verified.
4. To try the engine bench, buy two Lantern Pistons at the **Shipyard**. Put both undamaged engines in the dock's storage. Close storage, visit **Charts & Workshop**, file your catch reports, then choose **Merge Lantern Pistons from storage**. Review the donor slots, thrust and 60-credit fee. The intended result takes the first engine's storage slot. The live merge and equipped-engine restart still need verification.

Cash pays for fish charts and Shipyard items. Catch reports pay workshop credits for merges and equipment at the bench. The Fishmonger sale and reporting can both count the same catch.

## Install into a paired copy

Close DREDGE. Verify the ZIP against the SHA-256 published with it before running the installer. Extract `install-last-light.py` from the ZIP, then run it with `install --stage /path/to/private-copy --archive /path/to/zip --sha256 <digest>`. A private copy contains `game`, `prefix`, `proton`, `runtime`, and matching profile markers. The installer prints the launch command and any previous mod backup ID. Both the installer and launcher check the Steam build, Winch version, private paths and DREDGE Steam Cloud state. Steam must be running for its native DLC ownership check.

Run the same installer with `rollback --stage /path/to/private-copy --backup <ID>` to restore the previous mod, or `uninstall --stage /path/to/private-copy` to move the mod out of the copy. Rollback and uninstall retain saves. Keep a pre-mod copy of your saves if you want to return to the original game after equipping mod items or leaving your boat at a mod dock.

## Build

```sh
bash tools/Steam/build_last_light_market.sh
```
