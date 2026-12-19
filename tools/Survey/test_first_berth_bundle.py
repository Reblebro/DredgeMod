import copy
import json
import re
import unittest
from pathlib import Path

from first_berth_bundle import bundle_bytes, WICKSPRAT, CHART_DESK, CHART_NODE, CHART_YARN, ENGINE_IDS, ENGINE_CATALOG, ENGINE_PAIR_STOCK, YARD_ID
from merchant_candidate import merchant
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
        self.assertEqual(dock, packet["assets"][dock_file])
        self.assertEqual(desk["id"], CHART_DESK)
        self.assertEqual(desk["speakerData"], dock["markets"][0]["speakerData"])
        self.assertEqual(desk["speakerRootNodeOverride"], CHART_NODE)
        self.assertEqual(json.loads(output["Assets/Localization/en.json"])[desk["titleKey"]], "Charts & Workshop")
        self.assertIn(f"title: {CHART_NODE}", output[CHART_YARN].decode())
        self.assertNotIn("title: TravellingMerchant_", output[CHART_YARN].decode())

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

    def test_native_workshop_has_fallback_for_every_authored_line_and_exit(self):
        workshop=Path(__file__).resolve().parents[2] / "content/last-light"
        yarn=(workshop/"DrownedLedgerChartDesk.yarn").read_text()
        strings=json.loads((workshop/"workshop-lines.en.json").read_text())
        tags=re.findall(r"#(line:dlchart[a-z]+)",yarn)
        self.assertEqual(len(tags),len(set(tags)))
        self.assertEqual(set(tags),set(strings))
        self.assertTrue(all(isinstance(text,str) and text.strip() for text in strings.values()))
        self.assertIn("<<AutoResolveNextLine>>",yarn.split("#line:dlcharthello")[0])
        self.assertIn("<<jump DrownedLedger_LastLightChartDesk>>",yarn)
        self.assertIn("#exit #line:dlchartexit",yarn)
        options=[line for line in yarn.splitlines() if line.lstrip().startswith("-> ")]
        root=yarn.split("<<if $dl_chart_outcome",1)[0]
        self.assertEqual(sum(line.startswith("    -> ") for line in root.splitlines()),4)
        self.assertTrue(all("{$" not in line for line in options))
        self.assertEqual(len([line for line in options if "#exit" in line]),2)

    def test_opt_in_pilot_stock_and_rank_traits(self):
        packet=self.packet()
        normal=bundle_bytes(packet,NATIVE,CATALOG)
        pilot=bundle_bytes(packet,NATIVE,CATALOG,engine_pilot=True)
        self.assertEqual(set(pilot)-set(normal),set(ENGINE_CATALOG))
        yard=f"Assets/Shops/{YARD_ID}.json"
        self.assertEqual(json.loads(pilot[yard])["alwaysInStock"],["fixture-engine",ENGINE_PAIR_STOCK])
        self.assertEqual(json.loads(normal[yard])["alwaysInStock"],["fixture-engine"])
        for rank,(price,speed) in enumerate(((38,18),(38,19.542857),(38,20.7))):
            engine=json.loads(pilot[ENGINE_CATALOG[rank]])
            self.assertEqual((engine["value"],engine["speedBonus"],engine["dimensions"]), (price,speed,["X"]))
            self.assertEqual(engine["sellOverrideValue"],18)
        self.assertEqual(json.loads(pilot["PRIVATE-BERTH-RECEIPT.json"])["enginePilot"],"lantern-piston-v1")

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
