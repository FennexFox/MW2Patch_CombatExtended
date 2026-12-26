"""Check a packaged mod ZIP against the installed mods without starting RimWorld.

Applies this fork's weapon patches to the installed definitions in every combination of
the optional add-ons, and checks that part recoil factors keep their upstream values. Other
upstream patches, XML inheritance and C# behavior are not covered.
"""

import argparse
import hashlib
import re
import sys
from copy import deepcopy
from itertools import combinations
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from package_mod import DLL, FOLDERS, ROOT, UPSTREAM_SHA256


CORE_PATCHES = "Common/Patches/Weapons/CECore/"
MOUNT = "ModularWeapons2.ModularPartsMountDef"
PART = "ModularWeapons2.ModularPartsDef"
PRESET = "ModularWeapons2.GunsmithPresetDef"
MODULAR = "ModularWeapons2.CompProperties_ModularWeapon"
BIPOD = "CombatExtended.CompProperties_BipodComp"
UNDERBARREL = "CombatExtended.CompProperties_UnderBarrel"
# CE components needed by the parts that each underbarrel mount accepts.
MOUNT_COMPS = {"MountUnderbarrel_Mid": {BIPOD}, "MountUnderbarrel_Long": {BIPOD, UNDERBARREL},
               "MountUnderbarrel_AK": {BIPOD, UNDERBARREL}}
# MW2 parts that the upstream patch turns into CE launchers.
LAUNCHERS = {"Underbarrel_UBGL_Frag"}
# New mounts that must accept exactly the parts of another mount plus the listed ones.
MOUNT_PARTS = {"MountUnderbarrel_AK": ("MountUnderbarrel_Mid", {"Underbarrel_GP25"})}
# CE ignores this factor when a weapon has a Recoil stat, so the package must rename it to Recoil.
IGNORED_RECOIL = "CE_RangedWeapon_RecoilMultiplier"
# Core definitions that this fork refers to.
CORE_DEFS = {"Gun_AssaultRifle", "VisitorGift"}
# Fixed variants that a retirement patch may take out of generation, and the rifles that replace them.
RETIRED = {"CE_Gun_M16A4GL": "Gun_AssaultRifle", "CE_Gun_AKMGL": "CE_Gun_AKM"}
# Disposable launchers, which stack in CE. Only these may change stackLimit, and only to 1.
SINGLE_ITEMS = {"CE_DisposableRocketLauncher", "CE_ATFour"}
STACK_COMP = "MW2Patch_CombatExtended.CompM72StackCompatibility"
# Weapons whose second CE barrel is a second magazine for the main barrel. Only these get the marker.
SHARED_BARRELS = {"CE_Gun_KSG"}
SHARED_BARREL = "MW2Patch_CombatExtended.SharedBarrelExtension"


def package_id(mod):
    return ET.parse(mod / "About/About.xml").findtext("packageId").strip().lower()


def load_folders(root):
    """Return (folder, required package IDs) pairs for RimWorld 1.7."""
    return [((node.text or "").strip().strip("/"),
             {name.strip().lower() for name in node.get("IfModActive", "").split(",") if name.strip()})
            for node in root.find("v1.7")]


def content_dirs(mod):
    path = next((p for p in mod.iterdir() if p.name.lower() == "loadfolders.xml"), None)
    if path is None:
        return [mod]
    return [mod / folder for folder, needs in load_folders(ET.parse(path).getroot()) if not needs]


def read_defs(mod):
    for folder in content_dirs(mod):
        for path in sorted((folder / "Defs").rglob("*.xml")):
            yield from ET.parse(path).getroot()


def canonical(node):
    return None if node is None else ET.canonicalize(ET.tostring(node, encoding="unicode"), strip_text=True)


def find(defs, xpath):
    if not xpath.startswith("/Defs/"):
        raise ValueError(f"unsupported xpath {xpath}")
    return defs.findall(xpath.removeprefix("/Defs/"))


