"""Start RimWorld once with its own save folder and temporary mods, and clean up afterwards.

Other projects may use the same game. A run refuses to start while any RimWorld process exists, creates
only marked folders in the game's Mods folder, removes only the folders that it created, and stops only
the process that it started. Windows only.
"""

import csv
import shutil
import subprocess
import time
import uuid
from pathlib import Path
from xml.sax.saxutils import escape

from mods import CORE, HARMONY, package_id
from package_mod import ROOT


MARKER = ".mw2ce-temporary-mod"
RUNS = ROOT / "artifacts/game-runs"
# Rebuilt by each run, large, and of no use afterwards.
CACHES = ("ShaderCache", "TextureCache", "HardwareProfile")
# The game writes Player.log next to the player's saves even with another save folder, so turn that log
# off. The same text goes to stdout. A crash dialog would keep the process alive until the time limit.
SWITCHES = ("-NoFileLog", "-NoCrashDialog")
# A smaller window makes the game log an error on a display that is scaled to 150% or more.
PREFS = {"volumeMaster": "0", "screenWidth": "1920", "screenHeight": "1080", "fullscreen": "False",
         "runInBackground": "True", "devMode": "False", "resetModsConfigOnCrash": "False",
         "pauseOnError": "False", "langFolderName": "English"}


class GameError(Exception):
    """The game could not be started, or a run did not end as expected."""


def running_games():
    """Return "name (process ID)" for every RimWorld process on this computer."""
    listing = subprocess.run(["tasklist", "/FO", "CSV", "/NH"], capture_output=True, check=True)
    rows = csv.reader(listing.stdout.decode("ascii", "replace").splitlines())
    return [f"{row[0]} ({row[1]})" for row in rows if len(row) > 1 and row[0].lower().startswith("rimworld")]


def refuse_if_running():
    if games := running_games():
        raise GameError(f"RimWorld is already running: {', '.join(games)}. Close it first. Nothing was started.")


def write_config(folder, setup, active):
    """Write the mod list and preferences into a new save folder."""
    config = folder / "Config"
    config.mkdir(parents=True)

    def items(names):
        return "".join(f"<li>{escape(name)}</li>" for name in names)
    # The game activates every installed expansion that is missing from knownExpansions.
    installed = [package_id(path.parent.parent) for path in sorted(setup.game.glob("Data/*/About/About.xml"))]
    known = [name for name in installed if name != CORE]
    header = '<?xml version="1.0" encoding="utf-8"?>\n'
    (config / "ModsConfig.xml").write_text(
        f"{header}<ModsConfigData><version>{escape((setup.game / 'Version.txt').read_text().strip())}</version>"
        f"<activeMods>{items(active)}</activeMods><knownExpansions>{items(known)}</knownExpansions></ModsConfigData>",
        encoding="utf-8")
    prefs = "".join(f"<{name}>{value}</{name}>" for name, value in PREFS.items())
    (config / "Prefs.xml").write_text(f"{header}<PrefsData>{prefs}</PrefsData>", encoding="utf-8")


class TemporaryMods:
    """Copies of mods in the game's Mods folder that exist only inside a with block."""

    def __init__(self, mods_folder, sources):
        self.targets = {mods_folder / f"MW2CE_Temp_{name}": source for name, source in sources.items()}
        self.token = uuid.uuid4().hex
        self.created = []

    def __enter__(self):
        try:
            for target, source in self.targets.items():
                try:
                    target.mkdir()
                except FileExistsError:
                    raise GameError(f"{target} already exists. If no other run is using it, delete it by hand.") from None
                self.created.append(target)
                (target / MARKER).write_text(self.token, encoding="ascii")
                shutil.copytree(source, target, dirs_exist_ok=True)
        except BaseException:
            self.__exit__()
            raise
        return self

    def __exit__(self, *_):
        left = []
        for target in self.created:
            marker = target / MARKER
            # An empty folder is one whose marker could not be written.
            if marker.is_file() and marker.read_text(encoding="ascii") != self.token:
                left.append(target)
                continue
            # Windows can keep a DLL locked for a moment after the game has ended.
            for _ in range(20):
                shutil.rmtree(target, ignore_errors=True)
                if not target.exists():
                    break
                time.sleep(0.5)
            else:
                left.append(target)
        if left:
            raise GameError("Could not remove " + ", ".join(map(str, left)) + ". Delete it by hand.")


def run(setup, name, temporary, files, expected, timeout, command=None):
    """Run the game once and return (run folder, seconds).

    temporary maps a short name to a mod folder that is copied into Mods and loaded last. files maps names to
    text that the run finds in its save folder. expected is the file that the run must write there. The run
    folder is always new, so a result from an earlier run cannot be mistaken for this one.
    """
    if setup.game is None:
        raise GameError("The game directory is needed. Set game in the settings file.")
    if HARMONY not in setup.mods:
        raise GameError(f"Harmony is needed. List {HARMONY} in the settings file.")
    refuse_if_running()
    folder = RUNS / f"{time.strftime('%Y%m%d-%H%M%S')}-{name}-{uuid.uuid4().hex[:4]}"
    active = [HARMONY, CORE, *setup.expansions, *(mod for mod in setup.mods if mod != HARMONY),
              *(package_id(mod) for mod in temporary.values())]
    write_config(folder, setup, active)
    for file, text in files.items():
        (folder / file).write_text(text, encoding="utf-8")
    with TemporaryMods(setup.game / "Mods", temporary), open(folder / "stdout.txt", "wb") as log:
        refuse_if_running()
        start = time.monotonic()
        process = subprocess.Popen([*(command or [setup.game / "RimWorld.exe"]), f"-savedatafolder={folder}", *SWITCHES],
                                   cwd=setup.game, stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
        try:
            code = process.wait(timeout)
        except subprocess.TimeoutExpired:
            raise GameError(f"The game did not finish within {timeout} seconds and was stopped. See {folder}.") from None
        finally:
            if process.poll() is None:
                process.kill()
                process.wait()
        seconds = time.monotonic() - start
    for cache in CACHES:
        shutil.rmtree(folder / cache, ignore_errors=True)
    if code:
        raise GameError(f"The game ended with exit code {code} after {seconds:.0f} seconds. See {folder}.")
    if not (folder / expected).is_file():
        raise GameError(f"The game ended normally but did not write {expected}. See {folder}.")
    return folder, seconds
