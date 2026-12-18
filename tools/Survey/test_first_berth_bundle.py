import copy
import unittest
from pathlib import Path

from first_berth_bundle import bundle_bytes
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

    def test_output_includes_ordinary_dock_and_only_wicksprat(self):
        output = bundle_bytes(self.packet(),NATIVE,CATALOG)
        self.assertEqual(len(output),11)
        self.assertIn(f"Assets/POI/Dock/{DOCK_ID}.json",output)
        self.assertTrue(any(path.endswith("wicksprat.png") for path in output))
        self.assertFalse(any(path.endswith(".dll") or "brassfin" in path for path in output))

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