def loaded_files(names, folders):
    """Return the packaged files that RimWorld loads from these folders, in its order, and those it skips.

    It reads the last folder in loadFolders.xml first, and skips a file whose path inside its
    folder it has already read from another one.
    """
    loaded, skipped = {}, []
    for folder in reversed(folders):
        inside = [name.removeprefix(folder + "/") for name in names if name.startswith(folder + "/")]
        for path in sorted(inside, key=patch_order):
            if path.lower() in loaded:
                skipped.append((f"{folder}/{path}", loaded[path.lower()]))
            else:
                loaded[path.lower()] = f"{folder}/{path}"
    return list(loaded.values()), skipped


def patch_targets(archive, name):
    """Return the weapons that a patch file names."""
    return set(re.findall(r'/Defs/ThingDef\[defName="([^"]+)"\]', archive.read(name).decode("utf-8")))


def apply(defs, operation):
    kind = operation.get("Class")
    if kind == "PatchOperationSequence":
        for child in operation.find("operations"):
            apply(defs, child)
        return
    xpath = operation.findtext("xpath")
    if kind == "PatchOperationConditional":
        branch = operation.find("match" if find(defs, xpath) else "nomatch")
        if branch is not None:
            apply(defs, branch)
        return
    targets = find(defs, xpath)
    if kind == "PatchOperationSetName" and targets:
        for target in targets:
            target.tag = operation.findtext("name")
        return
    if len(targets) != 1:
        raise ValueError(f"{len(targets)} matches for {xpath}")
    target, values = targets[0], [deepcopy(node) for node in operation.find("value")]
    if kind == "PatchOperationAdd":
        target.extend(values)
    elif kind == "PatchOperationAddModExtension":
        extensions = target.find("modExtensions")
        if extensions is None:
            extensions = ET.SubElement(target, "modExtensions")
        extensions.extend(values)
    elif kind == "PatchOperationReplace":
        parent = next(node for node in defs.iter() if target in list(node))
        index = list(parent).index(target)
        parent[index:index + 1] = values
    else:
        raise ValueError(f"unsupported operation {kind}")


def patch_order(name):
    """Sort patch files as RimWorld does: shallow folders first, then by name."""
    return name.count("/"), name.lower().split("/")


def check_recoil(part):
    """Yield a problem if a launcher part does not reduce the recoil that CE fires with."""
    factors = part.find("effects/statFactors")
    recoil = None if factors is None else factors.findtext("Recoil")
    if recoil is None or factors.find(IGNORED_RECOIL) is not None:
        yield f"{part.findtext('defName')} does not change the Recoil stat that CE fires with"
        return
    try:
        reduces = -1 < float(recoil) < 0
    except ValueError:
        reduces = False
    if not reduces:
        yield f"{part.findtext('defName')} has a Recoil factor of {recoil}, which does not reduce recoil"


def apply_part_patches(defs, archive):
    """Apply an archive's part patches and yield (file, operation, error) for each one that fails."""
    names = [name for name in archive.namelist()
             if name.startswith("Common/Patches/Parts/") and name.endswith(".xml")]
    for name in sorted(names, key=patch_order):
        for operation in ET.fromstring(archive.read(name)):
            try:
                apply(defs, operation)
            except (AttributeError, StopIteration, TypeError, ValueError) as error:
                yield name, operation, error


def recoil_factors(defs, tag):
    """Return {part: [values]} for the parts that set a stat factor."""
    return {part.findtext("defName"): [node.text for node in nodes] for part in defs
            if (nodes := part.findall(f"effects/statFactors/{tag}"))}


