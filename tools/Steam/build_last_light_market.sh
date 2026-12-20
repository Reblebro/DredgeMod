#!/usr/bin/env bash
set -euo pipefail
project=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$project"
output=$project/artifacts
staging=$(mktemp -d)
trap 'rm -rf -- "$staging"' EXIT
revision=$(git rev-parse HEAD)
if ! git diff-index --quiet HEAD --; then
    printf '%s\n' 'Commit the source before packaging so the archive identifies the exact revision.' >&2
    exit 1
fi

dotnet build src/Winch -c Release -p:LastLightPlayer=true -p:NuGetAudit=false -o "$staging/build" "$@"
mod=$staging/package/omnivareth.drownedledger
mkdir -p "$mod" "$output"
install -m 0644 "$staging/build/DrownedLedger.dll" "$mod/DrownedLedger.dll"
cp -a content/berth-release "$mod/Assets"
install -m 0644 docs/LAST-LIGHT-MARKET.md "$staging/package/README.md"
install -m 0644 tools/Steam/install_last_light.py "$staging/package/install-last-light.py"
python3 - "$mod/mod_meta.json" "$staging/package" "$revision" <<'PY'
import hashlib
import json
import sys
from pathlib import Path

manifest = json.loads(Path("src/Winch/mod_meta.json").read_text())
manifest["Name"] = "The Drowned Ledger — Last Light Review"
manifest["Version"] = "0.0.4"
Path(sys.argv[1]).write_text(json.dumps(manifest, indent=2) + "\n")
package = Path(sys.argv[2])
files = {path.relative_to(package).as_posix(): hashlib.sha256(path.read_bytes()).hexdigest()
         for path in sorted(package.rglob('*')) if path.is_file()}
(package / "BUILD.json").write_text(json.dumps({"commit": sys.argv[3], "steamBuild": "20206241",
    "winchVersion": "0.6.2", "files": files}, indent=2) + "\n")
PY
(cd "$staging/package" && zip -q -X -D -r "$staging/Drowned-Ledger-Last-Light-Market.zip" .)
install -m 0644 "$staging/Drowned-Ledger-Last-Light-Market.zip" "$output/"
unzip -tq "$output/Drowned-Ledger-Last-Light-Market.zip"
sha256sum "$output/Drowned-Ledger-Last-Light-Market.zip"
