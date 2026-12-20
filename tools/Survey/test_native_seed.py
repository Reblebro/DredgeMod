import json
import unittest

from first_berth_bundle import bundle_bytes
from merchant_candidate import YARD_ID
from native_seed import BEGIN, DLC, measured_candidate
from test_first_berth_bundle import CATALOG

LOG = f"""{DLC}
{BEGIN}
[Drowned Ledger] Berth seed v2: centerX=-930.00 centerZ=-150.00 dockX=-930.00 dockZ=-157.80 berthX=-930.00 berthZ=-161.80 fishX=-911.00 fishZ=-171.80 waterY=0.25 minDepth=1.250 probes=24 speaker=fixture-traveler stock=fixture-engine,fixture-rod; copied-save trial only.
"""


class NativeSeed(unittest.TestCase):
    def test_one_capture_outputs_real_asset_types_without_survey_keys(self):
        review = measured_candidate(LOG)
        data = bundle_bytes(review,LOG,CATALOG,renewable=True)
        dock, = (json.loads(x) for k,x in data.items() if "/POI/Dock/" in k)
        fish, = (json.loads(x) for k,x in data.items() if "/POI/Harvest/" in k)
        self.assertEqual(dock["location"]["z"],-157.80)
        self.assertEqual(fish["location"],{"x":-911.0, "y":.25, "z":-171.8})
        self.assertEqual({d[0]["speakerData"] for d in (dock["markets"],dock["shipyards"],dock["upgraders"])},
                         {"fixture-traveler"})
        self.assertCountEqual(json.loads(data[f"Assets/Shops/{YARD_ID}.json"])["alwaysInStock"],
                              ["fixture-engine","fixture-rod"])

    def test_no_capture_or_unsafe_capture_refuses(self):
        for log in (LOG + BEGIN, LOG + DLC, LOG.replace("1.250","0.000"),
                    LOG.replace("-911.00","-921.00"), LOG.replace("probes=24","probes=23"),
                    LOG.replace("fixture-engine,fixture-rod","fixture-engine,fixture-engine")):
            with self.subTest(log=log), self.assertRaises(ValueError):
                measured_candidate(log)

    def test_review_cannot_replace_measured_vendor_stock_or_fish_location(self):
        review = measured_candidate(LOG)
        review["assets"][f"Assets/Shops/{YARD_ID}.json"]["alwaysInStock"] = ["fixture-rare"]
        with self.assertRaisesRegex(ValueError,"differs"):
            bundle_bytes(review,LOG,CATALOG)
        review = measured_candidate(LOG)
        key, = (k for k in review["assets"] if "/POI/Harvest/" in k)
        review["assets"][key]["location"]["x"] += 1
        with self.assertRaisesRegex(ValueError,"differs"):
            bundle_bytes(review,LOG,CATALOG)