def check_part_patches(defs, archive, upstream):
    """Yield problems with this fork's changes to parts that the upstream patch also changes."""
    original = deepcopy(defs)
    # The upstream patches use operations that this script does not model. None may set recoil.
    for name, operation, error in apply_part_patches(original, upstream):
        if any(node.tag == IGNORED_RECOIL for node in operation.iter()):
            yield f"upstream {name}: {error}"
    own = set(archive.namelist()) - set(upstream.namelist())
    for name in sorted(own):
        if "/Defs/" in name and name.endswith(".xml"):
            defs.extend(node for node in ET.fromstring(archive.read(name)) if node.tag == PART)
    added = {node.findtext("defName") for node in defs} - {node.findtext("defName") for node in original}
    for name, _, error in apply_part_patches(defs, archive):
        if name in own:
            yield f"{name}: {error}"
    for name in recoil_factors(defs, IGNORED_RECOIL):
        yield f"{name} still uses {IGNORED_RECOIL}, which CE ignores"
    before, after = recoil_factors(original, IGNORED_RECOIL), recoil_factors(defs, "Recoil")
    if not before:
        yield "no upstream part changes recoil"
    for name in sorted(before.keys() | after.keys() - added):
        if before.get(name) != after.get(name):
            yield f"{name} has Recoil factor {after.get(name)}, but upstream sets {before.get(name)}"
    for name in sorted(LAUNCHERS):
        part = defs.find(f"{PART}[defName='{name}']")
        if part is None:
            yield f"{name} is missing from MW2"
        else:
            yield from check_recoil(part)


def active_nodes(root, active):
    """Return the definitions in a file whose MayRequire mods are all active."""
    return [node for node in root
            if {name.strip().lower() for name in node.get("MayRequire", "").split(",") if name.strip()} <= active]


def accepted_parts(nodes):
    """Return the names of the parts that each mount accepts."""
    mounts = {node.findtext("defName"): node for node in nodes if node.tag == MOUNT}
    parts = {}
    for node in nodes:
        if node.tag == PART:
            parts.setdefault(node.findtext("attachedTo"), set()).add(node.findtext("defName"))

    def collect(mount, seen=()):
        if mount not in mounts or mount in seen:
            yield f"unknown or circular mount {mount}"
            return
        yield from parts.get(mount, set())
        for child in mounts[mount].findall("canAdaptAs/li/mountDef"):
            yield from collect(child.text, (*seen, mount))
    return {mount: set(collect(mount)) for mount in mounts}


def weapon_mounts(weapon, node, patches):
    """Return a weapon's mounts from its own definition and the packaged upstream patches."""
    mounts = {mount.text for mount in node.iterfind(".//partsMounts/li/mountDef")}
    for patch in patches:
        for operation in patch.iter():
            if f'defName="{weapon}"' in operation.findtext("xpath", ""):
                mounts |= {mount.text for mount in operation.iterfind("value//partsMounts/li/mountDef")}
    return mounts


def check_presets(presets, weapons, parts, patches):
    """Yield problems with the NPC presets."""
    for preset in presets:
        name, weapon = preset.findtext("defName"), preset.findtext("weapon")
        if weapon not in weapons:
            yield f"{name} uses missing weapon {weapon}"
            continue
        mounts = weapon_mounts(weapon, weapons[weapon], patches)
        for entry in preset.findall("requiredParts/li") + preset.findall("optionalParts/li"):
            part, mount = entry.findtext("partsDef"), entry.findtext("attachMountDef")
            if mount not in mounts:
                yield f"{name}: {weapon} has no mount {mount}"
            elif part not in parts.get(mount, set()):
                yield f"{name}: {mount} does not accept {part}"


def check_retirement(name, before, after, weapons, presets, launchers, gifts):
    """Yield problems with a fixed variant whose retirement patch is loaded."""
    base = RETIRED[name]
    retired = canonical(before) != canonical(after)
    if retired != (base in weapons):
        yield f"{name} is {'retired' if retired else 'still generated'} although {base} is {'' if base in weapons else 'not '}loaded"
    if not retired:
        return
    if not any(preset.findtext("weapon") == base and part.text in launchers
               for preset in presets for part in preset.iterfind("requiredParts/li/partsDef")):
        yield f"{name} is retired but no preset gives {base} a launcher"
    changed = {"recipeMaker", "weaponTags", "thingSetMakerTags", "relicChance", "tradeability"}
    for tag in sorted({node.tag for node in (*before, *after)} - changed):
        if canonical(before.find(tag)) != canonical(after.find(tag)):
            yield f"{name} retirement changes {tag}"
    for tag in ("recipeMaker", "weaponTags", "thingSetMakerTags"):
        nodes = after.findall(tag)
        if len(nodes) != 1 or len(nodes[0]) or nodes[0].get("Inherit") != "False":
            yield f"{name} still has {tag}"
    if after.find("recipeMaker").get("IsNull") != "True":
        yield f"{name} still has a recipe"
    if [node.text for node in after.findall("tradeability")] != ["Sellable"]:
        yield f"{name} can be stocked by traders or cannot be sold"
    if [node.text for node in after.findall("relicChance")] != ["0"]:
        yield f"{name} can still be a relic"
    if name not in gifts:
        yield f"{name} can still be a visitor gift"


