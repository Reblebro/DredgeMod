#!/usr/bin/env python3
"""Install, launch, or roll back Last Light inside a paired Steam/Proton copy."""

import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import secrets
import shlex
import shutil
import stat
import subprocess
import sys
import tempfile
import zipfile


MOD = "omnivareth.drownedledger"
MARKER = ".drowned-ledger-rehearsal-id"
STEAM_BUILD = "20206241"
WINCH = "0.6.2"
SAVE_DIR = Path("pfx/drive_c/users/steamuser/AppData/LocalLow/Black Salt Games/DREDGE/saves")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def plain(path, *, directory=False):
    kind = stat.S_ISDIR if directory else stat.S_ISREG
    if not kind(path.lstat().st_mode) or path != path.resolve(strict=True):
        raise ValueError(f"Expected a regular {'directory' if directory else 'file'}: {path}")
    return path


def archive_bytes(path, digest):
    if plain(path).stat().st_size > 16 << 20 or sha(path.read_bytes()) != digest:
        raise ValueError("ZIP SHA-256 does not match the expected value.")
    with zipfile.ZipFile(path) as package:
        entries = package.infolist()
        if not 0 < len(entries) <= 128 or sum(x.file_size for x in entries) > 16 << 20:
            raise ValueError("Unexpected archive size.")
        files = {}
        for entry in entries:
            name = entry.filename
            parts = PurePosixPath(name).parts
            permitted = name in {"BUILD.json", "README.md", "install-last-light.py",
                                 f"{MOD}/DrownedLedger.dll", f"{MOD}/mod_meta.json"}
            permitted |= len(parts) > 2 and parts[:2] == (MOD, "Assets")
            if (not permitted or name != "/".join(parts) or ".." in parts or "\\" in name or
                entry.is_dir() or name in files or stat.S_IFMT(entry.external_attr >> 16) not in (0, stat.S_IFREG)):
                raise ValueError(f"Invalid or duplicate archive entry: {name}")
            files[name] = package.read(entry)
    build = json.loads(files.pop("BUILD.json"))
    if (not re.fullmatch(r"[0-9a-f]{40}|[0-9a-f]{64}", build["commit"]) or
        build["steamBuild"] != STEAM_BUILD or build["winchVersion"] != WINCH or
        build["files"] != {name: sha(data) for name, data in files.items()} or
        not {f"{MOD}/DrownedLedger.dll", f"{MOD}/mod_meta.json", "install-last-light.py"} <= files.keys()):
        raise ValueError("Archive does not match its build receipt.")
    return build, files


def steam_copy(stage, steam_root):
    steam = steam_root.expanduser().resolve(strict=True)
    plain(stage, directory=True)
    if stage.is_relative_to(steam):
        raise ValueError("The private stage must be outside Steam's folders.")
    manifest = plain(steam / "steamapps/appmanifest_1562430.acf").read_text()
    if not re.search(rf'"buildid"\s*"{STEAM_BUILD}"', manifest):
        raise ValueError(f"Expected Steam DREDGE build {STEAM_BUILD}.")
    title = re.search(r'"installdir"\s*"([^"/\\]+)"', manifest)
    if not title or title[1] in {".", ".."}:
        raise ValueError("DREDGE installation directory is missing from Steam's manifest.")
    stock = steam / "steamapps/common" / title[1]
    game = plain(stage / "game", directory=True)
    prefix = plain(stage / "prefix", directory=True)
    saves = plain(prefix / SAVE_DIR, directory=True)
    for relative in ("DREDGE.exe", "DREDGE_Data/Managed/Assembly-CSharp.dll", "Winch.dll"):
        original, copy = plain(stock / relative), plain(game / relative)
        if original.samefile(copy) or sha(original.read_bytes()) != sha(copy.read_bytes()):
            raise ValueError(f"The copied game has a different {relative} from Steam.")
    loader = json.loads(plain(game / "mod_meta.json").read_text(encoding="utf-8-sig"))
    if loader.get("ModGUID") != "hacktix.winch" or loader.get("Version") != WINCH:
        raise ValueError(f"Expected Winch {WINCH} in the copied game.")
    left, right = (plain(directory / MARKER).read_bytes() for directory in (game, saves))
    if left != right or not re.fullmatch(rb"[0-9a-f]{32}", left):
        raise ValueError("The executable and save folder are not a paired copy.")
    cloud = []
    for config in (steam / "userdata").glob("*/7/remote/sharedconfig.vdf"):
        text = config.read_text(errors="replace")
        cloud.extend(re.findall(r'"1562430"\s*\{([^{}]+)\}', text, re.I))
    if not cloud or any(not re.search(r'"cloudenabled"\s*"0"', block, re.I) for block in cloud):
        raise ValueError("DREDGE Steam Cloud must be off before using the copy. No Steam settings changed.")
    for file in (stage / "runtime/_v2-entry-point", stage / "proton/proton", game / "winhttp.dll",
                 game / "doorstop_config.ini"):
        plain(file)
    if not shutil.which("bwrap"):
        raise ValueError("This launcher requires Bubblewrap (bwrap).")
    return steam, game, prefix, saves


