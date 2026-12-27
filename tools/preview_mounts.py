"""Draw a source-sprite contact sheet for every supported CE weapon. Requires Pillow."""

import argparse
import math
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image, ImageChops, ImageDraw, ImageFilter

from check_package import MOUNT, PART, apply, load_folders
from mods import add_arguments, content_dirs, load
from package_mod import FOLDERS, ROOT, WEAPON_FOLDERS


CELL = (450, 224)
# A weapon drawn at an angle needs room for the whole square sprite.
ROTATED_CELL = (450, 274)
QUAD = 250
# The upstream patch removes these MW2 parts when CE is loaded.
REMOVED = {"Underbarrel_UBGL_Smoke", "Underbarrel_UBGL_EMP", "Underbarrel_UHcB",
           "Underbarrel_UBShotgun_Mini", "Underbarrel_UBGLOdyssey"}


def vector(node, tag, default):
    values = node.findtext(tag, default).strip("()").split(",")
    return float(values[0]), float(values[-1])


def rotate(x, y, clockwise):
    a = math.radians(clockwise)
    return x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)


def adapter_paths(node, mounts, ancestors=()):
    mount = node.findtext("mountDef")
    path = (*ancestors, node)
    yield mount, path
    if node.findtext("allowMoreAdapter", "true").lower() == "true":
        for child in mounts[mount].findall("canAdaptAs/li"):
            yield from adapter_paths(child, mounts, path)


def part_layers(path, part):
    # MW2 places the part using the total rotation. Each adapter graphic uses
    # the cumulative transform of its parents. Descendant adapters draw first.
    final_angle = sum(float(n.findtext("rotation", "0")) for n in path)
    ax = ay = px = py = angle = 0.0
    sx = sy = 1.0
    adapters = []
    order = int(path[0].findtext("layerOrder", "0"))
    for depth, node in enumerate(path):
        x, y = vector(node, "offset", "0,0")
        dx, dy = rotate(x, y, angle)
        ax, ay = ax + dx, ay + dy
        dx, dy = rotate(x, y, final_angle if depth else 0.0)
        px, py = px + dx, py + dy
        width, height = vector(node, "scale", "1,1")
        sx, sy = sx * width, sy * height
        angle += float(node.findtext("rotation", "0"))
        texture = node.findtext("adapterGraphic/texPath")
        if texture:
            adapters.append((order, texture, ax, ay, sx, sy, angle))
    return [*reversed(adapters), (order, part.findtext("graphicData/texPath"),
                                  px, py, sx, sy, final_angle)]


def variants(component, mounts, parts):
    yield "Original", []
    for mount in component.findall("partsMounts/li"):
        paths = dict(adapter_paths(mount, mounts))
        for part, attached_to in parts:
            path = paths.get(attached_to)
            if path:
                yield part.findtext("defName"), part_layers(path, part)


def all_layers_touch(masks):
    """Check for a path of opaque pixels from each layer to the weapon."""
    joined = masks[0]
    remaining = masks[1:]
    while remaining:
        nearby = joined.filter(ImageFilter.MaxFilter(3))
        touching = [m for m in remaining if ImageChops.multiply(m, nearby).getbbox()]
        if not touching:
            return False
        remaining = [m for m in remaining if all(m is not other for other in touching)]
        for mask in touching:
            joined = ImageChops.lighter(joined, mask)
    return True


