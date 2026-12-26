"""Assemble the RimWorld 1.7 mod from the upstream assets, the rebuilt DLL and this fork's patches."""

import argparse
import hashlib
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZIP_DEFLATED, ZipFile


ROOT = Path(__file__).resolve().parents[1]
UPSTREAM_SHA256 = "21926b847cfa3929c843c538b846e504e2a82a7e38c1e3219ffba7de4c33001f"
DLL = "Common/Assemblies/MW2Patch_CombatExtended.dll"
# This repository's content folders. packaging/loadFolders.xml sets when the game loads each one.
FOLDERS = ("Common", "CEAttachments", "CEAttachmentsOrArmory", "CEGuns", "CEGunsOrArmory", "CEArmory")
# Folders with weapon patches.
WEAPON_FOLDERS = ("Common/Patches/Weapons/CECore", "CEAttachments/Patches/Weapons", "CEGuns/Patches/Weapons",
                  "CEArmory/Patches/Weapons")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("upstream", type=Path, help="Original MW2_CE.zip from Alpha0.3.3")
    parser.add_argument("assembly", type=Path, help="Integration DLL built for RimWorld 1.7 (net10.0)")
    parser.add_argument("output", type=Path, help="Destination mod ZIP")
    args = parser.parse_args()
    if hashlib.sha256(args.upstream.read_bytes()).hexdigest() != UPSTREAM_SHA256:
        parser.error("Expected the original Alpha0.3.3 release archive.")
    if args.output.resolve() in (args.upstream.resolve(), args.assembly.resolve()):
        parser.error("The output must be distinct from the input files.")
    with ZipFile(args.upstream) as upstream:
        files = {name: upstream.read(name) for name in upstream.namelist() if not name.endswith("/")}
    assembly = args.assembly.read_bytes()
    if b".NETCoreApp,Version=v10.0" not in assembly or b"MW2Patch_CombatExtended" not in assembly:
        parser.error(f"Expected a rebuilt RimWorld 1.7 integration assembly at {args.assembly}.")
    files[DLL] = assembly
    for name in ("About/About.xml", "loadFolders.xml"):
        files[name] = (ROOT / "packaging" / name).read_bytes()
    for folder in FOLDERS:
        for pattern in ("*.xml", "*.png"):
            for path in (ROOT / folder).rglob(pattern):
                files[path.relative_to(ROOT).as_posix()] = path.read_bytes()
    files["LICENCE"] = (ROOT / "LICENCE").read_bytes()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=args.output.parent) as directory:
        archive = Path(directory) / "mod.zip"
        with ZipFile(archive, "w", ZIP_DEFLATED) as output:
            for name, content in sorted(files.items()):
                output.writestr(name, content)
        archive.replace(args.output)


if __name__ == "__main__":
    main()
