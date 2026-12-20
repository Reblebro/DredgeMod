import json
from pathlib import Path
import subprocess
import sys
from unittest.mock import patch
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Survey"))
import test_auto_berth_seed as seed_fixture
import test_stage_berth_rehearsal as stage_fixture
from stage_berth_rehearsal import sha, stage


class StageLocalPontoon(unittest.TestCase):
    def setUp(self):
        self.f = stage_fixture.StageBerth()
        self.addCleanup(self.f.doCleanups)
        self.f.setUp()
        self.log = self.f.game / "Logs/latest.log"
        self.log.parent.mkdir()
        self.seed = seed_fixture.PontoonSeed().fixture(bend=1)
        self.log.write_text("UNRELATED PRIVATE LOG LINE\n" + self.seed)
        self.f.mod.write_bytes(b"MZ-DrownedLedger.LastLightTerrain.obj-AutomaticBerthSearch-NativeShoalProgression-NativeLastLightLandfall-NativeChartDesk-TryOpenPassage")

    def prepare(self):
        f = self.f
        return stage(f.game, f.saves, None, f.mod, sha(f.mod.read_bytes()), f.output)

    def test_local_command_stages_only_private_assets(self):
        f = self.f
        args = [sys.executable, "-B", str(Path(__file__).with_name("stage_berth_rehearsal.py")),
                "--local-pontoon", "--game", str(f.game), "--saves", str(f.saves),
                "--assembly", str(f.mod), "--output", str(f.output),
                "--assembly-sha256", sha(f.mod.read_bytes())]
        subprocess.run(args, check=True, capture_output=True)
        record = json.loads((f.output/"REHEARSAL.json").read_text())
        self.assertEqual(record["candidateSource"], "local-stock-pontoon")
        self.assertEqual(record["shoalRestock"],"native-cadence")
        self.assertEqual(record["approach"]["status"], "measured-water-corridor-not-sailed")
        self.assertEqual(record["approach"]["fromPontoon"], "dock.pontoon-fixture")
        self.assertEqual(len(record["approach"]["waypoints"]), 5)
        self.assertEqual(record["isolatedRuntimeFlags"]["DROWNED_LEDGER_BERTH_TERRAIN"],"1")
        self.assertNotIn("DROWNED_LEDGER_AUTO_BERTH",record["isolatedRuntimeFlags"])
        native, = (f.output/"game/Mods").glob("*/Assets/POI/Dock/*berth.json")
        fish, = (f.output/"game/Mods").rglob("*wicksprat-pilot.json")
        self.assertEqual(json.loads(native.read_text())["markets"][0]["speakerData"],"fixture-traveler")
        self.assertTrue(json.loads(fish.read_text())["doesRestock"])
        self.assertFalse((f.output/"game/Logs").exists())
        self.assertNotIn("UNRELATED", json.dumps(record))
        self.assertIn("UNRELATED", self.log.read_text())
        self.assertEqual((f.saves/"dredge-save0.bin").read_bytes(),b"original")
        self.assertEqual(list((f.game/"Mods").iterdir()),[f.game/"Mods/previous"])

    def test_older_seed_cannot_stage_without_a_corridor(self):
        self.log.write_text(seed_fixture.PontoonSeed().fixture())
        with self.assertRaisesRegex(ValueError, "No measured bypass passage"):
            self.prepare()
        self.assertFalse(self.f.output.exists())

    def test_rejects_invalid_or_stale_log_without_output(self):
        self.log.write_text(self.seed + "[Drowned Ledger] Survey inactive. Missing DLC.\n")
        with self.assertRaisesRegex(ValueError,"latest all-DLC"):
            self.prepare()
        self.assertFalse(self.f.output.exists())

    def test_rejects_link_and_running_game(self):
        with patch("stage_berth_rehearsal.running",return_value=True):
            with self.assertRaisesRegex(ValueError,"Close DREDGE"):
                self.prepare()
        self.log.unlink()
        is_source = self.f.saves/"dredge-save0.bin"
        self.log.symlink_to(is_source)
        with self.assertRaisesRegex(ValueError,"plain file"):
            self.prepare()
        self.assertFalse(self.f.output.exists())

    def test_refuses_older_review_binary(self):
        self.f.mod.write_bytes(b"MZ-DrownedLedger.LastLightTerrain.obj-NativeChartDesk")
        with self.assertRaisesRegex(ValueError,"current automatic-berth"):
            self.prepare()
        self.assertFalse(self.f.output.exists())