def draw_sheet(component, options, texture_dirs, textures):
    rotated = any(node.findtext("rotation") for node in component.findall("partsMounts/li"))
    width, height = cell_size = ROTATED_CELL if rotated else CELL
    sheet = Image.new("RGB", (width * 3, height * math.ceil(len(options) / 3)), "#c5c9c1")
    labels = ImageDraw.Draw(sheet)
    base = (0, component.findtext("baseGraphicData/texPath"), 0, 0, 1, 1, 0)
    detached = []
    for index, (label, layers) in enumerate(options):
        cell = Image.new("RGBA", cell_size)
        masks = []
        for _, name, x, y, sx, sy, angle in sorted([base, *layers], key=lambda layer: layer[0]):
            if name not in textures:
                filename = next((d / (name + ".png") for d in texture_dirs
                                 if (d / (name + ".png")).is_file()), None)
                if filename is None:
                    raise FileNotFoundError(f"Could not resolve texPath {name}")
                with Image.open(filename) as source:
                    textures[name] = source.convert("RGBA")
            size = round(QUAD * abs(sx)), round(QUAD * abs(sy))
            sprite = textures[name].resize(size, Image.Resampling.LANCZOS)
            if sx < 0:
                sprite = sprite.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            if sy < 0:
                sprite = sprite.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
            if angle:
                sprite = sprite.rotate(-angle, Image.Resampling.BICUBIC, expand=True)
            left = round(width / 2 + QUAD * x - sprite.width / 2)
            top = round(height / 2 - QUAD * y - sprite.height / 2)
            cell.alpha_composite(sprite, (left, top))
            mask = Image.new("L", cell_size)
            mask.paste(sprite.getchannel("A").point(lambda a: 255 if a >= 128 else 0), (left, top))
            masks.append(mask)
        origin = (index % 3 * width, index // 3 * height)
        sheet.paste(cell, origin, cell)
        labels.text((origin[0] + 8, origin[1] + 5), label, fill="#20231e")
        if not all_layers_touch(masks):
            detached.append(label)
    return sheet, detached


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    add_arguments(parser)
    parser.add_argument("--patch-root", type=Path, default=ROOT)
    parser.add_argument("--patches", type=Path, help="Draw only the patches in this folder, for weapons outside the package")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    setup = load(parser, args)
    active = setup.active
    loaded = [folder for folder, needs in load_folders(ET.parse(ROOT / "packaging/loadFolders.xml").getroot())
              if not needs or needs & active]
    common = setup.role("mw2") / "Common"
    defs = ET.Element("Defs")
    # Common holds the upstream patches, which are not in this repository.
    addon_folders = [args.patch_root / folder for folder in FOLDERS if folder != "Common" and folder in loaded]
    for folder in (common / "Defs" / "CommonParts", *(folder / "Defs" for folder in addon_folders)):
        for filename in sorted(folder.rglob("*.xml")):
            defs.extend(node for node in ET.parse(filename).getroot() if node.tag in (MOUNT, PART))
    for folder in addon_folders:
        for filename in sorted((folder / "Patches/Parts").glob("*.xml")):
            for operation in ET.parse(filename).getroot():
                apply(defs, operation)
    mounts = {node.findtext("defName"): node for node in defs if node.tag == MOUNT}
    definitions = [node for node in defs if node.tag == PART]
    named = {d.attrib["Name"]: d for d in definitions if "Name" in d.attrib}
    parts = []
    for node in definitions:
        if node.get("Abstract", "").lower() == "true" or not node.findtext("graphicData/texPath"):
            continue
        if node.findtext("defName") in REMOVED:
            continue
        parent = node
        while parent is not None and not parent.findtext("attachedTo"):
            parent = named.get(parent.get("ParentName"))
        if parent is not None:
            parts.append((node, parent.findtext("attachedTo")))
    textures = {}
    # The game takes a texture from the last mod in the load order that has it, and this patch loads last.
    texture_dirs = [p / "Textures" for p in reversed([
        *(folder for mod in setup.mods.values() for folder in content_dirs(mod, active)), *addon_folders])]
    args.output.mkdir(parents=True, exist_ok=True)
    folders = []
    for folder in () if args.patches else WEAPON_FOLDERS:
        if folder.split("/")[0] in loaded:
            folders.append(args.patch_root / folder)
        else:
            print(f"Skipped {folder}: the mod that it patches is not listed.")
    for folder in [args.patches] if args.patches else folders:
        for filename in sorted(folder.glob("*.xml")):
            component = ET.parse(filename).find(".//li[@Class='ModularWeapons2.CompProperties_ModularWeapon']")
            options = list(variants(component, mounts, parts))
            sheet, detached = draw_sheet(component, options, texture_dirs, textures)
            sheet.save(args.output / (filename.stem + ".png"))
            print(f"{filename.stem}: {len(options) - 1} mounted variants")
            if detached:
                print("  Inspect disconnected layers: " + ", ".join(detached))


if __name__ == "__main__":
    main()
