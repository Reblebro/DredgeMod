#!/usr/bin/env python3
"""Stage a private DREDGE berth rehearsal, without launching or touching Steam saves."""
import argparse
import configparser
import hashlib
import io
import json
import os
from pathlib import Path
import re
import shutil
import stat
import tempfile
import zipfile
from uuid import uuid4
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Survey"))
from first_berth_bundle import (
    CATALOG, CHART_SOURCE, CHART_YARN, ENGINE_CATALOG, ENGINE_IDS, ENGINE_PAIR_STOCK, HARVEST, KEYS, WICKSPRAT, YARD_ID, bundle_bytes,
)
from auto_berth_seed import measured_auto_candidate
from install_circuit_preview import running

MOD = "omnivareth.drownedledger"
SAVE_WITNESS = ".drowned-ledger-rehearsal-id"
RECEIPT = "PRIVATE-BERTH-RECEIPT.json"
MAX_ASSET = 8 << 20
MAX_COPY = 24 << 30
HEX = re.compile(r"[0-9a-f]{64}\Z")
# Winch lives alongside the executable on this verified Steam/Proton route.
WINCH_FILES = ("DREDGE.exe", "winhttp.dll", "doorstop_config.ini", "Winch.dll")
SKIP_GAME = {"mods", "winch.log", "mod_list.json", "modlist.json", "steam_appid.txt"}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def plain(path, directory=False):
    mode = path.lstat().st_mode
    if not (stat.S_ISDIR(mode) if directory else stat.S_ISREG(mode)):
        raise ValueError(f"Not a plain {'directory' if directory else 'file'}: {path.name}")
    if any(parent.is_symlink() for parent in path.parents):
        raise ValueError("Symbolic path components are not supported.")
    return path.resolve(strict=True)


def archive_payload(path):
    plain(path)
    return checked_archive(path)


def checked_archive(source):
    expected = KEYS | set(CATALOG) | {CHART_YARN}
    with zipfile.ZipFile(source) as z:
        seen = z.infolist()
        names = [r.filename for r in seen]
        if names.count(RECEIPT)!=1 or len(names)>len(expected)+len(ENGINE_CATALOG)+1 or len(names)!=len(set(names)):
            raise ValueError("Unknown, duplicate, or missing berth asset.")
        for record in seen:
            mode = stat.S_IFMT(record.external_attr >> 16)
            if mode not in (0, stat.S_IFREG) or not 0 < record.file_size <= MAX_ASSET:
                raise ValueError("Invalid berth asset type or size.")
        proof = json.loads(z.read(RECEIPT))
        engine = proof.get("enginePilot","disabled")
        if engine == "lantern-piston-v1":
            expected |= set(ENGINE_CATALOG)
        elif engine != "disabled":
            raise ValueError("Unknown engine pilot.")
        if set(names) != expected | {RECEIPT}:
            raise ValueError("Unknown, duplicate, or missing berth asset.")
        digest = proof.get("surveySha256", "")
        catalog = proof.get("files")
        if (proof.get("status") != "review-artifact-not-an-installer" or
            not isinstance(digest, str) or not HEX.fullmatch(digest) or
            not isinstance(catalog, dict) or set(catalog) != expected):
            raise ValueError("Missing or invalid first-berth receipt.")
        payload = {name: z.read(name) for name in sorted(expected)}
        if any(sha(data) != catalog[name] for name, data in payload.items()):
            raise ValueError("A berth asset does not match its receipt.")
        if payload[CHART_YARN] != CHART_SOURCE.read_bytes():
            raise ValueError("Chart dialogue differs from the exact review source.")
        if engine == "lantern-piston-v1":
            root=Path(__file__).resolve().parents[2] / "content/native-catalog"
            if any(payload[name] != plain(root/name).read_bytes() for name in ENGINE_CATALOG):
                raise ValueError("Engine pilot differs from reviewed rank assets.")
            yard = json.loads(payload[f"Assets/Shops/{YARD_ID}.json"])["alwaysInStock"]
            def item_id(row):
                return row if isinstance(row,str) else row.get("itemData") if isinstance(row,dict) else None
            engine_rows = [row for row in yard if item_id(row) in ENGINE_IDS] if isinstance(yard,list) else []
            if engine_rows != [ENGINE_PAIR_STOCK]:
                raise ValueError("Engine trial stock must be exactly two starters, with no ranked items for sale.")
        pool = json.loads(payload[f"Assets/POI/Harvest/{HARVEST}.json"])
        restock = proof.get("shoalRestock", "disabled")
        if (restock not in ("disabled","native-cadence") or
            pool["doesRestock"] is not (restock == "native-cadence") or
            pool["items"] != [WICKSPRAT] or pool["nightItems"] != [WICKSPRAT] or
            pool["startStock"] != 2 or pool["maxStock"] != 2):
            raise ValueError("Shoal data does not match the bounded restock rehearsal.")
    return payload, proof