def check_part_mounts(defs, native):
    """Yield problems after the MW2 part patches, including parts a mount stopped accepting."""
    before, after = accepted_parts(native), accepted_parts(defs)
    for mount, parts in before.items():
        if after.get(mount) != parts:
            yield f"{mount} no longer accepts the same parts"
    for mount in after.keys() - before.keys():
        if not after[mount] or any(part.startswith("unknown") for part in after[mount]):
            yield f"{mount} accepts no parts or uses an unknown mount"
        if mount in MOUNT_PARTS:
            like, extra = MOUNT_PARTS[mount]
            if after[mount] != after[like] | extra:
                yield f"{mount} does not accept exactly {like}'s parts and {', '.join(sorted(extra))}"
    # A patch that is applied twice leaves two copies of a field.
    for node in defs:
        tags = [child.tag for child in node]
        for tag in sorted({tag for tag in tags if tags.count(tag) > 1}):
            yield f"{node.findtext('defName')} has more than one {tag}"
    # A part on an unlisted mount would silently never be offered.
    known = {node.findtext("defName") for node in native}
    for node in defs:
        if node.tag == PART and node.findtext("defName") not in known and node.findtext("attachedTo") not in after:
            yield f"{node.findtext('defName')} attaches to an unknown mount"


def draw_size(node):
    values = [float(v) for v in node.findtext("graphicData/drawSize", "1").strip("()").split(",")]
    return values[0], values[-1]


