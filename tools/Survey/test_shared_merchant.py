import re
import unittest
from pier_candidate import pier_candidate
from shared_merchant import assemble
from test_pier_candidate import RUN


def translated(dx):
    return re.sub(r"x=(-?\d+\.\d\d)", lambda m:f"x={float(m[1])+dx:.2f}", RUN)


def fixture():
    return {
        "last-light": {"pier": pier_candidate(RUN, (0,0), 0, 0, True),
                       "stock": ["fixture-engine-coastal"]},
        "gallows-keys": {"pier": pier_candidate(translated(100), (100,3), 0, 0, True, "gallows-keys"),
                         "stock": ["fixture-rod-reef"]},
        "bellmouth": {"pier": pier_candidate(translated(200), (200,11), 0, 0, True, "bellmouth"),
                      "stock": ["fixture-rod-deep"]},
    }


class SharedMerchant(unittest.TestCase):
    def test_one_speaker_three_native_boat_upgrade_desks(self):
        data = fixture()
        packet = assemble("fixture-native-merchant", data)
        self.assertFalse(packet["routeBetweenPortsVerified"])
        self.assertEqual(len(packet["ports"]), 3)
        self.assertEqual(len(packet["assets"]), 22)
        docks = [v for k,v in packet["assets"].items() if k.startswith("Assets/POI/Dock/")]
        self.assertEqual(len(docks),3)
        for dock in docks:
            self.assertEqual({dock[k][0]["speakerData"] for k in ("markets","shipyards","upgraders")},
                             {"fixture-native-merchant"})
        stocks = [v["alwaysInStock"] for path,v in packet["assets"].items() if path.startswith("Assets/Shops/") and v["alwaysInStock"]]
        self.assertEqual(len({x for tier in stocks for x in tier}),3)
        self.assertEqual(packet, assemble("fixture-native-merchant", data))

    def test_reject_missing_duplicate_and_overlapping_drafts(self):
        ports = fixture(); del ports["bellmouth"]
        with self.assertRaisesRegex(ValueError, "each island"):
            assemble("fixture-native-merchant", ports)
        ports = fixture(); ports["bellmouth"]["stock"] = ports["last-light"]["stock"]
        with self.assertRaisesRegex(ValueError, "duplicate"):
            assemble("fixture-native-merchant", ports)
        ports = fixture(); ports["bellmouth"]["pier"]["terrainPreview"]["center"]["x"] = 8
        with self.assertRaisesRegex(ValueError, "overlap"):
            assemble("fixture-native-merchant", ports)
        ports = fixture()
        ports["bellmouth"]["pier"]["evidenceSha256"] = ports["last-light"]["pier"]["evidenceSha256"]
        with self.assertRaisesRegex(ValueError, "reuse"):
            assemble("fixture-native-merchant", ports)
