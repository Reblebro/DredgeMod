#!/usr/bin/env bash
set -euo pipefail
project=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$project"
output=$project/artifacts
staging=$(mktemp -d)
trap 'rm -rf -- "$staging"' EXIT

dotnet build src/Winch -c Release -p:LastLightTerrainDev=true -p:NuGetAudit=false -o "$staging/build" "$@"
mod=$staging/package/omnivareth.drownedledger
mkdir -p "$mod" "$output"
install -m 0644 "$staging/build/DrownedLedger.dll" "$mod/DrownedLedger.dll"
cp -a content/berth-release "$mod/Assets"
install -m 0644 docs/LAST-LIGHT-MARKET.md "$staging/package/README.md"
python3 - "$mod/mod_meta.json" <<'PY'
import json
import sys
from pathlib import Path

manifest = json.loads(Path("src/Winch/mod_meta.json").read_text())
manifest["Name"] = "The Drowned Ledger — Last Light Market Review"
manifest["Version"] = "0.0.3"
Path(sys.argv[1]).write_text(json.dumps(manifest, indent=2) + "\n")
PY
(cd "$staging/package" && zip -q -X -r "$staging/Drowned-Ledger-Last-Light-Market.zip" .)
install -m 0644 "$staging/Drowned-Ledger-Last-Light-Market.zip" "$output/"
unzip -tq "$output/Drowned-Ledger-Last-Light-Market.zip"
printf '%s\n' "$output/Drowned-Ledger-Last-Light-Market.zip"
