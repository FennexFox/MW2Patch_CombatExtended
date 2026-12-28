# CE Armory foundation

> **Changed on 2026-12-28:** the slot layout now follows the upstream repository, and the disposable launchers (M72, AT4) have no slots any more. `CompM72StackCompatibility` and the muzzle mount without a bayonet were removed. The text below describes the earlier state.

Batch 0 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds Combat Extended Armory as a third optional add-on, prepares the tools for the later batches, and supports two weapons: the AK-12 and the AK-74 with GP-25.

The foundation passed its in-game checks on 2026-12-26, and nothing had to be changed. See [In-game results](#in-game-results). The sections before that come from the definitions, the decompiled assemblies and the static checks.

Started 2026-12-26 21:46, static work finished 21:55 (UTC+9). The time was not split between the shared setup and the two weapons.

## Load folders

| Folder | Loads with | Content |
| --- | --- | --- |
| `Common` | Always | Unchanged |
| `CEAttachments` | CE Attachments | Its weapon patches, M16A4 presets and both retirement patches |
| `CEAttachmentsOrArmory` | CE Attachments or CE Armory | Muzzle mount without bayonet, and its part patch |
| `CEGuns` | CE Guns | Its weapon patches and AKM presets |
| `CEGunsOrArmory` | CE Guns or CE Armory | AK underbarrel mount, GP-25 and its texture |
| `CEArmory` | CE Armory | Its weapon patches |

The four shared files moved without any change, so defNames and saves are unaffected.

### What the game's code does

Read from `Assembly-CSharp.dll`, RimWorld 1.7.5041 rev1065:

- **Several IDs mean "any of them".** `ModLoadFolders` splits `IfModActive` at the commas, and `LoadFolder.ShouldLoad` calls `ModLister.AnyModActiveNoSuffix`. A separate attribute, `IfModActiveAll`, requires all of them.
- **A folder loads once.** `ModContentPack.InitLoadFolders` goes through the list once and adds each entry whose condition holds. With both owners active, the entry still counts once.
- **The last folder is read first.** Definitions and patches from `CEArmory` come before those from `Common`.
- **Files can hide each other.** If two loaded folders contain the same relative path, only the file from the folder that is read first loads. The game reports nothing. The checker now does.

The hiding rule also protects anyone who extracts a new package over an old one. The old copies of the moved files have the same relative paths, so they do not load a second time.

### Load order

- Each shared folder is listed directly after the folder it came from. The game therefore reads all files in the same order as before.
- The presets left in `CEGuns` and the retirement patches left in `CEAttachments` refer to parts and weapons by name. The game resolves those names after everything has loaded.
- The muzzle part patch changes `attachedTo` and `canAdaptAs`. The upstream patches change other fields of the same parts, so their order does not matter.

## Tools

| Tool | Change |
| --- | --- |
| `package_mod.py` | Holds the list of folders that all four tools now share |
| `generate_weapons.py` | Also reads every table in `tools/weapons/`. Each generated file names its table. A weapon or file name that appears in two tables is an error |
| `check_package.py` | Needs `--armory`. Checks eight configurations, and follows the game's folder order and hiding rule |
| `preview_mounts.py` | Needs `--armory`. Reads the new folders |

`--armory` is required, so that a check cannot silently skip four configurations. The [README](../../../README.md) shows the new commands. Older documents mention the tools but contain no commands to update.

The checker also gained these rules:

- A folder must not be listed twice, and every content folder in the package must be listed.
- No file may be hidden by another folder.
- The package must not define anything twice, or define something that an installed mod already defines. Duplicates between installed mods are not reported.
- No mount or part may have the same field twice, which is what a patch applied twice leaves behind.
- If a weapon is loaded, its packaged patch must be loaded too.

## Weapons

| Weapon | Sight | Muzzle | Side device | Underbarrel | Own size | Part scale |
| --- | --- | --- | --- | --- | --- | --- |
| AK-12 | Short | Assault | Yes | AK | 1.08 | 0.75 |
| AK-74 + GP-25 | Short | Assault, no bayonet | Yes | None | 1 (not set) | 0.75 |

### AK-12

- **Sight:** the top rail is drawn, so the low adapter is enough. It sits just in front of the rear sight, 0.03 ahead of the prototype position, which overlapped it.
- **Underbarrel:** the AK mount takes the GP-25, grips and bipod. It keeps the M203-style launcher and the underbarrel shotgun off the rifle, as on the AKM. The weapon has no `Bipod_` tag, so CE adds no second bipod.
- **GP-25:** its stat changes are the differences between the AKM and AKM-GL. They were not adjusted for the AK-12.

| AK-12 | Plain | With GP-25 |
| --- | --- | --- |
| Mass | 3.3 | 4.8 |
| Bulk | 7.25 | 10.48 |
| Sway | 1.28 | 1.43 |
| Recoil | 1.39 | 1.15 |

### AK-74 + GP-25

- It keeps CE's own launcher component and has no underbarrel slot. Its launcher settings are the same as on the AKM-GL.
- The slots are those of the AKM-GL. The launcher leaves no room for a bayonet.
- The side device is 0.01 lower than in the prototype, because the flashlight stood out above the handguard.

### NPCs

Neither weapon has an NPC preset, so NPCs carry them without parts. An AK-12 held by an NPC never has a GP-25. The plan does not ask for presets.

## Recoil (calculated)

The method is described in [Part recoil](../issue_2/04-part-recoil.md). Values are without a deployed bipod.

| Weapon | No parts | Lowest | Parts for the lowest |
| --- | --- | --- | --- |
| AK-12 | 1.39 | 0.95 (×0.68) | muzzle brake, GP-25 |
| AK-74 + GP-25 | 1.18 | 1.00 (×0.85) | muzzle brake |

No part raises recoil. On the AK-12, a muzzle brake and a deployed bipod give 0.83 (×0.595).

## Ammunition for the GP-25

With CE Armory alone, CE's `AmmoInjector` enables the VOG-25 grenades for two separate reasons:

1. The AK-74 GL names `AmmoSet_40x53mmVOG25Grenade` in its own underbarrel component, and CE reads that component on every weapon.
2. This patch reports the ammunition of launcher parts through `UsedAmmoInParts`, and the GP-25 now loads with CE Armory. This is the path already tested in the game with CE Guns alone.

All four types (HE, time-fuzed HE, EMP and smoke) carry `CE_AutoEnableTrade` and `CE_AutoEnableCrafting_TableMachining`. CE then sets them to fully tradable and adds their recipes to the machining table. Their `CE_MediumAmmo` tag is one that CE's traders stock. The recipes need CE's launcher research, plus advanced launchers for the time-fuzed type and microelectronics for EMP. This assumes that CE's ammunition system is on, which is the default.

## Static results

Checked on 2026-12-26 with RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Armory 17.2.2.0 and the installed CE Guns, CE Attachments and ModularWeapons 2.

- The Release build finished with no warnings or errors. No C# file changed.
- `generate_weapons.py --check` passed with 37 weapons. The 35 older generated patches did not change.
- `check_package.py` passed in all eight configurations.

| Add-ons | Without CE Armory | With CE Armory |
| --- | --- | --- |
| None | 3 | 5 |
| CE Attachments | 10 | 12 |
| CE Guns | 29 | 31 |
| Both | 36 | 38 |

CE itself has 3 supported weapons, CE Attachments 7, CE Guns 26 and CE Armory 2 so far. The add-ons share no weapon, so the numbers simply add up. The total is one more than the generator's 37, because the M72 patch is written by hand. The AKM-GL is retired only when CE Guns is active. CE Armory does not change that.

### Existing weapons

A package built from `develop` at `0ea6c44` was compared with the new one, using the same DLL. A script followed the game's rules for folders, file order and hidden files, and listed everything that each package loads. The lists were compared in order.

| Configuration | Definitions | Patch operations | Other files | Result |
| --- | --- | --- | --- | --- |
| CE alone | 1 | 115 | 1 | Identical |
| CE Attachments | 4 | 125 | 1 | Identical |
| CE Guns | 5 | 141 | 2 | Identical |
| Both | 8 | 151 | 2 | Identical |

The other installed mods are the same in both cases. The game therefore gets the same input in the same order and must reach the same definitions. This does not depend on how a patch works, so it also covers the operations that the checker does not model. The previews of all 36 weapons are also identical, byte for byte.

### Broken packages

The checker rejected 15 deliberately broken packages. Each gave at least one specific message, not only the general "differs from the repository".

- Either shared folder without one of its two owners (four packages)
- A shared mount copied to a second folder, with the same path and with another path
- The GP-25, and the muzzle part patch, copied to a second folder
- A shared folder listed twice
- `CEArmory` missing from the package, missing from `loadFolders.xml`, or loaded with CE Guns instead
- The GP-25 texture missing, CE Armory missing from `About.xml`, and an unknown mount on the AK-12

The first run missed the muzzle part patch that was applied twice. The rule about repeated fields was added for it.

### Previews

19 single-part variants on the AK-12 and 13 on the AK-74 GL were inspected by eye at more than twice the normal preview size. No layer was disconnected. Combinations of parts were not drawn.

## In-game results

Tested on 2026-12-26 from 22:00 to 22:11 (UTC+9), including writing the test code. The 12 game runs took the last 7 minutes.

| Component | Version |
| --- | --- |
| RimWorld | 1.7.5041 rev1065, with Biotech and Odyssey |
| Harmony | 3.0.5.0 |
| Combat Extended | 17.8.0.0 |
| CE Armory | 17.2.2.0 (Workshop 2911110083) |
| ModularWeapons 2, CE Attachments, CE Guns | Workshop 3497834944, 3565026147, 3565025938 |
| This patch | Built from `f1b4c95`, SHA-256 `8ea7fd263d94d72b1d907625f7dace0a162a541feab12b939051c98bb944c808` |

A temporary test mod fitted the parts by code and read the values from the running game. **No check failed, and no error came from this patch.**

### Shared folders

The test counted the loaded definitions in each configuration. "Once" means one copy in the game's database and one in the loaded mods.

| Add-ons | No-bayonet muzzle mount | AK mount, GP-25 and its texture |
| --- | --- | --- |
| CE Armory | Once | Once |
| CE Attachments | Once | Absent |
| CE Guns | Absent | Once |
| CE Attachments and CE Armory | Once | Once |
| CE Guns and CE Armory | Once | Once |
| All three | Once | Once |

No configuration logged a duplicate definition or a missing reference, and no weapon was offered the same part twice.

- [x] **CE Attachments alone:** the M16A4-GL and AKM-GL accept the suppressor and muzzle brake, but no bayonet.
- [x] **CE Guns alone:** the AKM accepts the GP-25, grips and bipod.
- [x] **All three:** the same holds for these weapons and for the two new ones.

### AK-12 and AK-74 GL

Checked with CE Armory alone. Recoil, second barrels, workbench, firing and saves were repeated with all three add-ons.

- [x] **Parts.** The AK-12 took all 19 parts and the AK-74 GL all 13, one at a time. Mass, range, warmup, sound and recoil changed as defined and returned to normal. The AK-74 GL does not offer the bayonet.
- [x] **Placement.** Four combinations on the AK-12 and three on the AK-74 GL were inspected on the ground, in the hand facing three ways and in the workbench window. Every part sits on the rifle, and icons keep their size.
- [x] **GP-25 on the AK-12.** It adds 1.5 mass, 3.23 bulk and 0.15 sway, as calculated.
- [x] **Second barrel.** On both weapons, each barrel kept its own ammunition when switching. All four VOG-25 types loaded and fired.
- [x] **Workbench unloading.** Both barrels returned their exact ammunition once, with either barrel selected and with full, partial and empty magazines. Opening the window again returned nothing. Removing a loaded GP-25 also lost nothing.
- [x] **Bipod on the AK-12.** Deploying and closing it changed range, warmup and recoil once.
- [x] **VOG-25 with CE Armory alone.** All four types have a recipe at the machining table and can be traded. A crafted HE grenade loaded and fired in both weapons. The generated stock of several traders contained VOG-25 grenades.
- [x] **NPCs.** Among 2,040 generated pawns, 25 carried an AK-12 and 19 an AK-74 GL. All were loaded, had the rifle selected and had no parts. In one battle, ten enemies with fitted rifles fired 193 shots without an error.

### Recoil (measured)

These values were read from CE's firing code during real shots.

| Weapon | Parts | Calculated | Measured |
| --- | --- | --- | --- |
| AK-12 | None | 1.39 | 1.39 |
| AK-12 | GP-25 | 1.15 | 1.154 |
| AK-12 | Muzzle brake and GP-25 | 0.95 | 0.945 |
| AK-12 | Muzzle brake and deployed bipod | 0.83 | 0.827 |
| AK-74 + GP-25 | None | 1.18 | 1.18 |
| AK-74 + GP-25 | Muzzle brake | 1.00 | 1.003 |

### Saves

Every save was loaded after a full restart. Afterwards each weapon fired or returned its saved ammunition, and then reloaded.

- [x] **New package.** 18 AK-12s and AK-74 GLs with CE Armory alone, and 33 weapons with all three add-ons, kept their parts, both magazines, selected barrel and bipod.
- [x] **Earlier package.** A save was made with the package from `0ea6c44` and all three add-ons. The AKM with GP-25, the M16A4-GL and AKM-GL with muzzle parts, and plain AK-12s and AK-74 GLs all kept their parts, ammunition and barrel. The plain rifles then worked at the workbench, and the AK-12 accepted and fired the GP-25.

### Not tested

- Fitting parts with mouse clicks.
- How the sounds are heard. The volume was 0.
- Crafting the other three VOG-25 types. Their recipes were only checked for availability.
- Long play sessions, storyteller raids and other mods.
- The other older weapons, whose files are identical to the earlier package.

## Instructions for batches 1 to 3

### Files

| Batch | Table | Document |
| --- | --- | --- |
| 1 | `tools/weapons/armory-1-rifles-shotguns.toml` | `03-rifles-shotguns.md` |
| 2 | `tools/weapons/armory-2-handguns-smgs.toml` | `04-handguns-smgs.md` |
| 3 | `tools/weapons/armory-3-native-bipods.toml` | `05-native-bipods.md` |

Each batch also owns the patches that its table generates in `CEArmory/Patches/Weapons/`. The documents belong in this folder.

Do not edit anything else: not the README, the tools, `packaging`, the shared folders, the plan, or another batch's files. If a batch needs such a change, report it instead.

### Adding a weapon

1. Take the slots from the [plan's table](01-ce-armory-plan.md#all-44-weapons) and the starting position from the prototype positions, if you have them. The prototype is not in this repository.
2. Add an entry to your table. The fields are described at the top of `tools/weapons.toml`, and `armory-0-foundation.toml` has two examples. Use `folder = "CEArmory/Patches/Weapons"`. Add a `note` when a slot is left out for a reason that the sprite does not show.
3. Compare `texture` and `draw_size` with the installed definition. Leave `draw_size` out if the definition sets none.
4. Run the commands below. Look at every variant of your weapons, enlarged. The script finds detached parts, but not badly placed ones.

### Commands

Build once, as described in the [README](../../../README.md#build-and-package). Then run these from the repository root, with your own paths:

```powershell
$w = 'C:/Program Files (x86)/Steam/steamapps/workshop/content/294100'
$core = 'C:/Program Files (x86)/Steam/steamapps/common/RimWorld/Data/Core'
$mods = '--mw2', "$w/3497834944", '--ce', "$w/2890901044", '--attachments', "$w/3565026147", '--guns', "$w/3565025938", '--armory', "$w/2911110083"
python tools/generate_weapons.py
python tools/generate_weapons.py --check
python tools/package_mod.py MW2_CE.zip MW2Patch_CombatExtended/bin/Release/net10.0/MW2Patch_CombatExtended.dll artifacts/MW2_CE-1.7.zip
python tools/check_package.py artifacts/MW2_CE-1.7.zip --upstream MW2_CE.zip --core $core @mods
python tools/preview_mounts.py @mods --output artifacts/mount-previews
```

The four numbers without CE Armory must stay 3, 10, 29 and 36. With it, expect:

| Branch | CE Armory alone | And CE Attachments | And CE Guns | All three |
| --- | --- | --- | --- | --- |
| Batch 1 alone | 21 | 28 | 47 | 54 |
| Batch 2 alone | 14 | 21 | 40 | 47 |
| Batch 3 alone | 15 | 22 | 41 | 48 |
| Batches 1 to 3 together | 40 | 47 | 66 | 73 |

The last row was tried in a temporary copy, with the prototype positions of all 35 weapons in three tables. The generator, the checker and the preview accepted them without a tool change. That shows that the tools are ready, not that the positions are good.

Record the slots with reasons, calculated recoil, static results, open in-game checks, and the start and end time in your document.
