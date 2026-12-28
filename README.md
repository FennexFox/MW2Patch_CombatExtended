# MW2Patch_CombatExtended
This mod makes `ModularWeapons 2` compatible with `Combat Extended`.

Load `ModularWeapons 2` BEFORE CE, and load _this mod_ AFTER CE.

This is an unofficial fork of [kaitorisenkou's patch](https://github.com/kaitorisenkou/MW2Patch_CombatExtended). Download its builds from [this fork's releases](https://github.com/FennexFox/MW2Patch_CombatExtended/releases).

## RimWorld 1.7

Phase 1 adds workbench mounts to the CE grenade launcher and flare gun. Enabling Combat Extended Attachments adds the AKM-GL, M16A4-GL, KSG, LeMat, Double Badger, Savage 2400, and TP-82. Enabling Combat Extended Guns adds the AKM, AKMS-U, SIG MCX, FN FAL, Mini-14, SKS, SVD, Hecate II, PTRS, Winchester 94, USAS-12, S&W Governor, M249, M60, RPD, PKM, RPG-7, Milkor MGL, flintlock pistol, flamethrower, and the charge pistol, shotgun, SMG, sniper rifle, LMG, and anti-materiel rifle. The flintlock blunderbuss and musket have no slots because no MW2 part suits them. The CE Guns AKM also accepts a GP-25 grenade launcher part. Each weapon keeps its original sprite and CE weapon definition.

Enabling Combat Extended Armory adds the AK-12, AK-74 with its built-in GP-25, AKS-74U, AVB-7.62, M7, Tavor 7, SR-25, M1903 Springfield, M1917 Enfield, M1 Garand, Mosin-Nagant, MosqueFAL, Barrett M82A2, Henry Big Boy, Henry Side Gate, Winchester 1886, KS-23, sawed-off shotgun, Desert Eagle, Five-seveN, Jericho 941, KelTec CP33, Taurus Judge, Micro Uzi, Uzi, P90, American-180, Boys, DP-27, Lewis, Madsen, M250, MG 338, FightLite MCR, RPK-16, SRS, Tac-50, BAR, Carl Gustaf, LAS-40C, and Kord. The AK-12 also accepts the GP-25. The hand mortar and wall gun have no slots, like the flintlocks from CE Guns.

The disposable launchers, the M72 and the AT4, have no slots, so they stack as in CE. They had slots in `fork-0.4.0` and `fork-0.4.1`: parts that were fitted to them are lost when you load such a save. On all other weapons, fitted parts move to the new slots. Side lasers and flashlights on the S&W Governor, Taurus Judge, Desert Eagle, Five-seveN and Jericho become the versions that fit below the barrel.

The slot layout is the same as in the [upstream repository](https://github.com/kaitorisenkou/MW2Patch_CombatExtended).

Use the RimWorld 1.7 releases of Combat Extended, ModularWeapons 2 and Harmony. CE Attachments, CE Guns and CE Armory are independent of each other, and the patches for each load only when that add-on is enabled. All three keep the weapon definitions they use on RimWorld 1.7 in a `1.6` folder.

This fork no longer supports RimWorld 1.6. The upstream [Alpha0.3.3 release](https://github.com/kaitorisenkou/MW2Patch_CombatExtended/releases/tag/Alpha0.3.3) targets 1.6 and does not include the weapon support added here.

Extract the ZIP from the release into a single mod directory so that `About/About.xml` sits directly inside it. Enable Harmony, ModularWeapons 2, CE, optionally CE Attachments, CE Guns and CE Armory, and finally this patch. This fork uses the upstream patch's package ID. Enable one copy of the patch in a loadout.

### Build and package

Use the .NET 10 SDK and Python 3. Set `MW2CE_RIMWORLD17_DIR` to the game directory containing `Assembly-CSharp.dll`. The default mod reference paths assume `CombatExtended`, `ModularWeapons2` and `Harmony` under that directory's `Mods` folder. For Workshop installs, pass `-p:CombatExtendedReference=...`, `-p:ModularWeapons2Reference=...` and `-p:HarmonyReference=...` with the full paths to the 1.7 DLLs. To avoid repeating them, set `RimWorld17Dir` and these three properties in a `Directory.Build.props` file at the repository root. Git ignores that file.

Download the original [Alpha0.3.3 release archive](https://github.com/kaitorisenkou/MW2Patch_CombatExtended/releases/tag/Alpha0.3.3) as `MW2_CE.zip`. From the repository root, build the solution and run the packager. It checks the archive's SHA-256, replaces the upstream assembly with the new build, and adds this fork's patches and metadata.

```powershell
$env:MW2CE_RIMWORLD17_DIR = 'C:\Games\RimWorld'
dotnet build MW2Patch_CombatExtended.sln -c Release "-p:PathMap=$PWD=/_"
python tools/package_mod.py MW2_CE.zip MW2Patch_CombatExtended/bin/Release/net10.0/MW2Patch_CombatExtended.dll artifacts/MW2_CE-1.7.zip
```

`PathMap` keeps the path of your source folder, which can contain your user name, out of the DLL. Use it for every build that you publish.

### Add or change a weapon

Weapon patches are generated from `tools/weapons.toml` and, for CE Armory, from one table per batch in `tools/weapons/`. Each entry lists the weapon's defName, texture, type and slot positions. The generator doubles `drawSize`, scales the parts for the weapon type and works out the sight height. The comments at the top of `tools/weapons.toml` describe every field.

```powershell
python tools/generate_weapons.py
```

Commit the tables together with the XML it writes. Run the script with `--check` to confirm that they agree.

To try a weapon that is not part of the package, put its entry without `folder` into a table of its own. These commands write its patch to a separate folder and draw it. `tools/pilots` contains examples for Vanilla Weapons Expanded and Rimsenal - Augmented Vanilla Pack, which this fork does not support.

```powershell
python tools/generate_weapons.py --table tools/pilots/vwe-battle-rifle.toml --output artifacts/pilot
python tools/preview_mounts.py --patches artifacts/pilot --output artifacts/pilot-preview
```

### Set the paths for the checks

The package check and the preview read the installed mods. Copy `tools/local.example.toml` to `tools/local.toml` and set the paths to the game, the upstream archive and each mod's directory, which contains its `About` folder. Git ignores the copy. List the mods in load order. ModularWeapons 2 and CE are required, the three CE add-ons are optional, and you can add any other mod whose textures the preview needs.

Command-line options replace single entries: `--mw2`, `--ce`, `--attachments`, `--guns` and `--armory` for the mods, and for the package check also `--upstream` and `--core`. With all of them, no settings file is needed. `--settings` reads another file.

### Read a weapon's definition from the game

Other mods can change a weapon with patches or code, so its XML file does not always show what the game uses. This command starts the game once, writes the named weapons to `artifacts/export.xml` and closes the game. It needs Windows, the .NET 10 SDK, and Harmony in the settings file.

```powershell
python tools/weapon_tool.py export VWE_Gun_BattleRifle CE_Gun_AKM
```

The export contains the XML after all patches, the XML after inheritance, the values after startup, and the definitions that inherit from each weapon. It covers the weapons without this patch. To see them with it, add `--with-patch` and the folder of an unpacked build.

The command refuses to start while RimWorld is running. It uses its own save folder in `artifacts/game-runs`, so your saves and mod list stay as they are. It copies the small mod from `tools/export_mod` into the game's `Mods` folder and removes it afterwards. The release package never contains that mod or the one from `tools/test_mod`. If the command is killed, delete the leftover folders whose names start with `MW2CE_Temp_` by hand.

Exports contain other mods' data, so do not commit them. After a change to `tools/game.py` or `tools/weapon_tool.py`, run `python tools/test_game.py`. It uses a stand-in for the game and invented weapons.

### Check the weapons in the game

This command checks what a finished build does to the weapons in the running game. Run it after you add or change weapons, after an update of the game or a mod, and before a release.

```powershell
python tools/weapon_tool.py check --package artifacts/MW2_CE-1.7.zip
```

It starts the game twice, without and with this patch, and takes about a minute. It reports:

- a weapon that did not receive the slots in its table
- a wrong size, on a weapon or on a definition that inherits from it
- a component that the patch duplicates or removes, such as a second bipod
- a definition that receives slots only because it inherits from a weapon, with the reason
- errors at startup that appear only with the patch

It covers every weapon in the tables whose mod is in the settings file, and prints the folders that it leaves out. To include a weapon that is not part of the package, add its table, for example `--table tools/pilots/vwe-battle-rifle.toml`.

The second command uses the weapons. Without names, it tests every weapon in the tables.

```powershell
python tools/weapon_tool.py test --package artifacts/MW2_CE-1.7.zip
```

```powershell
python tools/weapon_tool.py test CE_Gun_AKM CE_Gun_SVD --package artifacts/MW2_CE-1.7.zip
```

You can also name any other weapon that the package changes, such as `Gun_AssaultRifle`, which CE calls the M16A4.

It starts the game once with a new map. All weapons take about two minutes, and one weapon takes about 40 seconds. For each weapon, it attaches and removes every part and compares the weapon's values with those before. It fires the weapon without parts and with a part in every slot, saves, loads, compares again, and fires once more. When a part changes the caliber or the magazine size, the rounds that no longer fit must return to the inventory.

Some weapons have a second barrel, a second magazine or a launcher, built in or as a part. The test finds this from CE's component and also:

- changes every part with each side selected, and compares the ammunition of both sides, the values and the fire modes
- reloads and fires both sides, without parts, with parts and after loading
- saves one weapon with each side selected
- opens the workbench, which must return the rounds of both sides to the inventory and select the first side
- removes each launcher part and replaces it with each other one that fits, loaded and empty, with each side selected. Its rounds must return to the inventory, and nothing else of it may remain.

With a package of `fork-0.4.0`, the rifles that accept a launcher part, such as the AKM, fail the last check because of a [fault that has been fixed since](docs/plan/issue_6/04-pilot-results.md#fault-found-in-the-released-mod).

A weapon that needs other checks counts as "partly covered", and the output names what is missing:

- **One-use launchers and the flare gun** are not fired.
- **A second barrel without a magazine of CE ammunition** is not checked.
- **Components that the test does not know** are named.
- **MW2's own weapons** start with parts that cannot all be removed, so only their magazines are changed.

Neither command can judge the appearance or the position of the parts, the workbench window, or the sound. They also do not check the bipod's buttons, reload times, or how non-player characters use the weapons. Look at the picture sheets and try new weapons by hand as well.

Both commands follow the rules for safe runs that are described above for `export`. If a run fails, its log is in the newest folder in `artifacts/game-runs`.

### Check the package

After packaging, check the ZIP against the upstream archive and the installed mods.

```powershell
python tools/check_package.py artifacts/MW2_CE-1.7.zip
```

The script applies this fork's weapon patches to the installed definitions with CE alone and with every combination of the three add-ons, which makes eight configurations. If an add-on is not listed, the script skips its combinations and says so. Run all eight before a release. It reports upstream files that are missing or changed, folders that load for the wrong add-ons, definitions that the package repeats or that an installed mod already has, files that hide each other, missing targets, mounts and textures, a wrong `drawSize`, NPC presets whose parts do not fit, incomplete or misplaced retirement of a fixed launcher rifle, part recoil factors that CE ignores or that differ from upstream, launcher parts that do not reduce recoil, disposable launchers that have slots, parts that do not follow a sprite drawn at an angle, and any change to native components or stats. It does not start the game, so it cannot check other upstream patches, inherited XML or C# behavior.

### Check attachment placement

With Python and Pillow installed, run the following command from the repository root. It reads the same settings and skips the weapons of add-ons that are not listed.

```powershell
python tools/preview_mounts.py --output artifacts/mount-previews
```

Each sheet shows the original sprite and one XML composite per compatible part, including sights reached through adapters. Inspect the sight base against the rail, the muzzle part against the barrel end, and the side device against the body. The script flags disconnected layers. A sight buried in the receiver can still pass that check.

## If you have suggestions or found a bug/issue
* Report problems with this fork's builds on [its issue page](https://github.com/FennexFox/MW2Patch_CombatExtended/issues). Please do not report them to the original author.
* Send pull requests for this fork to the `develop` branch.

## Link
[Licence of this mod](https://github.com/kaitorisenkou/MW2Patch_CombatExtended/blob/master/LICENCE)

[ModularWeapons 2](https://github.com/kaitorisenkou/ModularWeapons2)

[Combat Extended](https://github.com/CombatExtended-Continued/CombatExtended)
