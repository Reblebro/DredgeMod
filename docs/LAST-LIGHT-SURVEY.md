# Walk the approach before placing Last Light

Use only a copied DREDGE save/profile and Winch 0.6.2 or newer. The first PR's
compiled survey probe must log that **all three gameplay DLCs** were verified.
Absent that line, do not use any coordinates. The probe reads coordinates and
writes diagnostic log lines, not game saves.

In one fresh game session, find a clear stretch in the familiar waters. Start
where a local dock might fit. Sail outward in the route you'd actually return
on, pressing F8 **once** at each mark:

1. Moored boat position at the candidate dock.
2. Entrance to that dock's approach, a clear distance away.
3. Middle of the channel, beyond the near rocks.
4. Offshore fishing-ground position.

Keep other coordinates out of the handoff; retain the ownership line and
these four mark lines from the Winch log in a local text file. Don't send game
saves. Feed only the copied lines into the survey tool:

```sh
python3 -B tools/Survey/last_light.py chart last-light-survey.txt
python3 -B tools/Survey/last_light.py fish content/last-light.json
python3 -B -m unittest discover -s tools/Survey -v
```

The first command emits a **placement candidate** to stdout, not game files.
The second validates/export-previews Wicksprat, Brassfin and Wake Eel data.
Original vector artwork lives in `content/art`. No fish, dock or icons are
automatically moved into Winch's `Assets` folder. Before staging real game
content, sail the route both ways and test daylight, night, and the approach
with a bigger hull. Distance and height checks alone do not prove collision
or that a DLC event has not already occupied the site.
