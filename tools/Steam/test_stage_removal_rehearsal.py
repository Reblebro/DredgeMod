import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from stage_removal_rehearsal import DOCK, SAVE_WITNESS, VISIT, stage_removal


class RemovalRehearsalTests(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        base = Path(tmp.name)
        self.game, self.saves, self.output = [base / n for n in ("game", "save-copy", "recovery")]
        self.game.mkdir()
        self.saves.mkdir()
        self.game.joinpath(VISIT).touch()
        for root in (self.game, self.saves):
            root.joinpath(SAVE_WITNESS).write_text("a"*32)
        self.native = self.saves / "dredge-save0.bin"
        self.winch = self.saves / "dredge-save0.json"
        self.native.write_bytes(b"untouched native fixture")
        self.winch.write_text(json.dumps({"dockId": DOCK}))
        self.saves.joinpath("dredge-save0.bin.bak").write_bytes(b"bad fallback")
        self.saves.joinpath("dredge-save1.bin").write_bytes(b"unrelated")
        self.saves.joinpath("steam_autocloud.vdf").touch()

    def test_same_slot_both_variants_without_backup_or_cloud(self):
        before = {p.name:p.read_bytes() for p in self.saves.iterdir()}
        r = stage_removal(self.game, self.saves, self.output, 0)
        self.assertEqual(r["status"], "staged-not-launched")
        self.assertEqual(set(r["variants"]["vanilla-no-winch"]), {self.native.name})
        self.assertEqual(set(r["variants"]["winch-without-add-on"]), {self.native.name,self.winch.name})
        for name, payload in r["variants"].items():
            p = self.output / name
            self.assertEqual(set(q.name for q in p.iterdir()), set(payload))
            for file in payload:
                self.assertEqual((p/file).read_bytes(), before[file])
        self.assertEqual(before, {p.name:p.read_bytes() for p in self.saves.iterdir()})

    def test_requires_authorized_matching_rehearsal(self):
        self.saves.joinpath(SAVE_WITNESS).write_text("b"*32)
        with self.assertRaisesRegex(ValueError, "same marked rehearsal"):
            stage_removal(self.game, self.saves, self.output, 0)
        self.assertFalse(self.output.exists())

    def test_rejects_save_not_at_our_dock(self):
        self.winch.write_text('{"dockId":"dock.outcast-isle"}')
        with self.assertRaisesRegex(ValueError, "at Last Light"):
            stage_removal(self.game, self.saves, self.output, 0)
        self.assertFalse(self.output.exists())

    def test_rejects_reuse_nested_and_symbolic_inputs(self):
        self.output.mkdir()
        with self.assertRaises(ValueError):
            stage_removal(self.game, self.saves, self.output, 0)
        with self.assertRaises(ValueError):
            stage_removal(self.game, self.saves, self.saves/"new", 0)
        self.native.unlink()
        self.native.symlink_to(self.winch)
        fresh = self.output.parent/"fresh"
        with self.assertRaises(ValueError):
            stage_removal(self.game, self.saves, fresh, 0)
        self.assertFalse(fresh.exists())

