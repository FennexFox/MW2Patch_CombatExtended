"""Read weapon definitions from the running game, and check what this patch does to them.

See docs/plan/issue_6/03-weapon-tool-plan.md. Exit codes: 0 success, 1 a check or the game run failed,
2 wrong input.
"""

import argparse
import re
import shutil
import subprocess
import sys
from collections import Counter
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

import mods
from check_package import load_folders
from game import GameError, refuse_if_running, run
from generate_weapons import write_table
from mods import CORE, HARMONY
from package_mod import DLL, ROOT, WEAPON_FOLDERS


EXPORT_SOURCE = ROOT / "tools/export_mod"
TEST_SOURCE = ROOT / "tools/test_mod"
PATCH_ID = "kaitorisenkou.modularweapons2.cepatch"
TEST_CHECKS = ("parts and firing", "save and load", "firing after loading")
SLOTS_COMP = "ModularWeapons2.CompModularWeapon"
SLOTS_PROPS = "ModularWeapons2.CompProperties_ModularWeapon"


def find_dll(setup, mod, name):
    """Return the DLL that the game loads from a mod."""
    for folder in reversed(mods.content_dirs(mod, setup.active)):
        if (dll := folder / "Assemblies" / name).is_file():
            return dll
    raise GameError(f"No {name} in {mod}")


def build_mod(setup, source, references):
    """Build a tool mod against the installed game and return its folder. references maps property names to DLLs."""
    output = ROOT / "artifacts" / source.name
    shutil.rmtree(output, ignore_errors=True)
    result = subprocess.run(["dotnet", "build", next(source.glob("*.csproj")), "-c", "Release", "-v", "quiet", "--nologo",
                             f"-p:RimWorld17Dir={setup.game}", *(f"-p:{name}={dll}" for name, dll in references.items()),
                             f"-p:OutputPath={output / 'Assemblies'}"], capture_output=True, text=True, errors="replace")
    if result.returncode:
        raise GameError(f"{source.name} did not build:\n{result.stdout}{result.stderr}")
    shutil.copytree(source / "About", output / "About")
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
    temporary["Export"] = build_mod(setup, EXPORT_SOURCE, {"HarmonyReference": find_dll(setup, setup.mods[HARMONY], "0Harmony.dll")})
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


def unpack(package, tables):
    """Copy a package, add the weapons of extra tables, and return its folder."""
    folder = ROOT / "artifacts/checked-package"
    shutil.rmtree(folder, ignore_errors=True)
    if package.is_dir():
        shutil.copytree(package, folder)
    else:
        with ZipFile(package) as archive:
            archive.extractall(folder)
    for table in tables:
        write_table(table, folder / "Common/Patches/Weapons/Tables" / table.stem)
    return folder


def listed_weapons(setup, package):
    """Return {defName: mounts} for this repository's weapons and those that unpack added.

    The repository and not the package decides what is expected, so a patch that the package lacks is noticed.
    """
    loaded = {folder for folder, needs in load_folders(ET.parse(ROOT / "packaging/loadFolders.xml").getroot())
              if not needs or needs & setup.active}
    folders = [package / "Common/Patches/Weapons/Tables"]
    for folder in WEAPON_FOLDERS:
        if folder.split("/")[0] in loaded:
            folders.append(ROOT / folder)
        else:
            print(f"Not checked: {folder}. The mod that it patches is not listed.")
    listed = {}
    for path in sorted(path for folder in folders for path in folder.rglob("*.xml")):
        for operation in ET.parse(path).iter():
            slots = operation.find(f"value/li[@Class='{SLOTS_PROPS}']")
            if slots is not None:
                name = re.search(r'defName="([^"]+)"', operation.findtext("xpath"))[1]
                listed[name] = [mount.text for mount in slots.iterfind("partsMounts/li/mountDef")]
    return listed


def patched_by(package):
    """Return every weapon that the package names, which includes those of the upstream patch."""
    return {name for path in package.rglob("*.xml") for name in re.findall(r'defName="([^"]+)"', path.read_text(encoding="utf-8-sig"))}


