"""Find the game and the installed mods from tools/local.toml or command-line options."""

import tomllib
from pathlib import Path
from xml.etree import ElementTree as ET

from package_mod import ROOT


SETTINGS = Path(__file__).with_name("local.toml")
VERSION = (1, 7)
CORE = "ludeon.rimworld"
HARMONY = "brrainz.harmony"
# Mods that the tools look up by option name, with their package IDs.
ROLES = {"mw2": "kaitorisenkou.modularweapons2", "ce": "ceteam.combatextended",
         "attachments": "ceteam.combatextendedattachments", "guns": "ceteam.combatextendedguns",
         "armory": "ceteam.combatextendedarmory"}
ADDONS = ("attachments", "guns", "armory")
TITLES = {"mw2": "ModularWeapons 2", "ce": "Combat Extended", "attachments": "CE Attachments",
          "guns": "CE Guns", "armory": "CE Armory"}
SETTINGS_KEYS = {"game", "upstream", "expansions", "mod_root", "mods"}


def package_id(mod):
    return ET.parse(mod / "About/About.xml").findtext("packageId").strip().lower()


def id_list(node, attribute):
    return {name.strip().lower() for name in node.get(attribute, "").split(",") if name.strip()}


def version(text):
    """Return (major, minor) for a version name such as v1.7, or None."""
    try:
        major, minor = text.lower().removeprefix("v").split(".")[:2]
        return int(major), int(minor)
    except ValueError:
        return None


def newest(names):
    """Return the name of the newest version that the game would fall back to, or None."""
    known = [(version(name), name) for name in names if version(name) and version(name) <= VERSION]
    return max(known)[1] if known else None


def content_dirs(mod, active=frozenset()):
    """Return the folders that the game loads from a mod while the active package IDs are loaded.

    They are in the order of loadFolders.xml. When two folders contain the same file, the game uses the last one.
    """
    path = next((p for p in mod.iterdir() if p.name.lower() == "loadfolders.xml"), None)
    versions = {} if path is None else {node.tag: node for node in ET.parse(path).getroot()}
    name = newest(versions) or ("default" if "default" in versions else None)
    if name is None:
        folder = newest(p.name for p in mod.iterdir() if p.is_dir())
        return [mod, *(mod / f for f in ("Common", folder) if f and (mod / f).is_dir())]
    dirs = []
    for node in versions[name]:
        any_of, all_of, none_of = (id_list(node, a) for a in ("IfModActive", "IfModActiveAll", "IfModNotActive"))
        if (not any_of or any_of & active) and all_of <= active and not none_of & active:
            dirs.append(mod / (node.text or "").strip().strip("/\\"))
    return dirs


class Setup:
    """The game directory, the upstream archive, and the expansions and mods in load order.

    Expansions and mods are {package ID: directory}.
    """

    def __init__(self, game, upstream, expansions, mods):
        self.game, self.upstream, self.expansions, self.mods = game, upstream, expansions, mods

    @property
    def active(self):
        """The package IDs that decide which folders of a mod load."""
        return {CORE} | self.expansions.keys() | self.mods.keys()

    def role(self, name):
        """Return the directory of a mod in ROLES, or None if it is not listed."""
        return self.mods.get(ROLES[name])


def add_arguments(parser):
    parser.add_argument("--settings", type=Path, help="Settings file. Defaults to tools/local.toml if it exists")
    for role, title in TITLES.items():
        parser.add_argument(f"--{role}", type=Path, help=f"{title} mod directory. Overrides the settings file")


def read_settings(path):
    """Return the setup that a settings file describes."""
    values = tomllib.loads(path.read_text(encoding="utf-8-sig"))
    if unknown := values.keys() - SETTINGS_KEYS:
        raise ValueError("unknown keys: " + ", ".join(sorted(unknown)))
    # Relative paths start at the repository root, and mods at mod_root if it is set.
    game, upstream = (ROOT / values[key] if key in values else None for key in ("game", "upstream"))
    mod_root = ROOT / values.get("mod_root", "")
    if values.get("expansions") and game is None:
        raise ValueError("expansions needs game")
    expansions, mods = {}, {}
    folders = [(expansions, game / "Data" / entry) for entry in values.get("expansions", [])]
    folders += [(mods, mod_root / entry) for entry in values.get("mods", [])]
    for group, mod in folders:
        if not (mod / "About/About.xml").is_file():
            raise ValueError(f"{mod} has no About/About.xml")
        if (name := package_id(mod)) in group:
            raise ValueError(f"{name} is listed twice: {group[name]} and {mod}")
        group[name] = mod
    return Setup(game, upstream, expansions, mods)


def load(parser, args):
    """Combine the settings file with the options that add_arguments defined."""
    setup = Setup(None, None, {}, {})
    path = args.settings or (SETTINGS if SETTINGS.is_file() else None)
    if path:
        try:
            setup = read_settings(path)
        except (OSError, TypeError, ValueError) as error:
            parser.error(f"{path}: {error}")
    for role, name in ROLES.items():
        if mod := getattr(args, role):
            if not (mod / "About/About.xml").is_file():
                parser.error(f"--{role}: {mod} has no About/About.xml")
            if package_id(mod) != name:
                parser.error(f"--{role}: {mod} is {package_id(mod)}, not {name}")
            setup.mods[name] = mod
    for role in ("mw2", "ce"):
        if setup.role(role) is None:
            parser.error(f"{TITLES[role]} is needed. Use --{role} or list it in {SETTINGS.name}.")
    return setup
