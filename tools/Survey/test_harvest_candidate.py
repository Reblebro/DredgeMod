import unittest
from harvest_candidate import candidate, route_report, WICKSPRAT

PREFIX = "[Drowned Ledger] "
FIXTURE = "\n".join(PREFIX + line for line in (
    "All three gameplay DLC entitlements verified.",
    "Survey 1: x=100.00 y=0.20 z=10.00",
    "Sail trace start x=100.00 z=10.00; F7 ends.",
    "Survey 2: x=65.00 y=0.12 z=10.00",
    "Sail trace point 24: x=60.00 z=14.00",
    "Survey 3: x=30.00 y=0.07 z=10.00",
    "Survey 4: x=-20.00 y=0.16 z=10.00",
    "Sail trace sampled=True n=80 distance=132.00 maxStep=5.00 x=-19.00 z=10.00; not a terrain or docking pass.",
    "Sail trace start x=-21.00 z=10.00; F7 ends.",
    "Sail trace point 22: x=35.00 z=14.00",
    "Sail trace sampled=True n=72 distance=135.00 maxStep=6.10 x=99.00 z=10.00; not a terrain or docking pass.",
))


class HarvestCandidate(unittest.TestCase):
    def test_output_confines_native_format(self):
        r = candidate(FIXTURE, 0.01, True)
        h = r["runtimeData"]
        self.assertEqual(r["status"], "private-review-candidate-not-installed")
        self.assertEqual(h["location"], {"x": -20.0, "y": .01, "z": 10.0})
        self.assertEqual(h["items"], [WICKSPRAT])
        self.assertEqual(h["nightItems"], [WICKSPRAT])
        self.assertEqual(h["startStock"], 2)
        self.assertFalse(h["doesRestock"])
        self.assertNotIn("scene", h)

    def test_must_confirm_clearance(self):
        with self.assertRaisesRegex(ValueError, "Manually check"):
            candidate(FIXTURE, 0, False)

    def test_needs_both_directions(self):
        with self.assertRaises(ValueError):
            candidate(FIXTURE.rsplit("\n", 1)[0], 0, True)

    def test_no_transport_or_bad_samples(self):
        accidents = (
            FIXTURE.replace("sampled=True", "sampled=False", 1),
            FIXTURE.replace("maxStep=6.10", "maxStep=70.00"),
            FIXTURE.replace("distance=135.00", "distance=35.00"),
            FIXTURE.replace("x=99.00 z=10.00; not", "x=-3.00 z=10.00; not"),
            FIXTURE.replace("Sail trace point 22: x=35.00 z=14.00", "Sail trace refused: position jump"),
            FIXTURE.replace("Sail trace point 22: x=35.00 z=14.00", "Sail trace point 73: x=35.00 z=14.00"),
        )
        for wrong in accidents:
            with self.subTest(wrong=wrong), self.assertRaises(ValueError):
                candidate(wrong, 0, True)

    def test_latest_session_and_dlc_only(self):
        with self.assertRaises(ValueError):
            candidate(FIXTURE + "\n" + PREFIX + "Survey inactive. Missing DLC.", 0, True)
        with self.assertRaises(ValueError):
            candidate(FIXTURE + "\n" + PREFIX + "All three gameplay DLC entitlements verified.", 0, True)
        old = "\n".join((PREFIX + "All three gameplay DLC entitlements verified.",
                         PREFIX + "Sail trace refused: focus lost"))
        self.assertEqual(candidate(old + "\n" + FIXTURE, 0, True), candidate(FIXTURE, 0, True))

    def test_route_report_has_no_placement_payload(self):
        r = route_report(FIXTURE)
        self.assertEqual(r["status"], "trace-consistent-not-clearance")
        self.assertEqual(r["crossings"]["outbound"]["samples"], 80)
        self.assertEqual(r["crossings"]["return"]["distance"], 135)
        self.assertNotIn("runtimeData", r)

    def test_refuses_impossible_sample_steps(self):
        for wrong in (
            FIXTURE.replace("point 24: x=60.00", "point 2: x=60.00"),
            FIXTURE.replace("distance=135.00 maxStep=6.10", "distance=135.00 maxStep=1.00"),
            FIXTURE.replace("distance=135.00", "distance=999.00"),
        ):
            with self.subTest(wrong=wrong), self.assertRaisesRegex(ValueError, "inconsistent"):
                route_report(wrong)

    def test_accepts_rounded_maximum_step(self):
        rounded = FIXTURE.replace("n=72 distance=135.00", "n=72 distance=433.20")
        self.assertEqual(route_report(rounded)["crossings"]["return"]["distance"], 433.20)

    def test_no_guessed_height(self):
        for y in (float("nan"), float("inf"), 40.0):
            with self.subTest(y=y), self.assertRaises(ValueError):
                candidate(FIXTURE, y, True)


if __name__ == "__main__":
    unittest.main()
