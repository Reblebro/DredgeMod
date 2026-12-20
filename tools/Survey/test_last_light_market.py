import json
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

    def test_provisioned_shoal_steps_increase_in_value_at_both_times(self):
        def fish(name):
            return json.loads((ASSETS / f"Items/Fish/{PREFIX}{name}.json").read_text())

        starter, brass, lamplight, wake = map(fish, ("wicksprat", "brassfin", "lamplight-eel", "wake-eel"))
        self.assertEqual([starter["value"], brass["value"], lamplight["value"], wake["value"]], [45, 58, 70, 72])
        self.assertTrue(all(f["day"] and f["night"] for f in (starter, brass)))
        self.assertTrue(lamplight["day"] and not lamplight["night"])
        self.assertTrue(wake["night"] and not wake["day"])
        shoal = json.loads((ASSETS / f"POI/Harvest/{PREFIX}lastlight.wicksprat-pilot.json").read_text())
        self.assertTrue(shoal["doesRestock"])
        self.assertEqual(shoal["items"], [PREFIX + "wicksprat"])
        self.assertEqual(shoal["nightItems"], shoal["items"])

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
