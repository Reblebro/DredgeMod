#!/usr/bin/env python3
"""Stage two verifiable, disposable Last Light removal profiles. Never launch."""
import argparse
import json
from pathlib import Path
import re
import shutil
import tempfile

from stage_berth_rehearsal import SAVE_WITNESS, plain, sha

DOCK = "omnivareth.drownedledger.lastlight.berth"
VISIT = ".drowned-ledger-island-visit"
MAX_SAVE = 16 << 20
FORBIDDEN = {"steam", ".steam", "steamapps", "compatdata", "userdata", "mods"}


def read_bounded(path, limit):
    with plain(path).open("rb") as source:
        data = source.read(limit + 1)
    if not data or len(data) > limit:
        raise ValueError("Rehearsal input is empty or exceeds its size limit.")
    return data


def stage_removal(game, saves, output, slot):
    if type(slot) is not int or not 0 <= slot < 3:
        raise ValueError("Use DREDGE slot 0, 1 or 2.")
    game, saves = plain(game, directory=True), plain(saves, directory=True)
    plain(game / VISIT)
    game_id = read_bounded(game / SAVE_WITNESS, 32)
    save_id = read_bounded(saves / SAVE_WITNESS, 32)
    if not re.fullmatch(rb"[0-9a-f]{32}", game_id) or game_id != save_id:
        raise ValueError("Game and saves must be the same marked rehearsal.")
    output = Path(output).absolute()
    parent = plain(output.parent, directory=True)
    output = parent / output.name
    if (output.exists() or output.is_symlink() or
        any(part.casefold() in FORBIDDEN for part in output.parts) or
        any(output.is_relative_to(home) or home.is_relative_to(output)
            for home in (game, saves))):
        raise ValueError("Use a new output directory outside Steam and both inputs.")
    stem = "dredge-save" + str(slot)
    base, side = saves / (stem + ".bin"), saves / (stem + ".json")
    base_bytes, side_bytes = read_bounded(base, MAX_SAVE), read_bounded(side, MAX_SAVE)
    if json.loads(side_bytes).get("dockId") != DOCK:
        raise ValueError("The copied slot must already be saved at Last Light.")
    if read_bounded(base, MAX_SAVE) != base_bytes or read_bounded(side, MAX_SAVE) != side_bytes:
        raise ValueError("The copied slot changed during the snapshot.")
    # No backup fallback file, no Steam Cloud metadata, no rehearsal witness,
    # and no other slots. Both paths must load this exact native baseline.
    variants = {"winch-without-add-on": {base.name: base_bytes, side.name: side_bytes},
                "vanilla-no-winch": {base.name: base_bytes}}
    receipt = {"status": "staged-not-launched", "saveSlot": slot,
               "sourceDock": DOCK, "expectedStockDock": "dock.outcast-isle",
               "variants": {name: {f: sha(data) for f, data in payload.items()}
                            for name, payload in variants.items()},
               "remaining": ["load this slot and confirm current stock dock",
                             "check ordinary cargo and wallet without changing either input",
                             "repeat with a separately played save containing mod fish"]}
    output.mkdir(mode=0o700)
    scratch = None
    try:
        scratch = Path(tempfile.mkdtemp(prefix=".stage-", dir=output))
        for name, payload in variants.items():
            target = scratch / name
            target.mkdir(mode=0o700)
            for f, data in payload.items():
                (target / f).write_bytes(data)
        (scratch / "REMOVAL-REHEARSAL.json").write_text(json.dumps(receipt, indent=2) + "\n")
        for path in scratch.iterdir():
            path.rename(output / path.name)
        scratch.rmdir()
    except Exception:
        if scratch is not None:
            shutil.rmtree(output)
        else:
            output.rmdir()
        raise
    return receipt


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("game", type=Path)
    p.add_argument("saves", type=Path)
    p.add_argument("output", type=Path)
    p.add_argument("--slot", type=int, required=True)
    a = p.parse_args()
    try:
        stage_removal(a.game, a.saves, a.output, a.slot)
    except (OSError, ValueError, AttributeError) as ex:
        p.exit(2, f"No recovery rehearsal staged: {ex}\n")
    print("Prepared two separate recovery profiles. No game was launched.")


if __name__ == "__main__":
    main()

