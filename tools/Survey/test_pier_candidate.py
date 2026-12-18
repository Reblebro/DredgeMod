import math
import unittest
from pier_candidate import DOCK_ID, pier_candidate, transform

P = "[Drowned Ledger] "
RUN = "\n".join(P + t for t in (
    "All three gameplay DLC entitlements verified.",
    "Survey 1: x=0.00 y=0.15 z=-27.00",
    "Sail trace start x=0.00 z=-27.00; F7 ends.",
    "Survey 2: x=16.00 y=0.15 z=-28.00",
    "Sail trace point 25: x=16.00 z=-28.00",
    "Survey 3: x=32.00 y=0.15 z=-23.00",
    "Survey 4: x=49.00 y=0.15 z=-17.00",
    "Sail trace sampled=True n=74 distance=58.21 maxStep=3.00 x=49.00 z=-17.00; not a terrain or docking pass.",
    "Sail trace start x=49.00 z=-17.00; F7 ends.",
    "Sail trace point 25: x=16.00 z=-28.00",
    "Sail trace sampled=True n=76 distance=58.50 maxStep=3.00 x=0.00 z=-27.00; not a terrain or docking pass.",
))


class Pier(unittest.TestCase):
    def test_matching_pier_and_native_fishing_spot(self):
        result = pier_candidate(RUN, (0, 0), .10, 0, True)
        assets = result["assets"]
        dock = assets[f"Assets/POI/Dock/{DOCK_ID}.json"]
        self.assertEqual(dock["dockData"], DOCK_ID)
        self.assertEqual(dock["location"], {"x": 0, "y": .1, "z": -21})
        self.assertEqual(dock["rotation"]["y"], 90)
        self.assertEqual(dock["dockSlots"][0]["position"]["x"], 6)
        self.assertEqual(len(assets), 4)
        self.assertIn("market", result["notVerified"])

    def test_world_yaw_matches_pier_heading(self):
        self.assertAlmostEqual(transform((200, 300), 90, 0, -21)[0], 179)
        self.assertAlmostEqual(transform((200, 300), 90, 0, -21)[1], 300)

    def test_no_guesses(self):
        for center, y, yaw, cleared in (
            ((15, 0), 0, 0, True), ((0, 0), math.nan, 0, True),
            ((0, 0), 0, math.inf, True), ((0, 0), 0, 0, False),
        ):
            with self.subTest(center=center,y=y,yaw=yaw,cleared=cleared), self.assertRaises(ValueError):
                pier_candidate(RUN, center, y, yaw, cleared)
        with self.assertRaises(ValueError):
            pier_candidate(RUN.rsplit("\n", 1)[0], (0, 0), 0, 0, True)

    def test_approach_must_not_clip_island_envelope(self):
        with self.assertRaisesRegex(ValueError, "clearance buffer"):
            pier_candidate(RUN, (0, -7), 0, 0, True)

if __name__ == "__main__":
    unittest.main()