def assert_stopped():
    for comm in Path("/proc").glob("[0-9]*/comm"):
        try:
            name = comm.read_text().strip().casefold()
        except (FileNotFoundError, PermissionError, ProcessLookupError):
            continue
        if name == "dredge.exe":
            raise ValueError("Close DREDGE before changing the private mod installation.")


def replace_mod(target, source, backup_root):
    backup = backup_root / secrets.token_hex(8)
    if target.exists() or target.is_symlink():
        plain(target, directory=True)
        target.rename(backup)
    try:
        if source is not None:
            source.rename(target)
    except OSError:
        if backup.exists():
            backup.rename(target)
        raise
    return backup if backup.exists() else None


def launch(stage, paths, windowed, trace):
    steam, game, prefix, _ = paths
    env = {k: v for k, v in os.environ.items() if not k.startswith("DROWNED_LEDGER_")}
    env.pop("WAYLAND_DISPLAY", None)
    env.update(STEAM_COMPAT_CLIENT_INSTALL_PATH=str(steam), STEAM_COMPAT_DATA_PATH=str(prefix),
               STEAM_COMPAT_INSTALL_PATH=str(game), SteamAppId="1562430", SteamGameId="1562430",
               STEAM_COMPAT_APP_ID="1562430", SteamClientLaunch="1", WINEDLLOVERRIDES="winhttp=n,b",
               DXVK_STATE_CACHE="0")
    if trace:
        env["DROWNED_LEDGER_WORKSHOP_TRACE"] = "1"
    runtime_dir = Path(f"/run/user/{os.getuid()}")
    command = ["bwrap", "--die-with-parent", "--ro-bind", "/", "/", "--dev-bind", "/dev", "/dev",
        "--proc", "/proc", "--tmpfs", "/tmp", "--ro-bind-try", "/tmp/.X11-unix", "/tmp/.X11-unix",
        "--bind", str(stage), str(stage), "--bind", str(runtime_dir), str(runtime_dir),
        "--chdir", str(game), str(stage / "runtime/_v2-entry-point"), "--verb=waitforexitandrun", "--",
        str(stage / "proton/proton"), "waitforexitandrun", str(game / "DREDGE.exe"), "-logFile",
        str(stage / "last-light-player.log")]
    if windowed:
        command.extend(["-screen-fullscreen", "0", "-screen-width", "900", "-screen-height", "600"])
    return subprocess.run(command, check=False, env=env).returncode


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("install", "launch", "rollback", "uninstall"))
    parser.add_argument("--stage", type=Path, required=True, help="existing private game, Proton and profile copy")
    parser.add_argument("--steam-root", type=Path, default=Path.home()/".steam/steam")
    parser.add_argument("--archive", type=Path)
    parser.add_argument("--sha256")
    parser.add_argument("--backup", help="backup ID printed at install or uninstall")
    parser.add_argument("--windowed", action="store_true")
    parser.add_argument("--trace-workshop", action="store_true", help="write private workshop and shore diagnostics")
    args = parser.parse_args()
    stage = args.stage.expanduser().absolute()
    paths = steam_copy(stage, args.steam_root)
    game, saves = paths[1], paths[3]
    print(f"Executable: {game / 'DREDGE.exe'}\nSave folder: {saves}", flush=True)
    mods = plain(game / "Mods", directory=True)
    target = mods / MOD
    backup_root = stage / "last-light-mod-backups"
    with plain(game / MARKER).open("rb") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        assert_stopped()
        if args.action == "launch":
            plain(target / "DrownedLedger.dll")
            return launch(stage, paths, args.windowed, args.trace_workshop)
        if args.action == "install":
            if args.archive is None or not re.fullmatch(r"[0-9a-f]{64}", args.sha256 or ""):
                raise ValueError("Install requires the ZIP and its expected SHA-256.")
            build, files = archive_bytes(args.archive.expanduser().absolute(), args.sha256)
        backup_root.mkdir(mode=0o700, exist_ok=True)
        plain(backup_root, directory=True)
        if args.action == "install":
            with tempfile.TemporaryDirectory(prefix=".last-light-", dir=mods) as tmp:
                incoming = Path(tmp) / MOD
                for name, data in files.items():
                    if name.startswith(f"{MOD}/") or name == "install-last-light.py":
                        destination = Path(tmp) / name if name.startswith(f"{MOD}/") else incoming / name
                        destination.parent.mkdir(parents=True, exist_ok=True)
                        destination.write_bytes(data)
                (incoming / "BUILD.json").write_text(json.dumps(build) + "\n")
                backup = replace_mod(target, incoming, backup_root)
            print(f"Installed source {build['commit']} in the private copy.")
        else:
            source = None
            if args.action == "rollback":
                if not re.fullmatch(r"[0-9a-f]{16}", args.backup or ""):
                    raise ValueError("Rollback requires the backup ID printed by the installer.")
                source = plain(backup_root / args.backup, directory=True)
            backup = replace_mod(target, source, backup_root)
            print(f"{args.action.title()} complete. Saves were kept.")
        if backup:
            print(f"Previous mod backup ID: {backup.name}")
        if args.action == "install":
            print("Launch with " + shlex.join(["python3", str(target / "install-last-light.py"), "launch",
                                               "--stage", str(stage), "--steam-root", str(paths[0])]))
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, TypeError, KeyError, zipfile.BadZipFile) as error:
        sys.exit(f"Last Light: {error}")
