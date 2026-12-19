import copy
import json
import unittest
from pathlib import Path

from first_berth_bundle import bundle_bytes, WICKSPRAT, CHART_DESK, CHART_NODE, CHART_YARN
from merchant_candidate import merchant, YARD_ID, HULL_ID
from market_candidate import COUNTER_ID
from pier_candidate import DOCK_ID, pier_candidate
from test_pier_candidate import RUN

NATIVE = RUN + ("\n[Drowned Ledger] Berth sounding v1: dockX=0.00 dockZ=-23.00 "
                "berthX=0.00 berthZ=-27.00 waterY=0.00 minDepth=1.100 probes=15; advisory only.")
CATALOG = Path(__file__).resolve().parents[2] / "content/native-catalog"


class BerthBundle(unittest.TestCase):
    def packet(self, text=NATIVE):
        return merchant(pier_candidate(text,(0,-15.2),0,0,True,circuit_pilot=True),
                        "fixture-merchant",["fixture-engine"])

    def test_output_includes_ordinary_dock_and_ranked_assets_without_stocking_them(self):
        output = bundle_bytes(self.packet(),NATIVE,CATALOG)
        self.assertEqual(len(output),16)
        self.assertIn(f"Assets/POI/Dock/{DOCK_ID}.json",output)
        self.assertTrue(any(path.endswith("wicksprat.png") for path in output))
        self.assertFalse(any(path.endswith(".dll") for path in output))
        starter, = (json.loads(blob) for path,blob in output.items() if "/POI/Harvest/" in path)
        self.assertEqual(starter["items"], [WICKSPRAT])
        self.assertFalse(starter["doesRestock"])
        for name, price, day in (("brassfin",58,True), ("wake-eel",72,False)):
            path, = (key for key in output if key.endswith(name+".json"))
            item = json.loads(output[path])
            self.assertEqual((item["value"],item["day"],item["night"]), (price, day, True))
            self.assertTrue(any(key.endswith(name+".png") for key in output))

    def test_chart_desk_uses_the_native_dock_and_same_local_merchant(self):
        packet = self.packet()
        output = bundle_bytes(packet,NATIVE,CATALOG)
        dock_file = f"Assets/POI/Dock/{DOCK_ID}.json"
        dock = json.loads(output[dock_file])
        desk, = dock.pop("characters")
        self.assertEqual(desk["screenPosition"], {"x": -365, "y": -285})
        self.assertTrue(desk["useFixedScreenPosition"])
        for key, x, y in (("markets", -365, -175), ("shipyards", 365, -175), ("upgraders", 365, -285)):
            destination, = dock[key]
            self.assertIs(destination.pop("useFixedScreenPosition"), True)
            self.assertEqual(destination.pop("screenPosition"), {"x": x, "y": y})
            for field in tuple(destination):
                if field.startswith("selectOn"):
                    destination.pop(field)
        self.assertEqual(dock, packet["assets"][dock_file])
        self.assertEqual(desk["id"], CHART_DESK)
        self.assertEqual(desk["speakerData"], dock["markets"][0]["speakerData"])
        self.assertEqual(desk["speakerRootNodeOverride"], CHART_NODE)
        self.assertEqual(json.loads(output["Assets/Localization/en.json"])[desk["titleKey"]], "Chart Desk")
        self.assertIn(f"title: {CHART_NODE}", output[CHART_YARN].decode())
        self.assertNotIn("title: TravellingMerchant_", output[CHART_YARN].decode())

    def test_fixed_navigation_grid_links_each_service_without_replacing_boat_actions(self):
        packet = self.packet()
        path = f"Assets/POI/Dock/{DOCK_ID}.json"
        dock = json.loads(bundle_bytes(packet,NATIVE,CATALOG)[path])
        expected = {
            COUNTER_ID: {"selectOnRight": [YARD_ID], "selectOnDown": [CHART_DESK]},
            YARD_ID: {"selectOnLeft": [COUNTER_ID], "selectOnDown": [HULL_ID]},
            CHART_DESK: {"selectOnRight": [HULL_ID], "selectOnUp": [COUNTER_ID]},
            HULL_ID: {"selectOnLeft": [CHART_DESK], "selectOnUp": [YARD_ID]},
        }
        for key in ("markets", "shipyards", "characters", "upgraders"):
            button, = dock.pop(key)
            self.assertEqual({k:v for k,v in button.items() if k.startswith("selectOn")},
                             expected.pop(button["id"]))
        self.assertFalse(expected)
        unmodified = {k:v for k,v in packet["assets"][path].items()
                      if k not in ("markets", "shipyards", "characters", "upgraders")}
        self.assertEqual(dock, unmodified)

    def test_renewable_trial_changes_only_owned_shoal_recovery(self):
        original = self.packet()
        static = bundle_bytes(original,NATIVE,CATALOG)
        renewable = bundle_bytes(original,NATIVE,CATALOG, renewable=True)
        path, = (key for key in renewable if "/POI/Harvest/" in key)
        receipt = "PRIVATE-BERTH-RECEIPT.json"
        self.assertEqual({k for k,v in renewable.items() if v != static[k]}, {path,receipt})
        static_data, renewal_data = json.loads(static[path]), json.loads(renewable[path])
        self.assertEqual(renewal_data, dict(static_data, doesRestock=True))
        self.assertEqual(renewal_data["startStock"],2)
        self.assertEqual(renewal_data["maxStock"],2)
        self.assertFalse(original["assets"][path]["doesRestock"])
        proof = json.loads(renewable[receipt])
        self.assertEqual(proof["shoalRestock"],"native-cadence")
        self.assertTrue(proof["restockMustTest"])

    def test_requires_both_exact_survey_and_runtime_sounding(self):
        with self.assertRaisesRegex(ValueError,"exact survey"):
            bundle_bytes(self.packet(),RUN,CATALOG)
        with self.assertRaisesRegex(ValueError,"No usable native berth"):
            bundle_bytes(self.packet(RUN),RUN,CATALOG)
        p = self.packet()
        p["assets"][f"Assets/POI/Dock/{DOCK_ID}.json"]["location"]["z"] -= 10
        with self.assertRaisesRegex(ValueError,"don't match"):
            bundle_bytes(p,NATIVE,CATALOG)

    def test_rejects_extra_path_or_full_size_envelope(self):
        p = self.packet()
        q = copy.deepcopy(p)
        p["assets"]["../outside.json"] = {}
        with self.assertRaisesRegex(ValueError,"expected native asset"):
            bundle_bytes(p,NATIVE,CATALOG)
        q["circuitPilot"] = False
        with self.assertRaisesRegex(ValueError,"first berth envelope"):
            bundle_bytes(q,NATIVE,CATALOG)
