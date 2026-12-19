# Last Light Market

This build continues DOT's native Last Light berth for DREDGE 1.5.3 and Winch 0.6.2. The current package is for the copied Steam/Proton rehearsal. It uses the original berth and progression IDs, so existing reports, gear and chart ranks carry forward in that copy.

## Play the loop

1. Fish at the shoal beside Last Light's dock. The starting catch is Wicksprat, with a listed value of $45. The shoal refills on DREDGE's normal schedule.
2. Dock at Last Light and sell your catch at the **Fishmonger**. Sale prices follow DREDGE's native market and freshness rules.
3. Open **Charts & Workshop** and choose **Upgrade the shoal or file catch reports**. Buy the $60 Brassfin chart to catch fish worth $58. The $140 eel chart then unlocks Lamplight Eel ($70, day) and Wake Eel ($72, night) at the same spot. The game keeps your balance and rank if the shoal cannot be verified.
4. For engine merging, buy two Lantern Pistons at the **Shipyard**. Put both undamaged engines in the dock's storage. Close storage, visit **Charts & Workshop**, file your catch reports, then choose **Merge Lantern Pistons from storage**. Review the quote and confirm. The result takes the first engine's storage slot. Matching +1 engines can be merged into +2.

Cash pays for fish charts and Shipyard items. Catch reports pay workshop credits for merges and equipment at the bench. The Fishmonger sale and reporting can both count the same catch.

## Install into an existing rehearsal

Close the rehearsal game. Unzip the package and replace `DrownedLedger.dll`, `mod_meta.json`, and `Assets` in the rehearsal's `Mods/omnivareth.drownedledger` folder. Back up that mod folder first. Keep the existing launcher and paired rehearsal markers. The package contains mod files only.

The normal Winch save lifecycle writes the chart rank alongside the active save. The release keeps the rehearsal's native save-path checks and the existing DLC checks. It does not contain a live-profile installer.

## Build

```sh
bash tools/Steam/build_last_light_market.sh
```
