from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

import install_circuit_preview as installer


class PreviewInstaller(unittest.TestCase):
    def test_update_from_extra_steam_library_and_rollback(self):
        self.verify_cycle()

    def verify_cycle(self, replacement=b"MZ DrownedLedger.LastLightTerrain.obj"):
        with TemporaryDirectory() as tmp:
            root = Path(tmp)
            home = root/"home"
            steam = home/".local/share/Steam/steamapps"
            lib = root/"new library"
            game = lib/"steamapps/common/DREDGE"
            mod = game/"Mods"/installer.MOD
            pack = root/"preview"
            for p in (steam,mod,pack):
                p.mkdir(parents=True)
            (steam/"libraryfolders.vdf").write_text(f'"0"\n{{\n"path" "{lib}"\n}}')
            (lib/"steamapps/appmanifest_1562430.acf").write_text('"installdir" "DREDGE"')
            (game/"DREDGE.exe").touch()
            save = root/"original-save.bin"
            save.write_bytes(b"never change")
            manifest, old = b"known manifest", b"known DLL"
            (mod/"mod_meta.json").write_bytes(manifest)
            installed = mod/installer.DLL
            installed.write_bytes(old)
            (pack/installer.DLL).write_bytes(replacement)
            (pack/"dll.sha256").write_text(installer.digest(replacement))
            with patch.object(installer,"PREVIOUS",{installer.digest(old)}), \
                 patch.object(installer,"OLD_META",installer.digest(manifest)), \
                 patch.object(installer,"running",return_value=False):
                self.assertEqual(installer.discover(home),game)
                installer.install(game,pack)
                self.assertEqual(installed.read_bytes(),replacement)
                self.assertEqual((mod/installer.BACKUP).read_bytes(),old)
                installer.install(game,pack)
                installer.install(game,pack,rollback=True)
                self.assertEqual(installed.read_bytes(),old)
                self.assertEqual(save.read_bytes(),b"never change")
                installed.write_bytes(b"unknown DLL")
                with self.assertRaisesRegex(ValueError,"Unrecognized"):
                    installer.install(game,pack)
                self.assertEqual(installed.read_bytes(),b"unknown DLL")
                installed.write_bytes(old)
                (pack/"dll.sha256").write_text("broken")
                with self.assertRaisesRegex(ValueError,"integrity"):
                    installer.install(game,pack)
                self.assertEqual(installed.read_bytes(),old)


if __name__ == "__main__":
    unittest.main()
