"""Read weapon definitions from the running game. See docs/plan/issue_6/03-weapon-tool-plan.md.

Exit codes: 0 success, 1 the game run failed, 2 wrong input.
"""

import argparse
import shutil
import subprocess
import sys
from pathlib import Path
from xml.etree import ElementTree as ET

import mods
from game import GameError, refuse_if_running, run
from mods import CORE, HARMONY
from package_mod import ROOT


EXPORT_SOURCE = ROOT / "tools/export_mod"
EXPORT_ID = "mw2ce.tools.export"
PATCH_ID = "kaitorisenkou.modularweapons2.cepatch"


def build_export_mod(setup):
    """Build the export mod against the installed game and return its folder."""
    harmony = next((dll for folder in reversed(mods.content_dirs(setup.mods[HARMONY], setup.active))
                    if (dll := folder / "Assemblies/0Harmony.dll").is_file()), None)
    if harmony is None:
        raise GameError(f"No 0Harmony.dll in {setup.mods[HARMONY]}")
    output = ROOT / "artifacts/export_mod"
    shutil.rmtree(output, ignore_errors=True)
    result = subprocess.run(["dotnet", "build", EXPORT_SOURCE / "ExportMod.csproj", "-c", "Release", "-v", "quiet", "--nologo",
                             f"-p:RimWorld17Dir={setup.game}", f"-p:HarmonyReference={harmony}",
                             f"-p:OutputPath={output / 'Assemblies'}"], capture_output=True, text=True, errors="replace")
    if result.returncode:
        raise GameError(f"The export mod did not build:\n{result.stdout}{result.stderr}")
    shutil.copytree(EXPORT_SOURCE / "About", output / "About")
    return output


def check_mods(setup, export, extra):
    """Raise an error unless the game loaded exactly the listed mods from the listed folders."""
    expected = {HARMONY: setup.mods[HARMONY], CORE: setup.game / "Data/Core", **setup.expansions, **setup.mods}
    loaded = {mod.get("id").lower(): Path(mod.get("path")) for mod in export.iterfind("mods/mod")}
    if list(loaded) != [*expected, *extra]:
        raise GameError(f"The game loaded other mods than requested. Expected {[*expected, *extra]}, got {list(loaded)}.")
    for name, folder in expected.items():
        if loaded[name].resolve() != folder.resolve():
            raise GameError(f"The game loaded {name} from {loaded[name]} instead of {folder}.")


def export(setup, names, output, timeout, patch=None):
    """Export the named weapons. patch is a folder with this patch, to verify its output."""
    if PATCH_ID in setup.mods:
        raise GameError("Remove this patch from the settings file. An export must show the weapons without it.")
    temporary = {} if patch is None else {"Patch": patch}
    temporary["Export"] = build_export_mod(setup)
    folder, seconds = run(setup, "export", temporary, {"export-request.txt": "\n".join(names)}, "export.xml", timeout)
    result = ET.parse(folder / "export.xml").getroot()
    check_mods(setup, result, [mods.package_id(mod) for mod in temporary.values()])
    if missing := [weapon.get("defName") for weapon in result.iterfind("weapon") if weapon.get("missing")]:
        raise ValueError(f"The game has no weapon named {', '.join(missing)}. See {folder}.")
    output.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(folder / "export.xml", output)
    print(f"Exported {len(names)} weapons to {output} in {seconds:.0f} seconds. "
          f"Startup errors in the game log: {len(result.findall('errors/li'))}")
    for weapon in result.iterfind("weapon"):
        variants = [node.get("defName") or node.get("name") for node in weapon.iterfind("variants/li")]
        print(f"{weapon.get('defName')}: from {weapon.get('mod')}, variants: {', '.join(variants) or 'none'}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    command = commands.add_parser("export", help="Start the game once and write the effective definitions of weapons")
    command.add_argument("weapons", nargs="+", help="defName of each weapon")
    command.add_argument("--output", type=Path, default=ROOT / "artifacts/export.xml")
    command.add_argument("--timeout", type=int, default=300, help="Seconds until the game is stopped. Default: 300")
    command.add_argument("--with-patch", type=Path, metavar="FOLDER",
                         help="Also load this unpacked build of the patch, to verify its result")
    mods.add_arguments(command)
    args = parser.parse_args()
    setup = mods.load(command, args)
    try:
        refuse_if_running()
        # A failed run must not leave an older export that looks like the new one.
        args.output.unlink(missing_ok=True)
        export(setup, list(dict.fromkeys(args.weapons)), args.output, args.timeout, args.with_patch)
    except GameError as error:
        sys.exit(f"Failed: {error}")
    except ValueError as error:
        print(f"Wrong input: {error}", file=sys.stderr)
        sys.exit(2)


if __name__ == "__main__":
    main()