def compare(before, after, listed):
    """Return the faults that an export with this patch shows against one without it."""
    faults = []

    def size(text):
        return [float(value) for value in text.strip("()").split(",")]

    def check_comps(name, old, new):
        faults.extend(f"{name}: {count} components of type {comp}, {Counter(old)[comp]} without the patch"
                      for comp, count in Counter(new).items() if count > max(1, Counter(old)[comp]))
        faults.extend(f"{name}: the patch removes a component of type {comp}" for comp in Counter(old) - Counter(new))

    for name, mounts in listed.items():
        old, new = (root.find(f"weapon[@defName='{name}']") for root in (before, after))
        slots = new.find(f"loaded/comps/li[@Class='{SLOTS_PROPS}']")
        got = [] if slots is None else [mount.text for mount in slots.iterfind("partsMounts/li/mountDef")]
        if got != mounts:
            faults.append(f"{name}: did not receive its slots. Expected {', '.join(mounts)}, got {', '.join(got) or 'none'}")
        # MW2 draws on a canvas of twice the size, so the patch must double the size.
        own, patched = (size(node.findtext("loaded/graphicData/drawSize")) for node in (old, new))
        if any(abs(b - 2 * a) > 0.001 for a, b in zip(own, patched)):
            faults.append(f"{name}: wrong size {patched}. Twice the original is {[round(2 * a, 3) for a in own]}")
        check_comps(name, *([comp.text for comp in node.iterfind("loaded/comps/li/compClass")] for node in (old, new)))
        old_variants = {variant.get("defName"): variant for variant in old.iterfind("variants/li")}
        for variant in new.iterfind("variants/li"):
            child = variant.get("defName")
            if not child or child in listed:
                continue
            comps = [node.get("comps", "").split() if node is not None else [] for node in (old_variants.get(child), variant)]
            if child not in old_variants:
                faults.append(f"{child}: exists only with the patch")
            elif variant.get("drawSize") != old_variants[child].get("drawSize"):
                faults.append(f"{child}: inherits from {variant.get('parent')} and has the wrong size "
                              f"{variant.get('drawSize')} instead of {old_variants[child].get('drawSize')}")
            if SLOTS_COMP in comps[1] and SLOTS_COMP not in comps[0]:
                reason = {"none": "it has no component list of its own", "adds": "it only adds to the inherited components"}
                faults.append(f"{child}: receives the slots of {variant.get('parent')} by inheritance, because "
                              + reason.get(variant.get("ownComps"), "a definition between them passes them on"))
            check_comps(child, *comps)
    errors = [Counter(node.text for node in root.iterfind("errors/li")) for root in (before, after)]
    return faults + [f"Startup error only with the patch: {text}" for text in errors[1] - errors[0]]


def check(setup, package, tables, timeout):
    """Export all weapons without and with this patch, and report the faults."""
    package = unpack(package, tables)
    listed = listed_weapons(setup, package)
    exports = []
    # Both exports are always made now, so neither can be outdated.
    for name, patch in (("without-patch", None), ("with-patch", package)):
        output = ROOT / f"artifacts/check/{name}.xml"
        output.unlink(missing_ok=True)
        export(setup, list(listed), output, timeout, patch)
        exports.append(ET.parse(output).getroot())
    return report(compare(*exports, listed), f"{len(listed)} weapons and the definitions that inherit from them")


def judge(names, lines):
    """Return ({weapon: state}, {weapon: untested features}, faults) from the lines that the test mod wrote."""
    results = [line.split("\t") for line in lines]
    # An error of the interface repeats in every frame.
    faults = list(dict.fromkeys(f"{name or 'game'}: {check}: {detail}" for state, name, check, detail in results if state == "FAIL"))
    states, untested = {}, {}
    for name in names:
        own = [(state, check, detail) for state, weapon, check, detail in results if weapon == name]
        done = {check for state, check, _ in own if state != "not covered"}
        # A check without a result must not look like a passed one.
        faults += [f"{name}: {check}: no result" for check in TEST_CHECKS if check not in done]
        untested[name] = [f"{check}: {detail}" for state, check, detail in own if state == "not covered"]
        failed = any(fault.startswith(f"{name}: ") for fault in faults)
        states[name] = "failed" if failed else "partly covered" if untested[name] else "passed"
    return states, untested, faults