def verify_loader(game):
    for name in WINCH_FILES:
        plain(game / name)
    stamp = json.loads(plain(game / "mod_meta.json").read_text(encoding="utf-8-sig"))
    if stamp.get("ModGUID") != "hacktix.winch" or stamp.get("Version") != "0.6.2":
        raise ValueError("Expected the pinned Winch 0.6.2 loader.")
    config = configparser.ConfigParser(interpolation=None)
    config.read(game / "doorstop_config.ini", encoding="utf-8-sig")
    settings = config["UnityDoorstop"]
    if (not settings.getboolean("enabled", False) or
        settings.get("targetAssembly") != "Winch.dll" or
        settings.get("dllSearchPathOverride", "").strip() or
        any(config.get("MonoBackend",key,fallback="").strip()
            for key in ("runtimeLib", "configDir", "corlibDir"))):
        raise ValueError("Winch must load locally from the copied game.")


def fail_walk(error):
    raise error


def tree(source, skip=()):
    result = []
    size = 0
    for root, dirs, files in os.walk(source, followlinks=False, onerror=fail_walk):
        base = Path(root)
        if base == source:
            dirs[:] = sorted(d for d in dirs if d.casefold() not in skip)
            files = [f for f in files if f.casefold() not in skip]
        for name in dirs:
            plain(base / name, directory=True)
        for name in sorted(files):
            p = plain(base / name)
            size += p.stat().st_size
            if size > MAX_COPY:
                raise ValueError("Rehearsal input exceeds the copy limit.")
            result.append((p, p.relative_to(source)))
    return size, result


def local_candidate(game):
    # Use the same stock Winch install, never ask for a full log or save upload.
    latest = game / "Logs" / "latest.log"
    if not latest.exists():
        raise ValueError("No default Winch session log was found for this game copy.")
    latest = plain(latest)
    with latest.open("rb") as log:
        raw = log.read(MAX_ASSET + 1)
    if len(raw) > MAX_ASSET:
        raise ValueError("The Winch session log exceeds the local processing limit.")
    log = raw.decode("utf-8-sig", errors="replace")
    review = measured_auto_candidate(log, require_passage=True)
    catalog = Path(__file__).resolve().parents[2] / "content" / "native-catalog"
    data = bundle_bytes(review, log, catalog, renewable=True)
    archive = io.BytesIO()
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as z:
        for name, contents in sorted(data.items()):
            z.writestr(name, contents)
    archive.seek(0)
    payload, proof = checked_archive(archive)
    proof["approach"] = review["approach"]
    return payload, proof


