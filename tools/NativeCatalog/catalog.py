"""Build/check the opt-in Winch 0.6.2 catalog; never registers a harvest spot."""
import argparse
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[2]
AUTHOR = ROOT / "content" / "last-light.json"
ASSETS = ROOT / "content" / "native-catalog" / "Assets"
PREFIX = "omnivareth.drownedledger."
STOCK = {"wicksprat": (2, 3), "brassfin": (1, 2), "wake-eel": (1, 2)}

def catalog():
    fish = json.loads(AUTHOR.read_text())["fish"]
    docs, localized = {}, {}
    for item in fish:
        name = item["id"]
        if not name.startswith(PREFIX) or name in docs or name[len(PREFIX):] not in STOCK:
            raise ValueError("Unexpected fish ID: " + name)
        stock = STOCK[name[len(PREFIX):]]
        tint = dict(zip("rgba", item["swatch"] + [255]))
        docs[name] = {
            "itemNameKey": name + ".name", "itemDescriptionKey": name + ".desc",
            "itemType": "GENERAL", "itemSubtype": "FISH", "sprite": name,
            "itemColor": dict(tint, a=70), "tooltipTextColor": tint,
            "squishFactor": 1, "value": item["value"],
            "dimensions": item["shape"], "zonesFoundIn": "OPEN_OCEAN",
            "day": item["day"], "night": item["night"],
            "minSizeCentimeters": item["minSize"], "maxSizeCentimeters": item["maxSize"],
            "harvestMinigameType": "FISHING_RADIAL",
            "perSpotMin": stock[0], "perSpotMax": stock[1],
            "harvestPOICategory": "FISH_SMALL", "harvestableType": "COASTAL",
            "harvestDifficulty": item["difficulty"],
            "canBeCaughtByRod": True, "canBeCaughtByNet": False,
            "canAppearInBaitBalls": False, "canBeInfected": False,
            "locationHiddenUntilCaught": True,
        }
        localized[name+".name"] = item["name"]
        localized[name+".desc"] = item["description"]
    if set(docs) != {PREFIX + n for n in STOCK}:
        raise ValueError("Missing authoring entries")
    return docs, localized

def outputs():
    docs, text = catalog()
    files = {ASSETS / "Localization/en.json": text}
    files.update({ASSETS / f"Items/Fish/{name}.json": doc for name, doc in docs.items()})
    return files

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--generate", action="store_true")
    options = parser.parse_args()
    expected = outputs()
    for path, obj in expected.items():
        if options.generate:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(json.dumps(obj, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
        else:
            if json.loads(path.read_text()) != obj:
                raise SystemExit(f"Generated catalog differs at {path.name}")
    labels = catalog()[0]
    texture_paths = {ASSETS / f"Textures/{name}.png" for name in labels}
    for path in texture_paths:
        data = path.read_bytes()
        if (not data.startswith(b"\x89PNG\r\n\x1a\n") or data[12:16] != b"IHDR"
                or struct.unpack(">II", data[16:24]) != (160,160) or data[25] != 6):
            raise SystemExit(f"Texture must be 160x160 RGBA: {path.name}")
    present = {p for p in ASSETS.rglob("*") if p.is_file()}
    if present != set(expected) | texture_paths:
        raise SystemExit("The test payload must not contain extra content or harvest locations.")
    print(f"PASS {len(labels)} Winch fish, original sprites, English strings; no world or harvest overrides.")

if __name__ == "__main__":
    main()