def test(setup, package, tables, names, timeout):
    """Attach, remove and fire in the game, and report the faults and what was not covered."""
    package = unpack(package, tables)
    listed = listed_weapons(setup, package)
    if unknown := [name for name in names if name not in patched_by(package)]:
        raise ValueError(f"the package does not patch {', '.join(unknown)}")
    names = names or list(listed)
    references = {"PatchReference": package / DLL, **{f"{name}Reference": find_dll(setup, setup.role(role), f"{name}.dll")
                  for role, name in (("mw2", "ModularWeapons2"), ("ce", "CombatExtended"))}}
    temporary = {"Patch": package, "Test": build_mod(setup, TEST_SOURCE, references)}
    folder, seconds = run(setup, "test", temporary, {"test-request.txt": "\n".join(names)}, "results.txt", timeout,
                          [setup.game / "RimWorld.exe", "-quicktest"])
    lines = (folder / "results.txt").read_text(encoding="utf-8").splitlines()
    states, untested, faults = judge(names, lines)
    for name, notes in untested.items():
        for note in notes:
            print(f"NOT COVERED {name}: {note}")
    count = Counter(states.values())
    print(f"{count['passed']} passed, {count['partly covered']} partly covered, {count['failed']} failed "
          f"in {seconds:.0f} seconds. Results: {folder / 'results.txt'}")
    return report(faults, f"{len(names)} weapons in the game")


def report(faults, subject):
    for fault in faults:
        print(f"FAULT {fault[:700]}{' ... See the results for the rest.' if len(fault) > 700 else ''}")
    print(f"Checked {subject}: {len(faults) or 'no'} faults.")
    return not faults


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    command = commands.add_parser("export", help="Start the game once and write the effective definitions of weapons")
    command.add_argument("weapons", nargs="+", help="defName of each weapon")
    command.add_argument("--output", type=Path, default=ROOT / "artifacts/export.xml")
    command.add_argument("--with-patch", type=Path, metavar="FOLDER",
                         help="Also load this unpacked build of the patch, to verify its result")
    checker = commands.add_parser("check", help="Start the game twice and compare the weapons with and without this patch")
    tester = commands.add_parser("test", help="Start the game once and use the weapons and their parts")
    tester.add_argument("weapons", nargs="*", help="defName of each weapon. Default: all weapons in the tables")
    for command in (checker, tester):
        command.add_argument("--package", type=Path, required=True, help="ZIP or folder with a build of this patch")
        command.add_argument("--table", type=Path, action="append", default=[],
                             help="Also add the weapons of this table, which is not part of the package. Repeatable")
    for command in commands.choices.values():
        command.add_argument("--timeout", type=int, default=300, help="Seconds until a game run is stopped. Default: 300")
        mods.add_arguments(command)
    args = parser.parse_args()
    setup = mods.load(commands.choices[args.command], args)
    passed = True
    try:
        refuse_if_running()
        if args.command == "export":
            # A failed run must not leave an older export that looks like the new one.
            args.output.unlink(missing_ok=True)
            export(setup, list(dict.fromkeys(args.weapons)), args.output, args.timeout, args.with_patch)
        elif args.command == "test":
            passed = test(setup, args.package, args.table, list(dict.fromkeys(args.weapons)), args.timeout)
        else:
            passed = check(setup, args.package, args.table, args.timeout)
    except GameError as error:
        sys.exit(f"Failed: {error}")
    except (OSError, ValueError) as error:
        print(f"Wrong input: {error}", file=sys.stderr)
        sys.exit(2)
    sys.exit(not passed)


if __name__ == "__main__":
    main()