def stage(game, saves, bundle, assembly, assembly_sha, output):
    game = plain(game, directory=True)
    saves = plain(saves, directory=True)
    assembly = plain(assembly)
    output = output.absolute()
    parent = plain(output.parent, directory=True)
    output = parent / output.name
    if (output.exists() or output.is_symlink() or
        any(part.casefold() in {"steamapps","steam","mods","compatdata","userdata"} for part in output.parts) or
        any(output == source or output.is_relative_to(source) for source in (game,saves))):
        raise ValueError("Use a new output directory outside Steam and both inputs.")
    if saves == game or saves.is_relative_to(game) or game.is_relative_to(saves):
        raise ValueError("Select the DREDGE save directory alone, not a parent of the installation.")
    verify_loader(game)
    plain(game / "DREDGE_Data", directory=True)
    if not HEX.fullmatch(assembly_sha) or assembly.stat().st_size > MAX_ASSET:
        raise ValueError("Supply the exact review build's SHA-256.")
    dll = assembly.read_bytes()
    # These managed resource names exist only in the opt-in terrain build.
    if (sha(dll) != assembly_sha or not dll.startswith(b"MZ") or
            b"DrownedLedger.LastLightTerrain.obj" not in dll or b"NativeChartDesk" not in dll):
        raise ValueError("Assembly does not match the opt-in review build.")
    if bundle is None:
        if running():
            raise ValueError("Close DREDGE before copying its save.")
        if b"AutomaticBerthSearch" not in dll or b"NativeShoalProgression" not in dll or b"TryOpenPassage" not in dll:
            raise ValueError("Local pontoon staging requires the current automatic-berth review assembly.")
        payload, proof = local_candidate(game)
    else:
        payload, proof = archive_payload(bundle)
    game_size, game_files = tree(game, SKIP_GAME | {"logs", SAVE_WITNESS, ".drowned-ledger-scout-only", ".drowned-ledger-island-visit"})
    save_size, save_files = tree(saves, {"steam_autocloud.vdf", SAVE_WITNESS})
    if not any(rel.suffix.casefold() == ".bin" for _, rel in save_files):
        raise ValueError("No DREDGE .bin save found in the selected directory.")
    if save_size > 64 << 20 or shutil.disk_usage(parent).free < game_size + save_size + (64 << 20):
        raise ValueError("Not enough space to make a separate game and save copy, or save source too broad.")
    data = {**payload, "DrownedLedger.dll": dll, "mod_meta.json": json.dumps({
        "Name":"Drowned Ledger - private berth rehearsal", "Author":"Omnivareth",
        "ModGUID":MOD, "Version":"0.0.2", "MinWinchVersion":"0.6.2",
        "ModAssembly":"DrownedLedger.dll", "Entrypoint":"DrownedLedger.WinchAdapter/Initialize",
    }, indent=2).encode()}
    # Reserve the final folder with exclusive creation. On failure only
    # remove this tool's staging directory. Existing folders are never adopted.
    output.mkdir(mode=0o700)
    scratch = Path(tempfile.mkdtemp(prefix=".stage-", dir=output))
    try:
        for folder, files in ((scratch / "game", game_files), (scratch / "save-copy", save_files)):
            for source, rel in files:
                dest = folder / rel
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(source, dest, follow_symlinks=False)
        # Shared, single-stage identity; neither file is copied from live inputs.
        witness = uuid4().hex.encode("ascii")
        for folder in ("game", "save-copy"):
            (scratch / folder / SAVE_WITNESS).write_bytes(witness)
        mod = scratch / "game" / "Mods" / MOD
        for name, contents in data.items():
            dest = mod / name
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_bytes(contents)
        flags = {
            "DROWNED_LEDGER_BERTH_REHEARSAL": "1",
            "DROWNED_LEDGER_RANKED_SHOAL": "1",
        }
        if b"NativeLastLightLandfall" in dll:
            flags["DROWNED_LEDGER_BERTH_TERRAIN"] = "1"
        record = {
            "status":"staged-not-launched", "assemblySha256":assembly_sha,
            "surveySha256":proof["surveySha256"], "liveInstallationChanged":False,
            "shoalRestock":proof.get("shoalRestock", "disabled"),
            "game":"game", "saves":"save-copy",
            "candidateSource":"local-stock-pontoon" if bundle is None else "explicit-review-archive",
            "isolatedRuntimeFlags": flags,
            "nativeSaveRouting": "unverified",
            "remaining":"Launch only in a separate copied-save runtime, with cloud saves off.",
        }
        if bundle is None:
            record["approach"] = proof["approach"]
        (scratch / "REHEARSAL.json").write_text(json.dumps(record, indent=2) + "\n")
        if bundle is None and running():
            raise ValueError("DREDGE started while files were copied. No rehearsal was published.")
        for name in ("game", "save-copy", "REHEARSAL.json"):
            (scratch / name).rename(output / name)
    finally:
        shutil.rmtree(scratch)
    return output


def main():
    p = argparse.ArgumentParser(description=__doc__)
    for arg in ("game","saves","assembly","output"):
        p.add_argument("--"+arg, required=True, type=Path)
    mode = p.add_mutually_exclusive_group(required=True)
    mode.add_argument("--bundle", type=Path, help="Use a prebuilt private review archive.")
    mode.add_argument("--local-pontoon", action="store_true",
                      help="Generate berth assets locally from this Winch install's latest log.")
    p.add_argument("--assembly-sha256", required=True)
    a = p.parse_args()
    try:
        print(stage(a.game,a.saves,a.bundle,a.assembly,a.assembly_sha256,a.output))
    except (OSError, TypeError, ValueError, KeyError, configparser.Error, zipfile.BadZipFile) as ex:
        p.exit(2, f"Berth rehearsal: {ex}\n")


if __name__ == "__main__":
    main()
