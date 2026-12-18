from collections import Counter
import json
import math
import unittest
from build import AREAS, ROUTE, output, mesh

class IslandKit(unittest.TestCase):
    def test_closed_meshes_and_winding(self):
        for i, area in enumerate(AREAS):
            with self.subTest(island=area["id"]):
                pts, faces = mesh(area, i*.73)
                edges = Counter((a,b) for f in faces for a,b in zip(f, f[1:]+f[:1]))
                self.assertLess(len(faces), 400)
                self.assertTrue(all(n == 1 and edges[b,a] == 1 for (a,b),n in edges.items()))
                volume6 = 0
                for a,b,c in faces:
                    x,y,z = pts[a-1]; u,v,w = pts[b-1]; r,s,t = pts[c-1]
                    volume6 += x*(v*t-w*s) + y*(w*r-u*t) + z*(u*s-v*r)
                self.assertGreater(volume6, 0)
                self.assertLess(min(p[1] for p in pts), 0)
                self.assertGreater(max(p[1] for p in pts), 0)

    def test_sailable_template_and_rising_prices(self):
        data = json.loads(output()["island-chain.json"])
        self.assertEqual(data["state"], "authoring-only-not-in-native-package")
        self.assertEqual(len(data["requiredDlc"]), 3)
        self.assertEqual(len(ROUTE), len(set(ROUTE)))
        self.assertTrue(all(a["approach"] in ROUTE for a in AREAS))
        self.assertTrue(all(a["routeClearance"] >= 6.0 for a in data["areas"]))
        for left, right in zip(AREAS, AREAS[1:]):
            self.assertLess(left["price"][1],right["price"][0])
        for r in data["areas"]:
            for a in data["areas"]:
                self.assertGreater(math.dist(r["catch_area"], a["center"]), a["envelope"])

    def test_assets_are_deterministic(self):
        self.assertEqual(output(), output())
        self.assertEqual(len(output()), 4)

if __name__ == "__main__":
    unittest.main()
