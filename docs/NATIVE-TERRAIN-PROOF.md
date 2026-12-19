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

F2 opens a Traveling Merchant page from the native dock registry. It selects
a loaded stock pontoon only if it actually offers both a fish buyer and a
shipyard. Hull upgrades are shown only if the dock has that destination.
There is no remote trade, teleport, invented stock, or guaranteed safe route.
A developer build may prefer a closer Last Light berth if the loaded custom
assets pass the same-speaker check for all three services. This lookup does
not install the new merchant.

## Ranked shoal proof

In the opt-in native circuit build, the first and second harbor chart upgrades
can also change what one eligible Last Light shoal yields. The circuit must
be active and a viable stock fish pool must be present beside the approach
buoy. The rank adapter substitutes one entry using an ordinary fish already
found in a loaded nearby pool. It preserves the pool length, other fish,
cargo footprint, tackle and minigame type, day/night requirements, identity,
remaining stock and restock rules. Shared definitions, special fish,
quest requirements, weighted or time-specific pools are skipped. The original
list is restored when the circuit clears or the session ends, unless another
mod has independently replaced it. There are no custom fish IDs in the
player's inventory. Test the actual catch on a copied save before offering
the ranked shoal to players; if no compatible shoal is loaded, make no change.

## One merchant across the chain

Last Light, Gallows Keys and Bellmouth reuse one native Traveling Merchant
speaker. Each has independent native fish-counter, equipment, and hull
upgrade destination IDs. Starter, reef and deepwater stock lists use
distinct verified game item IDs: no new character models, voice sets,
duplicate vendor inventory, or alternate player wallet are needed.

`tools/Survey/shared_merchant.py PLAN.json` takes a single verified
`nativeSpeaker` and three `ports` entries keyed `last-light`,
`gallows-keys`, and `bellmouth`. Each entry contains its own approved
`pier` evidence envelope and `stock` array of native item IDs. Generate
that pier with the correct port type. The assembler refuses incomplete,
overlapping, duplicated, or differently labeled port drafts. It does not
prove that a continuous route connects those ports. In a developer build F2
prefers a closer island merchant only when the loaded fish counter, shop,
and hull-upgrade desk all resolve the same actual speaker, consistently
across loaded island ports. Otherwise F2 preserves the stock pontoon option.

The outer port envelopes are review-only; the early generic harvest pilot
is not the final dark-water fish roster. Do not install the compiled review
JSON without native placement, save/reload, uninstall, and DLC checks.

## Rest, save, and removal gate

Axl's Steam report exposed a private harvest-manager field despite a clean
reference build. F3 now obtains water height from the native WaveController. F6 and the
experimental ranked shoal enumerate active scene harvest objects through
Unity's public scene query instead. This fixes that specific access path;
it does not bypass water or obstacle checks.

Before offering a custom dock in the F2 guide, the developer build now looks
for the registered Winch dock and boat slot, native Rest and Undock actions,
fish counter, shipyard, upgrades, and a loaded stock recovery dock.
Winch v0.6.2's `ExtendedSaveData` stores the custom dock ID in its sidecar;
when writing the base save it resets a modded dock to the stock
`dock.outcast-isle` fallback. Verify that behavior in this build rather than
assuming it: on a copied save, dock normally, rest, sell fish, buy gear, save,
quit, and reopen at the new berth. Repeat with the add-on disabled and confirm
the stock recovery location and ordinary cargo/wallet still load. Do not
enable autosave on a new public berth before those checks. A scene registry
match alone is not a completed save or trading test.

## First small berth: connect the native evidence

The opt-in circuit now records one advisory 15-point depth/solid-clearance
line when its first island mounts. It reuses the F3 approach, with no extra
keypress or required survey voyage. The proposed Last Light berth is at
the scale of that same circuit scenery, not the full world-authoring mesh.
An unavailable or obstructed sounding does not prevent the scenery test.

For review in a copied profile, `merchant_candidate.py --circuit-pilot` binds
the smaller berth to the completed normal survey and to the verified shared
merchant ID. `first_berth_bundle.py REVIEW.json SURVEY.txt NEW.zip` requires the
exact same log (including the native sounding) and rejects discrepancies
between the authored dock, the boat slot and measured water. It writes one
fresh, hash-receipted review archive outside any Steam or Mods directory,
with only the native dock/stock/shop metadata and our Wicksprat, Brassfin,
and Wake Eel assets. Premium fish are not in the initial pool. It does not install a mod or write a save.

The bundle is not yet playable until the approval and live copied-save
test described above. Positive sampled depth does not clear the whole
channel or the world boundary. The normal mod remains unchanged.

### Staging the private playtest

