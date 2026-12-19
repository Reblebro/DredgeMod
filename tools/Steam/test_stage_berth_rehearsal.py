import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
import warnings
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Survey"))
import test_first_berth_bundle as fixture
from first_berth_bundle import bundle_bytes
from stage_berth_rehearsal import sha, stage, archive_payload, WINCH_FILES, SAVE_WITNESS, CHART_YARN, RECEIPT


class StageBerth(unittest.TestCase):
    def setUp(self):
        ctx = TemporaryDirectory()
        self.addCleanup(ctx.cleanup)
        self.root = Path(ctx.name)
        self.game = self.root / "steamapps/common/DREDGE"
        self.saves = self.root / "steamapps/compatdata/test/saves"
        self.mod = self.root / "DrownedLedger.dll"
        self.bundle = self.root / "Review.zip"
        self.output = self.root / "private-run"
        (self.game / "DREDGE_Data").mkdir(parents=True)
        (self.game / "DREDGE_Data/base").write_bytes(b"assets")
        self.saves.mkdir(parents=True)
        (self.saves / "dredge-save0.bin").write_bytes(b"original")
        (self.saves / "steam_autocloud.vdf").write_bytes(b"excluded")
        for name in WINCH_FILES:
            (self.game / name).write_bytes(b"fixture")
        (self.game / "mod_meta.json").write_text('{"ModGUID":"hacktix.winch","Version":"0.6.2"}')
        self.config = self.game / "doorstop_config.ini"
        self.config.write_text("[UnityDoorstop]\nenabled=true\ntargetAssembly=Winch.dll\n")
        mods = self.game / "Mods/previous"
        mods.mkdir(parents=True)
        (mods / "do-not-load.dll").write_bytes(b"other mod")
        self.mod.write_bytes(b"MZ-DrownedLedger.LastLightTerrain.obj-NativeChartDesk")
        p = bundle_bytes(fixture.BerthBundle().packet(),fixture.NATIVE,fixture.CATALOG)
        with zipfile.ZipFile(self.bundle,"w") as z:
            for name,data in p.items():
                z.writestr(name,data)

    def prepare(self, out=None, digest=None):
        return stage(self.game,self.saves,self.bundle,self.mod,
                     digest or sha(self.mod.read_bytes()),out or self.output)

    def test_opt_in_engine_catalog_cannot_substitute_rank_data(self):
        from first_berth_bundle import ENGINE_CATALOG, ENGINE_IDS, YARD_ID
        data=bundle_bytes(fixture.BerthBundle().packet(),fixture.NATIVE,fixture.CATALOG,engine_pilot=True)
        def write():
            with zipfile.ZipFile(self.bundle,"w") as z:
                for name,blob in data.items(): z.writestr(name,blob)
        write()
        payload,proof=archive_payload(self.bundle)
        self.assertEqual(proof["enginePilot"],"lantern-piston-v1")
        self.assertTrue(all(path in payload for path in ENGINE_CATALOG))
        yard=f"Assets/Shops/{YARD_ID}.json"
        original=data[yard]
        for rows in (
            ["fixture-engine", ENGINE_IDS[0]],
            ["fixture-engine", {"itemData":ENGINE_IDS[0],"count":2,"chance":1},
             {"itemData":ENGINE_IDS[1],"count":1,"chance":1}],
        ):
            stock=json.loads(original);stock["alwaysInStock"]=rows;data[yard]=json.dumps(stock).encode()
            proof=json.loads(data[RECEIPT]);proof["files"][yard]=sha(data[yard]);data[RECEIPT]=json.dumps(proof).encode()
            write()
            with self.assertRaisesRegex(ValueError,"exactly two starters"):
                archive_payload(self.bundle)
        data[yard]=original
        proof=json.loads(data[RECEIPT]);proof["files"][yard]=sha(original);data[RECEIPT]=json.dumps(proof).encode()
        item=ENGINE_CATALOG[1]
        data[item]=data[item].replace(b"19.542857",b"99.999999")
        proof=json.loads(data[RECEIPT]);proof["files"][item]=sha(data[item]);data[RECEIPT]=json.dumps(proof).encode()
        write()
        with self.assertRaisesRegex(ValueError,"differs from reviewed rank"):
            archive_payload(self.bundle)

    def test_stages_independent_game_save_and_only_review_mod(self):
        out = self.prepare()
        self.assertEqual(json.loads((out/"REHEARSAL.json").read_text())["status"],"staged-not-launched")
        (out/"save-copy/dredge-save0.bin").write_bytes(b"rehearsal")
        self.assertEqual((self.saves/"dredge-save0.bin").read_bytes(),b"original")
        self.assertFalse((out/"save-copy/steam_autocloud.vdf").exists())
        self.assertFalse((out/"game/Mods/previous").exists())
        self.assertEqual(len(list((out/"game/Mods").iterdir())),1)
        self.assertEqual(len(list((out/"game/Mods").rglob("*.dll"))),1)
        self.assertTrue(any((out/"game/Mods").rglob("*berth.json")))

    def test_rehearsal_markers_are_paired_new_and_not_live(self):
        (self.game / SAVE_WITNESS).write_text("old game marker")
        (self.saves / SAVE_WITNESS).write_text("old save marker")
        first = self.prepare()
        second = self.prepare(self.root / "private-run-2")
        stamp = (first / "game" / SAVE_WITNESS).read_bytes()
        self.assertRegex(stamp, rb"^[a-f0-9]{32}$")
        self.assertEqual(stamp, (first / "save-copy" / SAVE_WITNESS).read_bytes())
        self.assertNotEqual(stamp, (second / "game" / SAVE_WITNESS).read_bytes())
        self.assertEqual((self.game / SAVE_WITNESS).read_text(), "old game marker")
        self.assertEqual((self.saves / SAVE_WITNESS).read_text(), "old save marker")
        self.assertEqual(json.loads((first / "REHEARSAL.json").read_text())["nativeSaveRouting"], "unverified")

    def test_refuses_live_or_existing_output(self):
        with self.assertRaisesRegex(ValueError,"outside Steam"):
            self.prepare(self.game/"preview")
        self.prepare()
        with self.assertRaisesRegex(ValueError,"new output directory"):
            self.prepare()

    def test_refuses_link_and_nonlocal_loader(self):
        self.config.write_text("[UnityDoorstop]\nenabled=true\ntargetAssembly=/live/Winch.dll")
        with self.assertRaisesRegex(ValueError,"locally"):
            self.prepare()
        self.config.write_text("[UnityDoorstop]\nenabled=true\ntargetAssembly=Winch.dll")
        (self.game/"DREDGE_Data/link").symlink_to(self.saves)
        with self.assertRaisesRegex(ValueError,"plain directory"):
            self.prepare()
        self.assertFalse(self.output.exists())

    def test_refuses_altered_chart_even_with_matching_archive_digest(self):
        with zipfile.ZipFile(self.bundle) as z:
            files = {name: z.read(name) for name in z.namelist()}
        files[CHART_YARN] += b"\n// different source"
        record = json.loads(files[RECEIPT])
        record["files"][CHART_YARN] = sha(files[CHART_YARN])
        files[RECEIPT] = json.dumps(record).encode()
        with zipfile.ZipFile(self.bundle, "w") as z:
            for name, data in files.items():
                z.writestr(name, data)
        with self.assertRaisesRegex(ValueError, "Chart dialogue differs"):
            self.prepare()
        self.assertFalse(self.output.exists())

    def test_refuses_duplicate_or_bad_digest(self):
        with self.assertRaisesRegex(ValueError,"does not match"):
            self.prepare(digest="9"*64)
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", UserWarning)
            with zipfile.ZipFile(self.bundle,"a") as z:
                z.writestr("PRIVATE-BERTH-RECEIPT.json","{}")
        with self.assertRaisesRegex(ValueError,"duplicate"):
            archive_payload(self.bundle)
        self.assertFalse(self.output.exists())


if __name__ == "__main__":
    unittest.main()