def check_weapon(before, after, mounts, has_texture):
    """Yield every problem with one patched weapon."""
    name = before.findtext("defName")
    single = name in SINGLE_ITEMS
    allowed = {"graphicData", "comps", "modExtensions"} | ({"stackLimit"} if single else set())
    for tag in sorted({node.tag for node in (*before, *after)} - allowed):
        if canonical(before.find(tag)) != canonical(after.find(tag)):
            yield f"changes {tag}"
    old, new = (node.findall("modExtensions/li") for node in (before, after))
    markers = [e for e in new if e.get("Class") == SHARED_BARREL]
    if [canonical(e) for e in old] != [canonical(e) for e in new if e not in markers]:
        yield "changes a native mod extension"
    if len(markers) != (name in SHARED_BARRELS):
        yield f"has {len(markers)} shared barrel markers instead of {int(name in SHARED_BARRELS)}"
    old, new = (node.findall("comps/li") for node in (before, after))
    if [canonical(c) for c in old] != [canonical(c) for c in new[:len(old)]]:
        yield "changes a native component"
    if single and [node.text for node in after.findall("stackLimit")] != ["1"]:
        yield f"has stack limit {after.findtext('stackLimit')}, but each modular weapon needs its own item"
    stack_comps = sum(c.findtext("compClass") == STACK_COMP for c in new)
    if stack_comps != single:
        yield f"has {stack_comps} components that split old stacks instead of {int(single)}"
    if after.findtext("graphicData/graphicClass") != "ModularWeapons2.Graphic_UniqueByComp":
        yield "does not use the MW2 graphic class"
    if any(abs(a - 2 * b) > 0.001 for a, b in zip(draw_size(after), draw_size(before))):
        yield f"drawSize {draw_size(after)[0]:g} is not twice the native {draw_size(before)[0]:g}"
    modular = [c for c in new if c.get("Class") == MODULAR]
    if len(modular) != 1:
        yield f"has {len(modular)} MW2 components"
        return
    texture = before.findtext("graphicData/texPath")
    if not modular[0].findtext("baseGraphicData/texPath") == after.findtext("graphicData/texPath") == texture:
        yield f"does not keep the native texture {texture}"
    used = [node.findtext("mountDef") for node in modular[0].findall("partsMounts/li")]
    if not used:
        yield "has no part slots"
    for mount in used:
        if mount not in mounts:
            yield f"uses unknown mount {mount}"
        if used.count(mount) > 1:
            yield f"repeats mount {mount}"
    # A sprite drawn at an angle is turned back by equippedAngleOffset in the hand.
    angle = -float(before.findtext("equippedAngleOffset", "0"))
    for node in modular[0].findall("partsMounts/li"):
        if float(node.findtext("rotation", "0")) != angle:
            yield f"rotates {node.findtext('mountDef')} by {node.findtext('rotation', '0')} instead of {angle + 0.0:g}"
    needed = set().union(*(MOUNT_COMPS.get(mount, set()) for mount in used))
    added = [c.get("Class") for c in new[len(old):] if c.get("Class") in (BIPOD, UNDERBARREL)]
    if sorted(added) != sorted(needed):
        yield f"adds components {sorted(added)} but its mounts need {sorted(needed)}"
    if any(c.findtext("catDef") != "MW2CE_noBipod" for c in new[len(old):] if c.get("Class") == BIPOD):
        yield "adds a bipod that works without a part"
    # CE gives every weapon with a Bipod_ tag its own bipod component at startup.
    native = {c.get("Class") for c in old}
    if any((tag.text or "").startswith("Bipod_") for tag in before.findall("weaponTags/li")):
        native.add(BIPOD)
    for name in sorted(native & set(added)):
        yield f"adds a second {name.rsplit('_', 1)[-1]}"
    for node in modular[0].iter("texPath"):
        if not has_texture(node.text):
            yield f"uses missing texture {node.text}"


