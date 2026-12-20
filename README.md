# DREDGE: The Drowned Ledger

An unofficial expansion mod by Omnivareth. The outer chain has five islands,
a deep-water shipyard, giant towable catches, dangerous Sounding, and the Gilded
Wake casino. [Read the expansion blueprint](docs/DESIGN.md).

The [Last Light Market review](docs/LAST-LIGHT-MARKET.md) packages the native
shoal, Fishmonger, Shipyard, and engine bench for the copied berth rehearsal.

## Required game content

DREDGE with **Blackstone Key, The Pale Reach, and The Iron Rig**. Soundtrack
and artbook aren't gameplay dependencies. The target loader is **Winch 0.6.2**.
The in-game survey reads the game's own entitlement manager; missing or unknown
ownership disables the survey. The offline simulator uses clearly labelled
test fixtures, not actual ownership checks.

## Current checkpoint: Last Light and Tow Lab

- **Offline:** fish, sell, pay for the winch, tow a Cathedral Ray through
  sheltered or exposed water, and restore a Last Light snapshot before payout.
  Coordinates, movement, fishing and prices here are modeled, not inside DREDGE.
- **In-game test build:** F8 surveys the boat’s coordinates. F9 starts or cuts
  the opt-in Tow Lab: your existing boat motion drives a temporary visible
  tow line with a load and strain readout. It uses still water in-game for now
  and does not apply forces to the real hull. The lab does not write saves or
  money, create catch inventory, open Last Light, or unlock anything. Both
  tools require all three gameplay DLCs. Native game/Proton runtime is still
  unverified. See [Tow Lab design and checks](docs/TOW-LAB.md).
  If testing, use an isolated installation/profile and a copied save, never your
  only live save. To remove it, close the game and remove only this mod's folder.

The [Last Light survey instructions](docs/LAST-LIGHT-SURVEY.md) name four
placement samples needed for the real dock. Three authored fish entries and
original icon sources are staged separately and are not shipped in the probe.

### Reproduce

Requires the .NET 8 SDK. No game installation is needed for the build or offline
tests. Build references come from NuGet; do not redistribute the game or its
assemblies.

```sh
python3 -B -m unittest discover -s tools/Survey -v
dotnet run --project tools/Trial -c Release
dotnet run --project tools/Trial -c Release -- --demo
dotnet run --project tools/Trial -c Release -- --tow
dotnet build src/Winch -c Release
```

The GitHub workflow builds the test mod and retains only the project DLL, Winch
manifest, and this readme as a **test artifact**, not an expansion release.
After verifying the probe on the target install, use the actual chart and
coordinates to place one Last Light dock before adding the rest of the islands.

### Bellmouth charter rehearsal

[See the proposed expansion chart and build order](docs/CHART.md).

With .NET 8 installed, run `dotnet run --project tools/Trial -c Release -- --contracts` from the repo.
Pick the normal buyer or the optional night buyer, then choose a passage and steer its three legs.
Ease through the worst current; use steady in sheltered water, or cut the line if the catch is not worth it.
A clean night delivery to the premium buyer pays $6,400; an out-of-window or heavily strained
arrival pays $1,300. The buyer locks the quote at the mooring. Ordinary fish sales and the
standard buyer remain available without the premium order.

This is an offline terminal rehearsal with fixture entitlements and a scaled crossing.
The Winch F9 lab still only runs its line visualization and does not process contracts,
save progress, place islands or affect game currency.

### Last Light's Quiet Quay

Run `dotnet run --project tools/Trial -c Release -- --quay` from the repo.
The Lantern Bench, Netmaker's Pier, Sea-Glass Steps and Boathouse are all free
to visit. Waiting is optional, tea does not advance time, the album records
16 combinations of spot and light, and the tide reveals four keepsakes.
Fish safely from the pier to earn a little spending money without a voyage or
a charter. This is the standalone rehearsal; no DREDGE harbor has been placed.

The native probe can record a read-only approach: **F7** at the start, sail
normally, **F7** at the end. A stall, focus loss, pause, active scene change
or large position jump refuses the trace. A good sampled trace is not evidence
of obstacle clearance, a live landing, or zero movement between samples.
A real same-world crossing remains a release requirement, not a teleport fallback.

### Market & shipyard rehearsal

`dotnet run --project tools/Trial -c Release -- --market`

From the calm pier, `pier`, `pier`, `kitchen`, `hold` lands the first receipt and expands the boat without leaving the harbor. The regular buyer (`sell`) never requires a charter. Buy deeper tackle, fish Bellmouth for lantern skate and night glassback cod, then sell or fill the collector's order. Both repeatable order tracks draw on one permanent market rank; fulfillment consumes the specified catch and advances the rank, never requiring a reset.

[Last Light Water Lab](tools/WaterLab/README.md) is a separate visual prototype with an offline, lightweight shader, golden-hour and night lighting, and a static fallback. It is not installed in DREDGE.

[Native fish catalog inspection](docs/NATIVE-FISH-CATALOG.md) adds a separate development payload for the real Winch loader. The survey remains the default; no fishing place is put on the existing map yet.
