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