Use the GitHub Actions artifact `drowned-ledger-private-berth-review-only`
from this exact review commit, not the normal or catalog build. It contains
only the opt-in mod assembly, its SHA-256, and a commit receipt. After the
measured-berth review ZIP exists, `tools/Steam/stage_berth_rehearsal.py --help`
shows how to combine that ZIP, the review assembly, a Winch 0.6.2 game
installation and the DREDGE save directory into one disposable test folder.
No Steam options, live game files, other mods, or original saves are changed.
It does not change Steam Cloud or launch the game. Load only the separate
save copy in an isolated runtime with cloud saves disabled. Do not launch this
copy through the normal library shortcut or point it at the normal profile.

A staged receipt is not a pass. The first run still has to dock, rest,
catch each rank's fish, trade, save, reload, and recover after removing the
island add-on on that isolated profile.

For the copied-profile test only, launch with both
`DROWNED_LEDGER_BERTH_REHEARSAL=1` and `DROWNED_LEDGER_RANKED_SHOAL=1`.
The developer assembly uses Winch’s per-slot mod save data to carry
the fishing chart, log, workshop credits, and tray/box upgrades through
a normal game save. It writes no progression to the vanilla wallet or
inventory. Confirm by buying a chart tier, saving normally, reopening the
same copy, and checking that tier and the catch pool. Open a second slot
and confirm it does not inherit the first slot’s ledger. Only the dev
assembly registers this participant; normal previews remain session-only.

Add `--renewable` to `first_berth_bundle.py` for the repeat-fishing trial.
This changes just the authored shoal's normal restock setting. Chart
purchases do not change its two-fish capacity or refill the spot. Verify
natural recovery by fishing it out, leaving, spending normal time in-game,
and returning for another catch without reloading or using debug commands.

### Single-approach berth and shoal review

The next F3 developer capture can provide a single native placement seed.
It samples a berth approach and the short leg to the fish, checks nearby
colliders, and resolves the original merchant and ordinary engine/rod
stock from her loaded pontoon. Use
`python3 tools/Survey/first_berth_bundle.py - WINCH-LOG.txt PRIVATE-TRIAL.zip --renewable`
to build the private dock/shop/harvest package from that capture, with no
manual F7/F8 marks. If any sample or vendor is missing, the tool produces
nothing. This is only permission to assemble a copied-save playtest, not
proof of safe continuous travel, settling at the pier, or save compatibility.

### Automatic pontoon alternative

The fixed offshore berth failed its live water/solid gate. Do not keep
resampling those coordinates. A separate development build can set
`DROWNED_LEDGER_AUTO_BERTH=1` to sample once during **ordinary docking** near an
active stock merchant pontoon. The player doesn't press F3 or travel to a test
mark. The search tests up to twelve bounded positions, one candidate per frame.
It requires the actual loaded fish buyer and shipyard to share the stock speaker
and reads her actual engine/rod catalog. It checks the pier, entry path and
separate shoal against native water/solid readings and existing sites. The
automatic scout also checks the actual island model envelope, not only the
pier: stock obstacles, fish, native collision layers and boat/slot clearance.
It withholds a candidate that only makes a valid pier, not a clear island.
There also has to be a continuous sampled water corridor to the approach from
outside the stock pontoon's boat slot, bypassing the proposed rock. The scout
tries both sides; these checks do not prove departure, docking, or world bounds. It never
spawns objects, changes saves or transmits results. Keep this flag off for
public builds.

A successful live v3 result can produce the same digest-bound **copy-only**
berth plus renewable shoal trial, using
`python3 tools/Survey/first_berth_bundle.py - WINCH-LOG.txt PRIVATE-TRIAL.zip --auto-berth --renewable`.
The survey checks the prospective landmass footprint but does not place it. A clear sample is not continuous hull
clearance, safe world bounds, or proof of docking, shop, catch or save behavior.
These still need a runtime pass before packaging a playable build.

For the local copied-save path, no intermediate ZIP or log handoff is needed.
With DREDGE closed, use the approved automatic-berth review DLL and its exact
recorded digest:
```sh
python3 tools/Steam/stage_berth_rehearsal.py --local-pontoon \
  --game "$GAME" --saves "$SAVES" --assembly "$REVIEW_DLL" \
  --assembly-sha256 "$REVIEW_SHA256" --output "$NEW_PRIVATE_FOLDER"
```
This reads the stock Winch installation's default latest session log for the
candidate and creates the same private rehearsal assets in a new directory.
The renewable shoal and shared merchant data are validated as part of the
bundle. It neither installs into Steam nor launches the copy. Keep live saves,
logs, and Steam Cloud out of the isolated runtime. The copy and its receipt are
not proof of launch or gameplay.

