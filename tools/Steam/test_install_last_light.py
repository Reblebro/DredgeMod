import hashlib
import json
from pathlib import Path
import tempfile
import unittest
import zipfile

from install_last_light import MOD, STEAM_BUILD, WINCH, archive_bytes, replace_mod


class LastLightInstaller(unittest.TestCase):
    def make_archive(self, archive, extra=None):
        files = {f"{MOD}/DrownedLedger.dll": b"assembly", f"{MOD}/mod_meta.json": b"{}",
                 f"{MOD}/Assets/Example.json": b"{}", "install-last-light.py": b"pass"}
        receipt = {"commit": "c" * 64, "steamBuild": STEAM_BUILD, "winchVersion": WINCH,
                   "files": {name: hashlib.sha256(data).hexdigest() for name, data in files.items()}}
        with zipfile.ZipFile(archive, "w") as package:
            for name, data in files.items():
                package.writestr(name, data)
            package.writestr("BUILD.json", json.dumps(receipt))
            if extra:
                package.writestr(extra, b"outside the manifest")
        return hashlib.sha256(archive.read_bytes()).hexdigest()

    def test_receipt_and_archive_digest(self):
        with tempfile.TemporaryDirectory() as temp:
            archive = Path(temp).resolve() / "release.zip"
            expected = self.make_archive(archive)
            build, files = archive_bytes(archive, expected)
            self.assertEqual(build["commit"], "c" * 64)
            self.assertEqual(files[f"{MOD}/DrownedLedger.dll"], b"assembly")
            with self.assertRaisesRegex(ValueError, "SHA-256"):
                archive_bytes(archive, "0" * 64)
            tampered = self.make_archive(archive, f"{MOD}/Assets/unknown.json")
            with self.assertRaisesRegex(ValueError, "build receipt"):
                archive_bytes(archive, tampered)
            traversal = self.make_archive(archive, f"{MOD}/Assets/../../save.bin")
            with self.assertRaisesRegex(ValueError, "archive entry"):
                archive_bytes(archive, traversal)

    def test_swap_backup_and_failed_swap_restore_only_the_mod(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp).resolve()
            target, incoming, backup_root = [root / name for name in ("mod", "incoming", "backups")]
            for folder in (target, incoming, backup_root):
                folder.mkdir()
            save = root / "save.bin"
            save.write_bytes(b"existing save")
            (target / "version").write_text("old")
            (incoming / "version").write_text("new")
            with self.assertRaises(FileNotFoundError):
                replace_mod(target, root / "missing", backup_root)
            self.assertEqual((target / "version").read_text(), "old")
            backup = replace_mod(target, incoming, backup_root)
            self.assertEqual((target / "version").read_text(), "new")
            replace_mod(target, backup, backup_root)
            self.assertEqual((target / "version").read_text(), "old")
            removed = replace_mod(target, None, backup_root)
            self.assertEqual((removed / "version").read_text(), "old")
            self.assertFalse(target.exists())
            self.assertEqual(save.read_bytes(), b"existing save")
