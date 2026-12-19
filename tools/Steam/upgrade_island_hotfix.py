#!/usr/bin/env python3
"""Upgrade only verified Drowned Ledger preview DLLs; leave Steam and saves alone."""
import argparse
import os
from pathlib import Path
import stat
import tempfile

import setup as survey

OLD_DLL = "e9ee15c634d2542e4b62c88f886ba4f1ceee9000b33e43cfe0fcfec00f05b01b"
CHARTER_DLL = "8f519a6f8c7626a008fd94cb8152992bc09534511af3d8105ff9278fdd0858dc"
WORKSHOP_DLL = "b8daded7833386c261738cc89182f98c876896819d49954d93d892f0f6457880"
CIRCUIT_DLL = "8fd4d4efcf5be592c2018ec0c7f15190254cc0d72308c4edfbd63e1bee8afe5d"
LEDGER_DLL = "efd3787ae6c3b65506af4a26318c89edf2b0604d3895188c5f931ca662d92793"
GUIDE_DLL = "6a1159d2390ab6393914587ffae7435d7bf809e312e20a8b785d20395b834064"
PREVIOUS = {OLD_DLL, CHARTER_DLL, WORKSHOP_DLL, CIRCUIT_DLL, LEDGER_DLL, GUIDE_DLL}
OLD_META = "6cfe19fe6799add93f827294305ca5938d1d2536124a22b3fef3e00a7cd7104a"


def checked_path(game, relative):
    path = game
    for piece in relative.parts:
        path = path / piece
        if path.is_symlink():
            survey.fail("Not updating a symbolic link: " + str(path))
    return path


def atomic_write(target, data, mode):
    fd, stage = tempfile.mkstemp(prefix=".drowned-ledger-", dir=target.parent)
    try:
        with os.fdopen(fd, "wb") as stream:
            os.fchmod(stream.fileno(), mode)
            stream.write(data)
            stream.flush()
            os.fsync(stream.fileno())
        os.replace(stage, target)
    finally:
        Path(stage).unlink(missing_ok=True)


def update(game, package, rollback=False):
    if survey.running():
        survey.fail("Close DREDGE first.")
    rel = Path("Mods") / survey.MOD
    manifest = checked_path(game, rel / "mod_meta.json")
    dll = checked_path(game, rel / "DrownedLedger.dll")
    old = checked_path(game, rel / "DrownedLedger.before-island-hotfix")
    if not manifest.is_file() or survey.digest(manifest.read_bytes()) != OLD_META or not dll.is_file():
        survey.fail("Couldn't verify the existing survey install. Nothing changed.")
    fresh = (package / "DrownedLedger.dll").read_bytes()
    expected = (package / "dll.sha256").read_text().strip()
    if survey.digest(fresh) != expected:
        survey.fail("The new DLL failed its integrity check. Nothing changed.")
    installed = dll.read_bytes()
    current = survey.digest(installed)
    mode = stat.S_IMODE(dll.stat().st_mode)
    if rollback:
        if current in PREVIOUS:
            return "Previous build already installed."
        if current != expected or not old.is_file() or survey.digest(old.read_bytes()) not in PREVIOUS:
            survey.fail("Could not verify rollback files. Nothing changed.")
        atomic_write(dll, old.read_bytes(), mode)
        return "Restored the build that was installed before Island Hotfix."
    if current == expected:
        return "Island Hotfix already installed."
    if current not in PREVIOUS:
        survey.fail("Unknown Drowned Ledger DLL. Nothing changed.")
    if old.exists() and (not old.is_file() or survey.digest(old.read_bytes()) != current):
        survey.fail("Unknown backup file. Nothing changed.")
    if not old.exists():
        with old.open("xb") as stream:
            stream.write(installed)
            stream.flush()
            os.fsync(stream.fileno())
    if survey.running() or survey.digest(dll.read_bytes()) != current:
        survey.fail("DREDGE started or the install changed. No DLL replaced.")
    atomic_write(dll, fresh, mode)
    return "Island Hotfix installed. Launch normally in Steam and use F3 on the approach."


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game-dir")
    parser.add_argument("--rollback", action="store_true")
    args = parser.parse_args()
    game, _ = survey.choose_game(Path.home(), args.game_dir)
    print(update(game, Path(__file__).resolve().parent, args.rollback))


if __name__ == "__main__":
    try:
        main()
    except OSError as exc:
        survey.fail(str(exc))