In the copied-save ranked-shoal mode, native rod catches from the authored
Last Light shoal feed the ledger immediately, even before the player opens it.
Other catches do not count in this mode. The fish remain in the native hold
for sale to the Traveling Merchant. At Last Light, choose **Chart Desk**
in the native dock menu to file reports and buy Brassfin and Wake Eel charts
from the same merchant. No workshop hotkey is needed. F6 remains an optional
diagnostic showing the current shoal catch and offset. This does not credit cash directly
or modify the base-game wallet, inventory, or a vanilla fish pool.

The staged receipt lists flags for the **isolated runtime**, not normal Steam
launch options. With the optional berth-landfall flag, the 320-triangle Last
Light model is positioned behind the actual loaded dock slot, not on the old
offshore coordinates. It is withheld if the oriented footprint hits solids
or overlaps a loaded fishing site. The pier and shoal still function on their
own. The headland is visual only until boat collisions can be tested in game.

Optional collision rehearsal, still copied-save only: enable
`DROWNED_LEDGER_BERTH_COLLISION=1` together with the berth-landfall flag.
Attachment requires a loaded stock pontoon solid on the game's existing
player-collision layer, an active native hull collider, permitted native layer
interaction, and clearance from both the hull and berth. It otherwise remains
visual. The regular staging flags do not enable collision. A separate
native-hull contact line distinguishes a witnessed impact from a constructed
mesh collider. Neither line proves docking, recovery, or save compatibility.

The staging tool makes two matching rehearsal identity files, one in each copy.
Keep both with their own rehearsal; do not put them in the live game or save
folder. The review mod checks the save strategy's actual slot paths. Without a
match it does not activate the ranking, shoreline, or persistent workshop.
This is an additional check, not isolation or a launcher: do not launch the
staged mod until its disposable Proton profile is set up independently of the
real profile with Steam Cloud unavailable. Stock DREDGE and Winch asset loading
are outside the workshop guard. The receipt always says routing is unverified.

The chart uses a separate Last Light dialogue node; it does not replace the
merchant's dialogue elsewhere. Test it using ordinary dock controls, including
leave without spending, repeat confirmation, and saving/reopening the chart.

A chart purchase is only paid after the native shoal accepts the new fish.
If the pool is unavailable or the new fish does not resolve, verify both the
credit balance and the prior catch remain unchanged.

For an automatic pontoon test, the local staged receipt also records the
successful side of the bypass, reconstructs five ordered world X/Z waypoints
from open water to the berth, and reports the route length in game units.
The receipt explicitly says the corridor was sampled, **not sailed**. An old
dock-only automatic seed remains readable for analysis but cannot stage the
local rehearsal. The live session log never leaves the testing machine.

When the island mounts, six small amber spars can mark both edges of the final
turn into the native dock. The pattern requires open water and space around all
six markers, stays outside the surveyed central lane, and creates no colliders
or dynamic lights. If any mark is blocked, the entire visual pattern is omitted
without changing the dock, shoal, or island. The distant approach still uses
the measured pontoon corridor, not the lanterns as proof of clearance.

### Check the owned game before launch

The mod SDK exposes some fields that are not public in retail DREDGE.
For a local, owned installed copy, scan the exact build before an in-game
test. This opens both files as metadata, never loads or uploads the game
assembly, and flags direct members known to be nonpublic in retail:
```sh
dotnet run --project tools/RetailApi -c Release --   '<copied DREDGE>/DREDGE_Data/Managed/Assembly-CSharp.dll' '<build>/DrownedLedger.dll'
```
This is a visibility check, not a complete API signature or runtime proof.
The copied game now uses the public dock and save strategy APIs where
available, with narrow reads of the existing stock, slot count, and fish
traits. The read-only scout is restricted to a staged marker next to the
copied executable. It can sample the current stock pontoon when launched
in scout mode without enabling workshop writes. Rest, trade and saves
still require native runtime verification.

### Steam copied-save island test

Register the two unique Last Light shore inventory grid keys using Winch's
enum-holder registration before loading any related native assets. Do not
borrow the existing Traveling Merchant grids. The shoreline may meet only
the static foundation of its own authored pier behind the clear native slot;
all unrelated hull-colliding obstacles still reject it. A smaller rock can
fit wholly within the previously measured envelope. The retail renderer can
strip generic shaders; the island may clone a supported in-game material
without changing the original. Safe terrain keeps using the private save
path witness, even if the optional saved chart cannot be attached.

The first authorized Steam/Proton copied-save test registered the native
dock and shoal, restored the workshop at rank zero, mounted the island
mesh, and attached its native hull-layer collider. It did not demonstrate
a sailed entrance, an actual collision, or use of the new services.
