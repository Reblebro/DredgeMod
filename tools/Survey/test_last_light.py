import copy
import json
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
from last_light import START, STOP, Mark, chart, fish_index, parse_marks

STARTERS = [
    "[Drowned Ledger] Survey 1: x=10.00 y=0.00 z=-10.00",
    "[Drowned Ledger] Survey 2: x=35.00 y=0.50 z=-10.00",
    "[Drowned Ledger] Survey 3: x=75.00 y=0.00 z=-16.00",
    "[Drowned Ledger] Survey 4: x=130.00 y=0.00 z=-45.00",
]
CATALOG = Path(__file__).resolve().parents[2] / "content" / "last-light.json"


class Survey(unittest.TestCase):
    def test_happy_survey(self):
        result = chart(parse_marks("\n".join([START, *STARTERS])))
        self.assertEqual(result["positions"]["dock"], {"x": 10., "y": 0., "z": -10.})
        self.assertEqual(result["legWorldUnits"][0], 25.)
        self.assertIn("manual-sailing-required", result["status"])

    def test_new_verified_session_replaces_old_marks(self):
        marks = parse_marks("\n".join([START, *STARTERS, START, *STARTERS]))
        self.assertEqual(len(marks), 4)

    def test_missing_entitlements(self):
        for lines in [STARTERS, [START, *STARTERS, STOP]]:
            with self.subTest(lines=lines), self.assertRaises(ValueError):
                parse_marks("\n".join(lines))

    def test_mixed_or_truncated_log(self):
        for lines in [STARTERS[1:], STARTERS[:2], [*STARTERS, STARTERS[0]]]:
            with self.subTest(lines=lines), self.assertRaises(ValueError):
                parse_marks("\n".join([START, *lines]))

    def test_refuse_bad_geometry(self):
        marks = parse_marks("\n".join([START, *STARTERS]))
        for role, bad in [(1, Mark(2, 11, 0, -10)), (1, Mark(2, 9999, 0, -10)), (1, Mark(2, 35, 20, -10)), (3, Mark(4, 10, 0, -10)), (2, Mark(3, float("inf"), 0, 0))]:
            edited = marks.copy()
            edited[role] = bad
            with self.subTest(bad=bad), self.assertRaises(ValueError):
                chart(edited)


class Fish(unittest.TestCase):
    def setUp(self):
        self.spec = json.loads(CATALOG.read_text())

    def test_fish_catalog(self):
        index = fish_index(self.spec)
        self.assertEqual([45, 58, 72], [x["value"] for x in index["fish"]])
        self.assertEqual([1, 2, 2], [sum(map(len, x["dimensions"])) for x in index["fish"]])
        self.assertEqual([True, True, False], [x["day"] for x in index["fish"]])
        self.assertEqual(6, len(index["english"]))
        self.assertEqual("authoring-only-not-a-winch-package", index["status"])

    def test_original_art_matches_namespaced_catalog(self):
        art = CATALOG.parent / "art"
        paths = sorted(art.glob("*.svg"))
        expected = {f["id"] for f in self.spec["fish"]}
        self.assertEqual(expected, {p.stem for p in paths})
        svg = "{http://www.w3.org/2000/svg}"
        for p in paths:
            root = ET.parse(p).getroot()
            self.assertEqual(svg + "svg", root.tag)
            self.assertEqual("0 0 128 128", root.attrib["viewBox"])
            self.assertGreaterEqual(len(root.findall(".//" + svg + "path")), 3)

    def test_reject_invalid_content(self):
        first = self.spec["fish"][0]
        for key, bad in [("id", self.spec["fish"][1]["id"]), ("value", -1), ("minSize",900), ("shape",["x.."]), ("swatch",[1,256,2]), ("name",""), ("difficulty","harrowing"), ("day",1)]:
            specimen = copy.deepcopy(self.spec)
            specimen["fish"][0][key] = bad
            with self.subTest(key=key), self.assertRaises(ValueError):
                fish_index(specimen)
