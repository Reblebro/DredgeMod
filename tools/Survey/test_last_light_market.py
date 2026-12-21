import json
import math
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "content/berth-release"
PREFIX = "omnivareth.drownedledger."


class LastLightMarketAssets(unittest.TestCase):
    def test_each_workshop_exit_requests_the_native_dock(self):
        yarn = (ASSETS / "Dialogues/DrownedLedgerChartDesk.yarn").read_text()
        exits = re.findall(r"(?m)^( +)-> Back to the dock\. #exit #line:\w+\n((?: +<<[^\n]+>>\n)+)", yarn)
        self.assertGreaterEqual(len(exits), 4)
        for _, commands in exits:
            self.assertLess(commands.index("<<RequestExitDestination>>"), commands.index("<<stop>>"))

    def test_basin_starts_with_native_catches_and_keeps_legacy_cargo_resolvable(self):
        def fish(name):
            return json.loads((ASSETS / f"Items/Fish/{PREFIX}{name}.json").read_text())

        starter, brass, lamplight, wake = map(fish, ("wicksprat", "brassfin", "lamplight-eel", "wake-eel"))
        self.assertEqual([starter["value"], brass["value"], lamplight["value"], wake["value"]], [45, 58, 70, 72])
        self.assertTrue(all(f["day"] and f["night"] for f in (starter, brass)))
        self.assertTrue(lamplight["day"] and not lamplight["night"])
        self.assertTrue(wake["night"] and not wake["day"])
        shoal = json.loads((ASSETS / f"POI/Harvest/{PREFIX}lastlight.wicksprat-pilot.json").read_text())
        self.assertEqual(shoal["items"], ["red-snapper"])
        self.assertEqual(shoal["nightItems"], ["firefly-squid"])
        self.assertTrue(shoal["usesTimeSpecificStock"])
        self.assertEqual((shoal["startStock"],shoal["maxStock"],shoal["doesRestock"]),(8,8,False))
        custom=[fish("parallax-eel"),fish("eventide-ray")]
        self.assertEqual([entry["value"] for entry in custom],[900,1600])
        # The first custom tier must also beat a native Gazing Shark, a Hammerhead aberration.
        self.assertGreater(custom[0]["value"],425*1.25)
        for entry in custom:
            # Winch requires the upper-left cell to anchor every spatial item.
            rows=entry["dimensions"]
            self.assertEqual(rows[0][0],"X")
            self.assertEqual(len(set(map(len,rows))),1)

    def test_shoal_is_directly_out_from_the_basin_berth(self):
        dock = json.loads((ASSETS / f"POI/Dock/{PREFIX}lastlight.berth.json").read_text())
        shoal = json.loads((ASSETS / f"POI/Harvest/{PREFIX}lastlight.wicksprat-pilot.json").read_text())
        yaw = math.radians(dock["rotation"]["y"])
        x = dock["location"]["x"] + 5*math.cos(yaw)
        z = dock["location"]["z"] - 5*math.sin(yaw)
        self.assertAlmostEqual(shoal["location"]["x"], x-11*math.sin(yaw),delta=.02)
        self.assertAlmostEqual(shoal["location"]["z"], z-11*math.cos(yaw),delta=.02)
        self.assertAlmostEqual(math.hypot(dock["location"]["x"]+330.72,dock["location"]["z"]+413.37),85,delta=.03)

    def test_same_berth_buys_fish_sells_matching_engines_and_offers_merge(self):
        dock = json.loads((ASSETS / f"POI/Dock/{PREFIX}lastlight.berth.json").read_text())
        self.assertIn("FISH", dock["markets"][0]["itemSubtypesBought"])
        self.assertIn("ENGINE", dock["shipyards"][0]["itemSubtypesBought"])
        yard = json.loads((ASSETS / f"Shops/{PREFIX}lastlight.traveling-merchant.json").read_text())
        piston = next(stock for stock in yard["alwaysInStock"] if isinstance(stock, dict))
        self.assertEqual(piston["itemData"], PREFIX + "engine.lantern-piston.r0")
        self.assertEqual(piston["count"], 2)
        self.assertEqual(piston["chance"], 1)
        yarn = (ASSETS / "Dialogues/DrownedLedgerChartDesk.yarn").read_text()
        self.assertIn("DrownedLedgerChart confirm-engine", yarn)
        self.assertIn("($60)", yarn)
        self.assertIn("($140)", yarn)
        self.assertEqual(yarn, (ROOT / "content/last-light/DrownedLedgerChartDesk.yarn").read_text())
