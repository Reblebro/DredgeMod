# First native catch: Wicksprat pilot

This tool is only for a separately reviewed Winch development build. Normal
packages still contain **no** authored catch spot or map edits. Never install
the output envelope as Winch JSON; its `runtimeData` is the file body after
review. Do not put template or invented coordinates into an install.

## Start close to shore

The first usable ThinkPad F7 run covered 97.15 world units with 102 samples.
It establishes that the trace works, not an exact boundary or new catch site.
The westbound approach beyond the dashed world line was rejected after an
actual boundary encounter. Do not revisit it for this pilot.

In a build with Harbor Soundings, press F6 near your departure point. It reads
the game's currently active stock harvest POIs and lists up to three nearby
candidates, at most 250 units away in a straight line. It reads nothing until
requested and writes only a tagged report. Near does not mean reachable or
stocked, and harvest spots need not contain fish. This is a shortlist for a
small, inside-boundary pilot, not a placement or reroute of the full expansion.

## Record the route

On the actual game with all three required DLCs, start a fresh loaded session
with the F7/F8 survey (ideally a copied save for tests that add custom items).
Undock in daylight. Mark F8 #1 at the departure, then start F7. While still
sailing on the same map, mark #2 at the harbor approach, #3 in the channel,
and #4 at the proposed water-only catch site. Finish F7 near #4. Start a second
F7 there and sail back to #1 without another F8 marker. Each direction must
produce a completed moving trace and at least one breadcrumb. Stop safely if
the stock boundary prevents the intended route; do not move it or activate a warp.
While collecting the first look at the westbound approach, a partial
F7-only report is still useful even though it cannot enable a spot.

Check the route visually and physically in both directions, including leaving
the candidate: water, not land; sufficient room to turn; no blocking geometry;
no vanilla encounter or DLC collision; no teleport, camera cut or load. Trace
samples are a cross-check, not proof of things that occurred between samples.
Check the waterline independently in the live game; F8 records the boat's
transform height, not the water surface.

## Generate a review envelope, never install automatically

With a full log, get a read-only route check first. It requires neither
a waterline measurement nor a clearance claim, and prints no harvest data:

```bash
python3 -B tools/Survey/harvest_candidate.py ./survey.log --check-route
```

The check compares distances between F7 breadcrumbs against the number of
sample intervals and the maximum recorded step. A pass is not a collision
survey and does not verify anything between recorded samples.

After measuring the waterline and checking clearance, run from the repo:

```bash
python3 -B tools/Survey/harvest_candidate.py ./survey.log --water-y MEASURED_Y --confirm-clear-water
```

Report the exact native source, waterline reading and run notes together.
The generator checks newest-session DLC evidence, supported trace syntax,
direction and matching endpoints, marker order, sample gaps as flagged by F7,
distance sanity, and altitude consistency. It prints one bounded Wicksprat
payload with two catches and no restock. It writes no assets or saves and cannot
prove the report came from a genuine launch. Review the envelope before any
private test; keep the default catalog artifact unchanged.

Live acceptance after placement: approach normally without a jump, see the
native ripples and prompt, land one Wicksprat with a normal coastal rod, verify
one-slot cargo and a real market sale, take the second and see the spot deplete,
then leave normally. A local report is sufficient; don't share a save. Do not
ship a custom item saved to a real profile until reload and uninstall recovery
are proved separately.
