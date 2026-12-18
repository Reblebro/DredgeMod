# Native Three-Island Circuit • developer playtest

On the same loaded DREDGE world, sail the stretch sampled by Axl's successful
F7 run (last trace: X −911.51/Z −187.64 to X −1005.56/Z −182.05).
Undock, then press F3 afloat within 32 units of X −930/Z −180. No F7 survey is
required. Follow the HUD's directions past the three approach buoys and
receive a separate 20 → 45 → 90 logbook score. You can stop at any point by
pressing F3 and keep using the existing F4 Catch Workshop. The boat never
teleports, doors do not change scenes, and these scores never enter your wallet.

This is an opt-in native visual island pilot, not the finished region. It
asks the running game to corroborate local water height from two active stock
harvest spots and rejects solid geometry at the island footprints. Those
checks may decline to load the circuit, and they do not establish the stock
boundary or terrain clearance for every route. Leave immediately if an
area looks unsafe. The new scenery is non-colliding. No new native fishing
locations, docks, inventory, saves, or threat rules are installed. The
objects are destroyed when the world changes or the session ends.

Build only with `-p:LastLightTerrainDev=true`. Normal Steam packages exclude
the island meshes and F3 circuit. It is not a release until verified
through a real launch and sail.
