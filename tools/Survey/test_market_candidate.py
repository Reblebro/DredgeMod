import unittest

from market_candidate import COUNTER_ID, COUNTER_KEY, GRID, add_market
from pier_candidate import DOCK_ID, pier_candidate
from test_pier_candidate import RUN


class NativeMarket(unittest.TestCase):
    def ready_fixture(self):
        return pier_candidate(RUN, (0, 0), 0, 0, True)

    def test_sales_only_native_counter(self):
        review = add_market(self.ready_fixture(), "fixture-native-fishmonger")
        assets = review["assets"]
        (market,) = assets[f"Assets/POI/Dock/{DOCK_ID}.json"]["markets"]
        self.assertEqual(market["itemTypesBought"], ["GENERAL"])
        self.assertEqual(market["itemSubtypesBought"], ["FISH"])
        self.assertEqual(market["bulkItemSubtypesBought"], ["FISH"])
        self.assertTrue(market["allowBulkSell"])
        self.assertFalse(market["allowStorageAccess"])
        self.assertFalse(market["allowRepairs"])
        self.assertEqual(market["sellValueModifier"], .5)
        self.assertEqual(assets[f"Assets/Shops/{COUNTER_ID}.json"], {"gridKey": GRID, "alwaysInStock": []})
        self.assertEqual(assets[f"Assets/GridConfigs/{COUNTER_ID}.json"]["gridKey"], market["marketTabs"][0]["gridKey"])
        self.assertIn(COUNTER_KEY, assets["Assets/Localization/en.json"])
        self.assertEqual(review["status"], "private-review-only-never-auto-install")
        self.assertIn("market", review["notVerified"])

    def test_refuses_unknown_format_and_duplicate(self):
        review = self.ready_fixture()
        for key in ("", "Fish Monger", "../fish"):
            with self.subTest(key=key), self.assertRaises(ValueError):
                add_market(review, key)
        add_market(review, "fixture-native-fishmonger")
        with self.assertRaisesRegex(ValueError, "already"):
            add_market(review, "fixture-native-fishmonger")
        with self.assertRaises(ValueError):
            add_market({"status": "installed"}, "fixture-native-fishmonger")


if __name__ == "__main__":
    unittest.main()
