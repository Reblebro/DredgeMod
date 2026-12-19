#!/usr/bin/env python3
"""Conservative one-file update for an already installed Drowned Ledger preview."""
import argparse
import hashlib
import os
from pathlib import Path
import re
import stat
import tempfile

MOD = "omnivareth.drownedledger"
DLL = "DrownedLedger.dll"
BACKUP = "DrownedLedger.before-last-light-preview"
OLD_META = "6cfe19fe6799add93f827294305ca5938d1d2536124a22b3fef3e00a7cd7104a"
PREVIOUS = {
    "e9ee15c634d2542e4b62c88f886ba4f1ceee9000b33e43cfe0fcfec00f05b01b", # Survey
    "8f519a6f8c7626a008fd94cb8152992bc09534511af3d8105ff9278fdd0858dc", # Charter
    "b8daded7833386c261738cc89182f98c876896819d49954d93d892f0f6457880", # Workshop
    "8fd4d4efcf5be592c2018ec0c7f15190254cc0d72308c4edfbd63e1bee8afe5d", # Circuit
    "efd3787ae6c3b65506af4a26318c89edf2b0604d3895188c5f931ca662d92793", # Ledger
    "6a1159d2390ab6393914587ffae7435d7bf809e312e20a8b785d20395b834064", # Guide
}
APP = "1562430"
MAX = 8 << 20


def digest(data):
    return hashlib.sha256(data).hexdigest()


def read(path, limit=MAX):
    status = path.lstat()
    if not stat.S_ISREG(status.st_mode) or status.st_size > limit:
        raise ValueError(f"Refusing nonstandard file: {path.name}")
    return path.read_bytes()


def running():
    if not Path("/proc/self/comm").is_file():
        raise ValueError("This updater is for the Linux Steam/Proton preview.")
    for path in Path("/proc").glob("[0-9]*/comm"):
        try:
            if path.read_text(errors="replace").strip().casefold() in {"dredge", "dredge.exe"}:
                return True
        except (FileNotFoundError, ProcessLookupError, PermissionError):
            continue
    return False


def discover(home):
    roots = (home/".local/share/Steam",home/".steam/steam",
             home/".var/app/com.valvesoftware.Steam/.local/share/Steam")
    libraries = set()
    for root in roots:
        if not root.is_dir():
            continue
        libraries.add(root.resolve())
        index = root / "steamapps/libraryfolders.vdf"
        if index.is_file():
            for raw in re.findall(r'^\s*"path"\s+"((?:[^"\\]|\\.)+)"', read(index).decode("utf-8"), re.M):
                path = Path(raw.replace(r"\\", "\\"))
                if path.is_absolute() and path.is_dir():
                    libraries.add(path.resolve())
    found = set()
    for lib in libraries:
        steamapps = lib/"steamapps"
        manifest = steamapps/f"appmanifest_{APP}.acf"
        if not manifest.is_file():
            continue
        data = read(manifest).decode("utf-8")
        folder = re.search(r'"installdir"\s+"([^"/\\]+)"', data)
        if folder and folder[1] not in (".", ".."):
            game = steamapps/"common"/folder[1]
            if (game/"DREDGE.exe").is_file() and (game/"Mods"/MOD/DLL).is_file():
                found.add(game.resolve())
    if len(found) != 1:
        raise ValueError("Couldn't find exactly one existing DREDGE preview. Use --game-dir with its Steam game folder.")
    return found.pop()


def atomic_write(target, payload, mode):
    fd, name = tempfile.mkstemp(dir=target.parent, prefix=".last-light-")
    try:
        with os.fdopen(fd, "wb") as f:
            os.fchmod(f.fileno(), mode)
            f.write(payload)
            f.flush()
            os.fsync(f.fileno())
        os.replace(name,target)
    finally:
        Path(name).unlink(missing_ok=True)


def install(game, package, rollback=False):
    if running():
        raise ValueError("Close DREDGE before updating.")
    game = game.resolve(strict=True)
    if not (game/"DREDGE.exe").is_file():
        raise ValueError("This is not the DREDGE game folder.")
    mods = game/"Mods"
    mod = mods/MOD
    for folder in (mods, mod):
        if folder.is_symlink() or not folder.is_dir():
            raise ValueError("Refusing an unknown or linked Winch installation.")
    if digest(read(mod/"mod_meta.json")) != OLD_META:
        raise ValueError("Couldn't verify the existing Drowned Ledger manifest.")
    target = mod/DLL
    old = mod/BACKUP
    staged = read(package/DLL)
    expected = read(package/"dll.sha256", 128).decode("ascii").strip()
    if digest(staged) != expected or b"DrownedLedger.LastLightTerrain.obj" not in staged:
        raise ValueError("Preview DLL failed its integrity check.")
    before = read(target)
    current = digest(before)
    if rollback:
        if current in PREVIOUS:
            return "Previous preview already installed."
        if current != expected:
            raise ValueError("Refusing a rollback from an unknown version.")
        replacement = read(old)
        if digest(replacement) not in PREVIOUS:
            raise ValueError("Saved backup does not match a known preview.")
    else:
        if current == expected:
            return "Last Light preview already installed."
        if current not in PREVIOUS:
            raise ValueError("Unrecognized Drowned Ledger DLL. Nothing replaced.")
        if old.is_symlink() or old.exists():
            if read(old) != before:
                raise ValueError("Preserving a different existing rollback file.")
        else:
            with old.open("xb") as f:
                f.write(before)
                f.flush()
                os.fsync(f.fileno())
        replacement = staged
    if running() or read(target) != before:
        raise ValueError("DREDGE started or the installation changed. Nothing replaced.")
    atomic_write(target,replacement,stat.S_IMODE(target.stat().st_mode))
    return "Original preview restored." if rollback else "Last Light preview installed. Launch DREDGE as usual in Steam."


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--game-dir", type=Path)
    p.add_argument("--rollback",action="store_true")
    a = p.parse_args()
    try:
        print(install(a.game_dir or discover(Path.home()),Path(__file__).resolve().parent,a.rollback))
    except (OSError,ValueError) as exc:
        p.exit(2,f"DREDGE preview: {exc}\n")


if __name__ == "__main__":
    main()
