import json
import unittest
from math import cos, sin, radians
from native_seed import DLC
from auto_berth_seed import measured_auto_candidate
from first_berth_bundle import bundle_bytes
from test_first_berth_bundle import CATALOG


class PontoonSeed(unittest.TestCase):
    def fixture(self, angle=35, bend=None):
        a=radians(angle)
        x,z=106+23*cos(a),200+23*sin(a)
        sx,sz=x+5*cos(a),z+5*sin(a)
        fx,fz=sx-10*sin(a),sz+10*cos(a)
        route = "" if bend is None else f" bend={bend}"
        return (f"{DLC}\n[Drowned Ledger] Auto berth seed v3: pontoon=dock.pontoon-fixture "
                f"pierX=100.00 pierZ=200.00 boatX=106.00 boatZ=200.00 dockX={x:.2f} dockZ={z:.2f} "
                f"berthX={sx:.2f} berthZ={sz:.2f} fishX={fx:.2f} fishZ={fz:.2f} waterY=0.25 "
                f"speaker=fixture-traveler stock=fixture-engine,fixture-rod{route}; copied-save trial only.\n")

    def test_dual_native_assets(self):
        log=self.fixture()
        draft=measured_auto_candidate(log)
        self.assertNotIn("terrainPreview",draft)
        assets=bundle_bytes(draft,log,CATALOG,renewable=True)
        dock,=(json.loads(v) for k,v in assets.items() if "/POI/Dock/" in k)
        shoal,=(json.loads(v) for k,v in assets.items() if "/POI/Harvest/" in k)
        self.assertTrue(shoal["doesRestock"])
        self.assertEqual(dock["dockSlots"][0]["position"]["x"],5)
        self.assertEqual({dock[k][0]["speakerData"] for k in
                          ("markets","shipyards","upgraders")},{"fixture-traveler"})

    def test_copies_only_the_sampled_side_and_never_labels_it_sailed(self):
        left = measured_auto_candidate(self.fixture(bend=1),require_passage=True)["approach"]
        right = measured_auto_candidate(self.fixture(bend=-1),require_passage=True)["approach"]
        self.assertEqual(left["waypoints"][0],right["waypoints"][0])
        self.assertNotEqual(left["waypoints"][1],right["waypoints"][1])
        self.assertEqual(left["waypoints"][-1],right["waypoints"][-1])
        self.assertIn("not-sailed", left["status"])
        self.assertLess(left["distanceFromOpenWater"], 90)
        with self.assertRaises(ValueError):
            measured_auto_candidate(self.fixture(bend=0),require_passage=True)

    def test_refuses_stale_arbitrary_duplicate_and_tampered(self):
        log=self.fixture()
        for bad in (log+DLC, log+log.splitlines()[-1], self.fixture(85),
                    log.replace("dock.pontoon-fixture","dock.fixture")):
            with self.assertRaises(ValueError):
                measured_auto_candidate(bad)
        draft=measured_auto_candidate(log)
        fish,=(v for k,v in draft["assets"].items() if "/POI/Harvest/" in k)
        fish["location"]["z"]+=1
        with self.assertRaises(ValueError):
            bundle_bytes(draft,log,CATALOG)
