# Last Light: native terrain proof

The normal Drowned Ledger build does not contain the island mesh, loader, or
activation setting. This authoring proof only exists in an explicit build:

```bash
dotnet build src/Winch -c Release -p:LastLightTerrainDev=true -o /tmp/last-light-geometry
```

The three DLC entitlements must pass in a loaded DREDGE session before the
component is created. The developer build does nothing without the
`DROWNED_LEDGER_TERRAIN_PREVIEW` environment value
`X,MEASURED_WATER_Y,Z,YAW`. These are the terrain center and rotation for
the original Last Light mesh. Do not use sample coordinates, a guessed
waterline, or the lethal crossing. First confirm we are inside the boundary
with clearance for the entire island envelope and the actual approach,
rather than only the visible reef. Use a copied save for the native proof.

With four fields the terrain is visual only. Add a fifth field only when the
correct stock collision layer has been established independently. Unknown
layers, a missing or incompatible shader, an unloaded boat, and centers too
near or far from the boat fail without creating terrain. The mesh and
material are removed on world change or returning to the title screen.
No scene is loaded or swapped, and the player is never relocated.

Native acceptance: first load without the option (stock world unchanged);
mount visually on surveyed water; sail past the front and rear without a
scene transition; then test collision on the confirmed layer. The dev
preview only draws Last Light terrain. Piers, docking interactions, the
market, fish spots, and official world map placement are separate gates.

## Author the first berth and fishing spot together

Use the explicitly opt-in terrain origin and a real completed two-way F7/F8
survey with measured waterline. Keep the terminal output outside the game's
Mods folder:

```bash
python3 -B tools/Survey/pier_candidate.py ./survey.log \
  --center-x CENTER_X --center-z CENTER_Z --water-y WATER_Y --yaw YAW \
  --confirm-clear-water
```

This joins the proposed Last Light terrain center, a Winch makeshift dock,
one seaward boat berth, and the two-fish Wicksprat spot in one review envelope.
The planned berth must be close to the actual departure, the catch has to be
a short sail away, and recorded track segments and marks must not cut into
the terrain envelope plus clearance. This checks only the mod geometry around
logged samples. It cannot clear stock rocks, threats or the world boundary.
It doesn't write assets, patch the stock map, generate a shop, or teleport.

The envelope is not an installable Winch package. Winch's static POI loader
can stage files before our DLC check. Do not copy its assets into a normal
install. Use the [pinned v0.6.2 loader source and examples](https://github.com/DREDGE-Mods/Winch/tree/4b3e226d8217e5887e9045d639cb54cc0f8ab37e)
to check schema, then verify load order and entitlement failure before any
private runtime package. The first runtime gate remains normal approach,
dock, undock without clipping, catch, sell, reload and uninstall on a copied
save. There is no late unlock for the island in the normal build.

## Include the first native sale counter

For a private review, run `tools/Survey/market_candidate.py` with the same
survey and terrain arguments plus `--native-speaker VERIFIED_NATIVE_ID`.
Use a fishmonger ID confirmed in the actual Winch speaker registry; a
guess or the display name is not evidence. The script adds a named native
MarketDestination, a separate empty stock grid and fish-only sale rules.
It writes no files and does not create a fake payout or an upgrade receipt.

Use the output checklist to verify a single sale and a bulk sale against
cargo and the native wallet in DREDGE, including after opening the counter
again. Only then connect upgrade spending. Keep the whole envelope out of
normal Mods folders until DLC gating and save/uninstall runs are proven.

## Traveling Merchant stall

`merchant_candidate.py` extends the reviewed fishing berth with three native
interactions for one verified traveling merchant: the Fish Counter buys
fish, the Shipyard sells a small stock list and repairs the boat, and Boat
Upgrades opens the native upgrade path without skipping hull prerequisites.
Use the existing survey/terrain arguments and add a verified
`--native-speaker` plus one `--native-stock` argument per verified native
equipment ID. The input uses actual game IDs, not invented inventory names.
The script emits a review envelope only, not a playable package.

The separately compiled harbor ledger uses F4 for local chart-study upgrades
and F6 to show farther and higher-value **existing** stocked fishing leads.
It does not restock the sea or alter the base price of a fish. Shore
installation and exotic-fish placement are independent next steps.
