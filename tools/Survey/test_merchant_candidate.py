import unittest
from market_candidate import COUNTER_ID
from merchant_candidate import HULL_ID, YARD_GRID, YARD_ID, merchant
from pier_candidate import DOCK_ID, pier_candidate
from test_pier_candidate import RUN


class Merchant(unittest.TestCase):
    def test_three_native_services_share_one_merchant(self):
        draft = merchant(pier_candidate(RUN, (0, 0), 0, 0, True),
                         "fixture-speaker", ["verified-engine-fixture", "verified-rod-fixture"])
        assets = draft["assets"]
        dock = assets[f"Assets/POI/Dock/{DOCK_ID}.json"]
        fish, yard, hull = dock["markets"][0], dock["shipyards"][0], dock["upgraders"][0]
        self.assertEqual({fish["id"], yard["id"], hull["id"]}, {COUNTER_ID, YARD_ID, HULL_ID})
        self.assertEqual({fish["speakerData"], yard["speakerData"], hull["speakerData"]}, {"fixture-speaker"})
        self.assertEqual(fish["itemSubtypesBought"], ["FISH"])
        self.assertTrue(yard["allowRepairs"])
        self.assertNotIn("allowHullTier5Content", hull)
        self.assertEqual(yard["marketTabs"][0]["gridKey"], YARD_GRID)
        self.assertEqual(assets[f"Assets/Shops/{YARD_ID}.json"]["alwaysInStock"], ["verified-engine-fixture","verified-rod-fixture"])
        self.assertEqual(draft["status"], "private-review-only-never-auto-install")

    def test_no_guessed_empty_duplicate_or_invalid_stock(self):
        for stock in ([], ["native.part","native.part"], ["../engine"], ["a"]*9):
            with self.subTest(stock=stock), self.assertRaises(ValueError):
                merchant(pier_candidate(RUN,(0,0),0,0,True), "fixture-speaker", stock)
