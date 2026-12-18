# Cathedral Ray: Tow Lab

**Species:** a planar trailing body with an elastic, unilateral cable.
**Job:** make a big catch respond to the boat's actual motion. The cable
goes slack, it cannot push, and a turn pulls a trailing body around rather
than moving it rigidly with the boat. Water drag acts on the catch.
**Owner:** the disposable, DLC-gated Winch test session. It has no save, pay,
inventory, DREDGE collision or ownership changes.
**Flow:** player transform → sampled stern position → 120 Hz or finer
substeps → line tension, strain, trailing body and reaction output → visual
line and warning. Reaction is intentionally *not* applied to the real hull yet.

F9 is an explicit opt-in in a loaded game; F9 again cuts the line. Verify
your three gameplay DLCs in the log on a copied save. Start at low throttle,
turn, accelerate briefly, ease, and cut. Open the menu/pause or take focus
away; a stale or discontinuous sample releases rather than slingshotting
the rope. The visual line has no collision and is not a landed fish.
The live lab uses still water until a trustworthy DREDGE current source is
validated. Do not use log positions as proof that a world-layout site is safe.

The offline replay is reproducible without game files:
```sh
dotnet run --project tools/Trial -c Release -- --tow
dotnet run --project tools/Trial -c Release
```

Reference fixture at 60 Hz:
| Maneuver | Peak load (game units) | Expected |
|---|---:|---|
| Sheltered and easy | ~20 | Attached |
| Open water and easy | ~37 | Attached, close to the rating |
| Open water, full throttle | ~76 | Parts |

Rated load: 42; brief load above rating accumulates strain. The hard limit
is 76. Easing back drains accumulated strain before it reaches failure.
Tests include 30/60/120 Hz sample cadences, slack, a turn, physical lag,
sub-hard-limit buildup and recovery, deliberate cut, invalid data and
teleport/focus loss. These are repeatable simulation checks, not native
measurements nor evidence of real-life rope forces.

## Integration still owed
1. Verify native Winch/Proton launch and that the line/telemetry appear,
   clear when switching worlds, and don't intercept normal boat controls.
2. Survey and place Last Light; verify two-way clearance with an actual boat.
3. Replace the lab line endpoint with the authored giant ray, add appropriate
   reef contact, connect the predicted reaction to the hull after tuning, and
   record a real tow-to-market run with exactly-once payout and copied-save
   persistence. Do not use the current F9 lab as a substitute for any gate.
