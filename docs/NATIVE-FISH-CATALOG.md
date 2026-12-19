# In-game catalog inspection

Wicksprat, Brassfin and Wake Eel have Winch 0.6.2 fish items, English names
and descriptions, and original 160×160 RGBA sprites. Their listed values
and inventory shapes match the rehearsal (45 / 58 / 72 credits and 1 / 2 / 2
cells). Wake Eel is night-only. None can come from vanilla bait balls or
trawl nets. There are no harvest-point, zone, terrain or shipyard overrides.

The [Winch tag example](https://github.com/DREDGE-Mods/Winch/tree/v0.6.2/Winch.Examples/ExampleItems/Assets)
defines the native folder layout. `tools/NativeCatalog/catalog.py` validates
the authored assets before CI packages them. The separate survey artifact
does not include that catalog or alter the existing F7 procedure.

## Verify on a licensed all-DLC install

1. First prove the read-only F7 survey loads with the normal Steam kit.
2. For the optional development catalog **only**, use the new CI artifact
   `drowned-ledger-native-catalog-dev-only` with Winch on a copied save.
   Remove the original survey mod folder from Winch's Mods search path
   before swapping; do not install two copies with the same GUID.
3. On a loaded game, press **F10**. Pass means the three labeled sprites
   appear and the log reports `F10 catalog matches 3/3`. The probe
   checks the real ItemManager against Winch's catalog, along with prices,
   geometry, day/night settings, icons and English localization. Press
   F10 to close. It does not add items, reveal discoveries or edit saves.
4. If the DLC checks aren't verified, the native panel stays closed.
   Winch parses static test data during its own boot, before our session
   entitlement check; the dev asset bundle **is not shipped to users** or
   offered as the default survey, and can add entries to the game's catalog.
   Production gameplay configuration still requires a gated placement path.

This proves data lookup once it runs; it does not prove a fish can be
caught, sold or spawned at Last Light. Do not guess positions or add a
teleport. The next native step is a single verified harvest spot after a
same-world sail and water/obstacle checks in both directions.

The next development slice is documented in [First native harvest](FIRST-NATIVE-HARVEST.md).
It intentionally creates no default asset or coordinates.