def check_archive(archive, assembly, upstream):
    """Yield problems with the ZIP itself."""
    names = archive.namelist()
    if bad := archive.testzip():
        yield f"corrupt entry {bad}"
    if len(names) != len(set(names)):
        yield "duplicate entries"
    if [n for n in names if n.lower().endswith(".dll")] != [DLL]:
        yield f"expected {DLL} to be the only DLL"
    elif archive.read(DLL) != assembly.read_bytes():
        yield "the packaged DLL differs from the build"
    for name in names:
        if name.endswith(".xml"):
            try:
                ET.fromstring(archive.read(name))
            except ET.ParseError as error:
                yield f"{name}: {error}"
    sources = {p: ROOT / "packaging" / p for p in ("About/About.xml", "loadFolders.xml")}
    sources["LICENCE"] = ROOT / "LICENCE"
    for folder in FOLDERS:
        sources |= {p.relative_to(ROOT).as_posix(): p
                    for pattern in ("*.xml", "*.png") for p in (ROOT / folder).rglob(pattern)}
    for name, path in sources.items():
        if name not in names or archive.read(name) != path.read_bytes():
            yield f"{name} is missing or differs from the repository"
    for name in names:
        if name.startswith((CORE_PATCHES, *(f"{folder}/" for folder in FOLDERS if folder != "Common"))) and name not in sources:
            yield f"{name} is not in the repository"
    for name in upstream.namelist():
        if name.endswith("/") or name == DLL or name in sources:
            continue
        if name not in names or archive.read(name) != upstream.read(name):
            yield f"{name} is missing or differs from the upstream release"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("package", type=Path, help="ZIP written by package_mod.py")
    parser.add_argument("--upstream", type=Path, required=True, help="Original MW2_CE.zip from Alpha0.3.3")
    parser.add_argument("--assembly", type=Path, help="Built integration DLL",
                        default=ROOT / "MW2Patch_CombatExtended/bin/Release/net10.0/MW2Patch_CombatExtended.dll")
    parser.add_argument("--core", type=Path, required=True, help="RimWorld Data/Core directory")
    parser.add_argument("--mw2", type=Path, required=True, help="ModularWeapons 2 mod directory")
    parser.add_argument("--ce", type=Path, required=True, help="Combat Extended mod directory")
    parser.add_argument("--attachments", type=Path, required=True, help="CE Attachments mod directory")
    parser.add_argument("--guns", type=Path, required=True, help="CE Guns mod directory")
    parser.add_argument("--armory", type=Path, required=True, help="CE Armory mod directory")
    args = parser.parse_args()
    if hashlib.sha256(args.upstream.read_bytes()).hexdigest() != UPSTREAM_SHA256:
        parser.error("Expected the original Alpha0.3.3 release archive.")
    addons = [args.attachments, args.guns, args.armory]
    ids = {mod: package_id(mod) for mod in (args.mw2, args.ce, *addons)}
    defs = {mod: list(read_defs(mod)) for mod in ids}
    core = [node for node in read_defs(args.core) if node.findtext("defName") in CORE_DEFS]
    problems = []
    with ZipFile(args.package) as archive:
        with ZipFile(args.upstream) as upstream:
            problems += check_archive(archive, args.assembly, upstream)
            shared = ET.Element("Defs")
            shared.extend(deepcopy(node) for node in defs[args.mw2] if node.tag == PART)
            problems += check_part_patches(shared, archive, upstream)
            print(f"{len(recoil_factors(shared, 'Recoil'))} parts change recoil")
        names = set(archive.namelist())
        folders = load_folders(ET.fromstring(archive.read("loadFolders.xml")))
        upstream_patches = [ET.fromstring(archive.read(name)) for name in sorted(names)
                            if name.startswith("Common/Patches/") and name.endswith(".xml")]
        load_after = {node.text.strip().lower() for node in ET.fromstring(archive.read("About/About.xml")).findall("loadAfter/li")}
        problems += [f"About.xml does not load after {i}" for i in ids.values() if i not in load_after]
        for folder, needs in folders:
            if not any(name.startswith(folder + "/") for name in names):
                problems.append(f"loadFolders.xml names missing folder {folder}")
            problems += [f"loadFolders.xml names unknown mod {i}" for i in needs - set(ids.values())]
        listed = [folder for folder, _ in folders]
        problems += [f"loadFolders.xml lists {folder} twice" for folder in sorted(set(listed)) if listed.count(folder) > 1]
        problems += [f"loadFolders.xml never loads {folder}"
                     for folder in sorted({name.split("/")[0] for name in names if "/" in name} - {"About", *listed})]
        for count in range(len(addons) + 1):
            for chosen in combinations(addons, count):
                mods = [args.mw2, args.ce, *chosen]
                active = {ids[mod] for mod in mods}
                label = "CE" + "".join(" + " + ids[mod].rsplit(".", 1)[-1] for mod in chosen)
                loaded = [folder for folder, needs in folders if not needs or needs & active]
                present, skipped = loaded_files(names, loaded)
                problems += [f"{label}: {name} is hidden by {other}" for name, other in skipped]
                files = [name for name in present if name.endswith(".xml")
                         and (name.startswith(CORE_PATCHES) or not name.startswith("Common/"))]
                patches = [name for name in files if "/Patches/Weapons/" in name]
                part_patches = [name for name in files if "/Patches/Parts/" in name]
                part_native = [node for node in defs[args.mw2] if node.tag in (MOUNT, PART)]
                part_defs = ET.Element("Defs")
                part_defs.extend(deepcopy(node) for node in part_native)
                texture_dirs = [folder / "Textures" for mod in mods for folder in content_dirs(mod)]

                def has_texture(path):
                    return (any((folder / f"{path}.png").is_file() for folder in texture_dirs)
                            or any(f"{folder}/Textures/{path}.png" in names for folder in loaded))

                # Only weapon definitions are patched, so leave the rest out of the search.
                targets = ET.Element("Defs")
                targets.extend(deepcopy(node) for mod in mods[1:] for node in defs[mod]
                               if node.tag == "ThingDef" and node.find("defName") is not None)
                targets.extend(deepcopy(core))
                native = {node.findtext("defName"): deepcopy(node) for node in targets}
                # A weapon in this configuration must not have its patch in a folder that is not loaded.
                problems += [f"{label}: {name} is not loaded although {weapon} is" for name in sorted(names - set(present))
                             if "/Patches/Weapons/" in name for weapon in sorted(patch_targets(archive, name) & native.keys())]
                defined = {(node.tag, node.findtext("defName")): "an installed mod" for mod in mods for node in defs[mod]}
                presets = []
                for name in files:
                    try:
                        if "/Defs/" in name:
                            for node in active_nodes(ET.fromstring(archive.read(name)), active):
                                (presets if node.tag == PRESET else part_defs).append(node)
                                key = node.tag, node.findtext("defName")
                                if key[1] and key in defined:
                                    problems.append(f"{label}: {key[1]} in {name} is also defined in {defined[key]}")
                                defined[key] = name
                    except ET.ParseError as error:
                        problems.append(f"{label}: {name}: {error}")
                for name in part_patches + patches:
                    try:
                        for operation in ET.fromstring(archive.read(name)):
                            apply(part_defs if name in part_patches else targets, operation)
                    except (ValueError, ET.ParseError) as error:
                        problems.append(f"{label}: {name}: {error}")
                problems += [f"{label}: {p}" for p in check_part_mounts(part_defs, part_native)]
                own = [node for node in part_defs if node.findtext("defName") not in
                       {native_node.findtext("defName") for native_node in part_native}]
                problems += [f"{label}: {node.findtext('defName')} uses missing texture {path.text}"
                             for node in own for path in node.iter("texPath") if not has_texture(path.text)]
                problems += [f"{label}: {p}" for node in own
                             if node.tag == PART and node.find("modExtensions/li/underBarrelProps") is not None
                             for p in check_recoil(node)]
                mounts = {node.findtext("defName") for node in part_defs if node.tag == MOUNT}
                patched = [node for node in targets if canonical(node) != canonical(native[node.findtext("defName")])]
                if len(patched) != len(patches):
                    problems.append(f"{label}: {len(patches)} patches changed {len(patched)} weapons")
                for node in patched:
                    weapon = node.findtext("defName")
                    problems += [f"{label}: {weapon} {p}"
                                 for p in check_weapon(native[weapon], node, mounts, has_texture)]
                weapons = {node.findtext("defName"): node for node in targets if node.tag == "ThingDef"}
                problems += [f"{label}: {p}" for p in
                             check_presets(presets, weapons, accepted_parts(part_defs), upstream_patches)]
                launchers = {node.findtext("defName") for node in part_defs if node.tag == PART
                             and node.find("modExtensions/li/underBarrelProps") is not None} | LAUNCHERS
                retired = []
                for name in (name for name in files if "/Patches/Retirement/" in name):
                    variant = Path(name).stem
                    if variant not in RETIRED or variant not in weapons:
                        problems.append(f"{label}: {name} does not name a loaded fixed variant")
                        continue
                    before = deepcopy(weapons[variant])
                    try:
                        for operation in ET.fromstring(archive.read(name)):
                            apply(targets, operation)
                    except (ValueError, ET.ParseError) as error:
                        problems.append(f"{label}: {name}: {error}")
                    gifts = {node.text for node in
                             targets.iterfind("ThingSetMakerDef[defName='VisitorGift']//filter/disallowedThingDefs/li")}
                    problems += [f"{label}: {p}" for p in
                                 check_retirement(variant, before, weapons[variant], weapons, presets, launchers, gifts)]
                    if canonical(before) != canonical(weapons[variant]):
                        retired.append(variant)
                print(f"{label}: {len(patched)} weapons patched, {len(presets)} NPC presets, "
                      f"retired: {', '.join(retired) or 'none'}")
    for problem in problems:
        print("Problem: " + problem)
    if problems:
        sys.exit(1)
    print("All static checks passed.")


if __name__ == "__main__":
    main()
