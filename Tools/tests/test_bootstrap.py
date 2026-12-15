# SPDX-License-Identifier: AGPL-3.0-or-later

import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]


@unittest.skipUnless(shutil.which("git"), "Git não está disponível")
class BootstrapTest(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name) / "checkout"
        (self.root / "BuildChecker" / "hooks").mkdir(parents=True)
        for path in ("RUN_THIS.py", "BuildChecker/git_helper.py"):
            shutil.copy2(ROOT / path, self.root / path)
        self.env = os.environ.copy()
        self.env.pop("GITHUB_ACTIONS", None)
        self.env.update(
            GIT_CONFIG_GLOBAL=os.devnull,
            GIT_CONFIG_NOSYSTEM="1",
            GIT_ALLOW_PROTOCOL="file",
            GIT_CEILING_DIRECTORIES=str(self.root.parent),
        )

    def git(self, *args):
        return subprocess.run(
            ["git", *args],
            cwd=self.root,
            env=self.env,
            check=True,
            capture_output=True,
            text=True,
        )

    def bootstrap(self):
        return subprocess.run(
            [sys.executable, "RUN_THIS.py"],
            cwd=self.root,
            env=self.env,
            capture_output=True,
            text=True,
        )

    def test_fails_without_git_metadata(self):
        result = self.bootstrap()
        self.assertIn("downloaded this repository directly", result.stdout)
        self.assertNotEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_fails_when_submodule_cannot_be_downloaded(self):
        self.git("init")
        missing = (self.root.parent / "missing-engine.git").as_uri()
        (self.root / ".gitmodules").write_text(
            '[submodule "engine"]\n\tpath = engine\n\turl = {}\n'.format(missing),
            encoding="utf-8",
        )
        self.git("add", ".gitmodules")
        self.git("update-index", "--add", "--cacheinfo", "160000," + "1" * 40 + ",engine")
        result = self.bootstrap()
        self.assertIn("git submodule update --init --recursive", result.stdout)
        self.assertIn("Error: command exited with code", result.stdout)
        self.assertNotEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_succeeds_when_setup_succeeds(self):
        self.git("init")
        result = self.bootstrap()
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
