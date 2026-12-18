# Native Three-Island Circuit • developer playtest

On the same loaded DREDGE world, sail the stretch sampled by Axl's successful
F7 run (last trace: X −911.51/Z −187.64 to X −1005.56/Z −182.05).
Undock, then press F3 afloat within 40 units of X −930/Z −180. No F7 survey is
required. Follow the HUD's directions past the three approach buoys and
receive a separate 20 → 45 → 90 logbook score. You can stop at any point by
pressing F3 and keep using the existing F4 Catch Workshop. The boat never
teleports, doors do not change scenes, and these scores never enter your wallet.

This is an opt-in native visual island pilot, not the finished region. It
uses the running game’s WaveController for water height and rejects solid geometry at the island footprints. Those
checks may decline to load the circuit, and they do not establish the stock
boundary or terrain clearance for every route. Leave immediately if an
area looks unsafe. The new scenery is non-colliding. No new native fishing
locations, docks, inventory, saves, or threat rules are installed. The
objects are destroyed when the world changes or the session ends.

Build only with `-p:LastLightTerrainDev=true`. Normal Steam packages exclude
the island meshes and F3 circuit. It is not a release until verified
through a real launch and sail.

## Developer fishing contracts

In the next developer build, passing a buoy also opens an optional nearby
catch contract. Last Light accepts one ordinary stock fish. Gallows Keys
asks for two distinct fish of listed value 15 or more. Bellmouth asks for
two distinct fish of listed value 35 or more. Only the closest buoy within
18 units is considered, and only after arrival; catching is not required to
finish the sailing route. This does not add or replenish fishing spots or
guarantee a qualifying stock species nearby.

The bonuses are 30, 70 and 125 Catch Workshop credits, staged once per port
per loaded session. Turn them in through F4 while docked. Leaving and
reopening F3 does not pay a port twice. Fish and native sell prices are
unchanged. The source passes compile/offline checks independently of
in-game population and behavior; this change is not in the first F3 ZIP.

The revised approach guide appears at the lower right, clear of the game's
bottom-left controls. F3 opens the live distance and heading at sea. Once
within 40 units, press F3 to place the preview subject to the stock water and
overlap checks; it never auto-places on crossing a threshold. F2 and F6
share the upper-right ledger slot instead of drawing over each other.

The normal F4 chart and F6 fish leads work with no changes to base-game
fishing pools. In a copied-profile developer run with the verified berth
bundle and `DROWNED_LEDGER_RANKED_SHOAL=1`, upgrades affect only the authored
Last Light shoal. It starts with Wicksprat (45 listed). After the first
chart purchase, approaching the open circuit stages Brassfin (58).
The second purchase adds Wake Eel (72) after dark without removing
daytime Brassfin. Upgrades never refill the two-catch stock. The optional renewable rehearsal
lets the ordinary game decide when the stock recovers. F6 reports the
authored shoal’s current catch when stocked or marks it depleted.
Clear the circuit to restore the original pool. The full in-game catch
and sale sequence still requires a copied-save playtest.
