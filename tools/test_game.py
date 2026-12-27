"""Tests for the game base with a stand-in for the game. Run: python tools/test_game.py

They never start RimWorld and use a temporary directory in place of the game's. The weapons are invented.
"""

import io
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from contextlib import redirect_stderr
from pathlib import Path
from unittest.mock import patch
from xml.etree import ElementTree as ET

import game
import mods
import weapon_tool


# Does what mode.txt says and records what it saw in the Mods folder.
STAND_IN = """
import os, sys, time
from pathlib import Path
folder = Path(next(a for a in sys.argv if a.startswith("-savedatafolder=")).split("=", 1)[1])
mode = (folder / "mode.txt").read_text()
(folder / "seen.txt").write_text("\\n".join(sorted(os.listdir("Mods"))))
if mode == "hang":
    time.sleep(60)
if mode == "crash":
    (folder / "out.xml").write_text("half")
    sys.exit(3)
if mode == "ok":
    (folder / "out.xml").write_text("done")
"""


class GameTest(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        root = Path(directory.name)
        self.game = root / "game"
        ids = {self.game / "Data/Core": mods.CORE, self.game / "Data/Odyssey": "ludeon.rimworld.odyssey",
               self.game / "Mods/Other": "other.mod", root / "harmony": mods.HARMONY, root / "tool": "tool.mod"}
        for folder, name in ids.items():
            (folder / "About").mkdir(parents=True)
            (folder / "About/About.xml").write_text(f"<ModMetaData><packageId>{name}</packageId></ModMetaData>")
        (self.game / "Version.txt").write_text("1.7.0 rev1")
        self.stand_in = root / "stand_in.py"
        self.stand_in.write_text(STAND_IN)
        self.tool, self.root = root / "tool", root
        self.setup = mods.Setup(self.game, None, {}, {mods.HARMONY: root / "harmony"})
        for target, value in (("RUNS", root / "runs"), ("running_games", lambda: [])):
            patcher = patch.object(game, target, value)
            patcher.start()
            self.addCleanup(patcher.stop)

    def run_game(self, mode, timeout=30):
        return game.run(self.setup, "test", {"Tool": self.tool}, {"mode.txt": mode}, "out.xml", timeout,
                        [sys.executable, self.stand_in])

    def assert_clean(self):
        self.assertEqual(os.listdir(self.game / "Mods"), ["Other"])

    def test_success(self):
        folder, _ = self.run_game("ok")
        self.assertEqual((folder / "out.xml").read_text(), "done")
        self.assertEqual((folder / "seen.txt").read_text().split(), ["MW2CE_Temp_Tool", "Other"])
        config = ET.parse(folder / "Config/ModsConfig.xml")
        self.assertEqual([n.text for n in config.findall("activeMods/li")], [mods.HARMONY, mods.CORE, "tool.mod"])
        # An expansion that is not listed here would be activated by the game.
        self.assertEqual([n.text for n in config.findall("knownExpansions/li")], ["ludeon.rimworld.odyssey"])
        self.assert_clean()

    def test_failures(self):
        for mode, message, timeout in (("crash", "exit code 3", 30), ("hang", "did not finish within 1 ", 1),
                                       ("silent", "did not write out.xml", 30)):
            with self.subTest(mode):
                with patch.object(subprocess, "Popen", wraps=subprocess.Popen) as started:
                    processes = []
                    started.side_effect = lambda *a, **k: processes.append(game_popen(*a, **k)) or processes[-1]
                    with self.assertRaisesRegex(game.GameError, message):
                        self.run_game(mode, timeout)
                self.assertIsNotNone(processes[0].poll())
                self.assert_clean()

    def test_refuses_while_the_game_runs(self):
        # A harmless program with the game's name. It must survive the refusal.
        program = self.root / "RimWorld.exe"
        shutil.copy(Path(os.environ["SystemRoot"], "System32/PING.EXE"), program)
        process = subprocess.Popen([program, "-n", "60", "127.0.0.1"], stdout=subprocess.DEVNULL)
        try:
            with patch.object(game, "running_games", real_running_games):
                with self.assertRaisesRegex(game.GameError, rf"already running: .*RimWorld.exe \({process.pid}\)"):
                    self.run_game("ok")
            self.assertIsNone(process.poll())
        finally:
            process.kill()
            process.wait()
        self.assertFalse((self.root / "runs").exists())
        self.assert_clean()

    def test_game_started_during_preparation(self):
        with patch.object(game, "running_games", side_effect=[[], ["RimWorld.exe (1)"]]):
            with self.assertRaisesRegex(game.GameError, "already running"):
                self.run_game("ok")
        self.assert_clean()

    def test_keeps_an_existing_folder(self):
        folder = self.game / "Mods/MW2CE_Temp_Tool"
        folder.mkdir()
        for name in ("mine.txt", game.MARKER):
            (folder / name).write_text("another run")
        with self.assertRaisesRegex(game.GameError, "already exists"):
            self.run_game("ok")
        self.assertEqual(sorted(os.listdir(folder)), sorted(["mine.txt", game.MARKER]))

    def test_removes_the_first_mod_if_the_second_fails(self):
        with self.assertRaises(FileNotFoundError):
            with game.TemporaryMods(self.game / "Mods", {"A": self.tool, "B": self.root / "missing"}):
                self.fail("the block must not run")
        self.assert_clean()

    def test_failed_export_removes_the_old_one(self):
        old = self.root / "export.xml"
        old.write_text("old")
        with patch.object(weapon_tool, "export", side_effect=game.GameError("crash")), \
                patch.object(mods, "load", return_value=self.setup), \
                patch.object(weapon_tool, "refuse_if_running"), \
                patch.object(sys, "argv", ["weapon_tool.py", "export", "Gun", "--output", str(old)]):
            with self.assertRaises(SystemExit) as error, redirect_stderr(io.StringIO()):
                weapon_tool.main()
        self.assertEqual(error.exception.code, "Failed: crash")
        self.assertFalse(old.exists())

    def test_rejects_other_mods_than_requested(self):
        def result(*loaded):
            return ET.fromstring("<export><mods>" + "".join(f'<mod id="{i}" path="{p}"/>' for i, p in loaded) + "</mods></export>")
        right = [(mods.HARMONY, self.root / "harmony"), (mods.CORE, self.game / "Data/Core"), ("tool.mod", self.tool)]
        weapon_tool.check_mods(self.setup, result(*right), ["tool.mod"])
        for wrong in (right[:2], [*right, ("extra.mod", self.root)], [(mods.HARMONY, self.root), *right[1:]]):
            with self.assertRaises(game.GameError):
                weapon_tool.check_mods(self.setup, result(*wrong), ["tool.mod"])


def weapon_export(comps="", size=1, variant="", errors=""):
    comps = "".join(f"<li><compClass>{name}</compClass></li>" for name in comps.split())
    return ET.fromstring(f"""<export><errors>{errors}</errors><weapon defName="Gun"><variants>{variant}</variants>
        <loaded><graphicData><drawSize>({size},{size})</drawSize></graphicData><comps>{comps}{SLOTS if size == 2 else ""}</comps>
        </loaded></weapon></export>""")


SLOTS = """<li Class="ModularWeapons2.CompProperties_ModularWeapon"><compClass>ModularWeapons2.CompModularWeapon</compClass>
    <partsMounts><li><mountDef>Rail</mountDef></li></partsMounts></li>"""
VARIANT = '<li defName="Child" parent="Gun" ownComps="{}" drawSize="({},{})" comps="A {}"/>'


class CompareTest(unittest.TestCase):
    before = weapon_export("A", variant=VARIANT.format("none", 1, 1, ""), errors="<li>old</li>")

    def faults(self, **changes):
        after = {"comps": "A", "size": 2, "variant": VARIANT.format("none", 1, 1, ""), "errors": "<li>old</li>"} | changes
        return weapon_tool.compare(self.before, weapon_export(**after), {"Gun": ["Rail"]})

    def test_accepts_a_correct_patch(self):
        self.assertEqual(self.faults(), [])

    def test_reports_each_fault(self):
        slots = weapon_tool.SLOTS_COMP
        for text, changes in (("Gun: wrong size", {"comps": f"A {slots}", "size": 1.5}),
                              ("Gun: did not receive its slots", {"size": 1}),
                              (f"Gun: 2 components of type {slots}", {"comps": f"A {slots}"}),
                              ("Gun: 2 components of type A", {"comps": "A A"}),
                              ("Gun: the patch removes a component of type A", {"comps": ""}),
                              ("Child: inherits from Gun and has the wrong size", {"variant": VARIANT.format("none", 2, 2, "")}),
                              ("because it has no component list", {"variant": VARIANT.format("none", 1, 1, slots)}),
                              ("because it only adds", {"variant": VARIANT.format("adds", 1, 1, slots)}),
                              ("only with the patch: new", {"errors": "<li>old</li><li>new</li>"}),
                              ("only with the patch: old", {"errors": "<li>old</li><li>old</li>"})):
            with self.subTest(text):
                self.assertIn(text, "\n".join(self.faults(**changes)))


class NamesTest(unittest.TestCase):
    def test_finds_every_weapon_that_the_package_patches(self):
        with tempfile.TemporaryDirectory() as directory:
            folder = Path(directory, "Common/Patches")
            folder.mkdir(parents=True)
            (folder / "Two.xml").write_text('<xpath>Defs/ThingDef[defName="GunA" or defName="GunB"]/comps</xpath>', encoding="utf-8-sig")
            self.assertEqual(weapon_tool.patched_by(Path(directory)), {"GunA", "GunB"})


class JudgeTest(unittest.TestCase):
    def judge(self, *lines):
        passed = [f"ok\tGun\t{check}\t" for check in weapon_tool.TEST_CHECKS]
        return weapon_tool.judge(["Gun"], [*passed[len(lines) if "FAIL" in "".join(lines) else 0:], *lines])

    def test_states(self):
        self.assertEqual(self.judge()[0], {"Gun": "passed"})
        self.assertEqual(self.judge("not covered\tGun\tfiring\tbeam")[0], {"Gun": "partly covered"})
        states, _, faults = self.judge("FAIL\tGun\tparts and firing\tbroken")
        self.assertEqual((states, faults), ({"Gun": "failed"}, ["Gun: parts and firing: broken"]))

    def test_missing_result_is_a_fault(self):
        states, _, faults = weapon_tool.judge(["Gun"], ["ok\tGun\tparts and firing\t", "FAIL\t\tload\tcrash"])
        self.assertEqual(states, {"Gun": "failed"})
        self.assertEqual(faults, ["game: load: crash", "Gun: save and load: no result", "Gun: firing after loading: no result"])


game_popen = subprocess.Popen
real_running_games = game.running_games

if __name__ == "__main__":
    unittest.main()
