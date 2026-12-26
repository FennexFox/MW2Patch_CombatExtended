# CE Armory plan

[Issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3) covers 44 Combat Extended Armory weapons. This is a plan only. No patch, tool or C# code has been changed, and the game was not started.

## Summary

- **42 of the 44 weapons can receive workbench slots.** The hand mortar and the wall gun should stay without slots, like the flintlock blunderbuss and musket.
- **Existing MW2 parts and mounts cover all 42.** No new part, artwork or balance value is needed. One small C# change is recommended, for the BAR.
- **No new weapon should be consolidated.** The reasons for keeping the AK-74 GL and the BAR separate still hold.
- **The three add-ons do not conflict** in their definitions, textures or patches. The work is in this repository: its folders, tools and checks know only two add-ons.
- **Five batches and a final check**, starting with the foundation (batch 0). Batches 1 to 3 can run in parallel.

| Difficulty group | Weapons | Extra work |
| --- | --- | --- |
| Ordinary | 26 | Place the parts and run the shared checks |
| Native bipod | 10 | The same, plus the bipod checks. Nine of them get only a side device. |
| Special behavior | 6 | AK-74 GL, BAR, AT4, Carl Gustaf, LAS-40C and Kord. See [exceptions](#exceptions). |
| No slots | 2 | Record the reason |

## Decisions for the user

| # | Question | Recommendation |
| --- | --- | --- |
| 1 | In the BAR's slow-firing mode, sights, lasers and muzzle parts lose their effect on range, warmup and sound. Fix it in C#? | **Yes**, only for weapons whose two modes share a magazine. The BAR is the only one. Without the fix, the BAR still works, and the difference must be documented. |
| 2 | Slots on the AT4 mean that it no longer stacks to 10, because each launcher stores its own parts. Accept that? | **Yes**, as with the M72. The alternative is no slots and normal stacking. |
| 3 | The Kord is drawn at 45°, so its side device must be rotated. MW2 supports this, but no weapon here uses it yet. Add it? | **Yes**. It needs a small addition to the generator, no C#. The alternative is no slots for the Kord. |
| 4 | Leave the hand mortar and wall gun without slots? | **Yes**. They are medieval flintlocks with full stocks, and MW2's other parts are too modern. |
| 5 | Should the AK-12 accept the existing GP-25 part? | **Yes**. It fits the sprite, and adding it later would change the slot again. The AK mount must then also load with CE Armory. The alternative is grips and a bipod only. |

If all five recommendations are accepted, there is nothing else to decide before the foundation starts.

## How this was checked

**Read from files or code** (2026-12-26):

- All 44 names in issue #3 exist once in CE Armory (Workshop `2911110083`, version 17.2.2.0). A script compared the [table](#all-44-weapons) with the issue: 44 names, none missing or extra.
- RimWorld 1.7 loads the add-on's root folder and `1.6`. Inherited definitions were resolved for the values in the table.
- Behavior comes from the decompiled CE, MW2 and RimWorld 1.7 assemblies and from this repository's code.

**Judgment:** the slot choices, difficulty groups and batches. They follow the rules from phase 2 and a look at all 44 sprites.

**Prototype outside the repository:** the proposed slots were run through copies of the generator and preview code. The 42 weapons gave 384 single-part variants with no detached layer. This used `Mid` on the AK-12, and the GP-25 was then drawn on it separately. The positions are a starting point and still need fine-tuning.

**Not checked:** anything in the game.

## Slot rules

These come from [phase 2](../issue_2/02-ordinary-guns.md) and apply to every weapon in the table.

- **Side device:** all 42 supported weapons have one.
- **Stock:** none. Phase 2 did not add stocks to the Governor or charge pistol, and the long guns have their own.
- **Scale:** 0.75 on long guns and SMGs, 1 on handguns and the sawed-off shotgun. The Five-seveN and Micro Uzi cover less than half of their texture, so they use 0.75, like the charge pistol.
- **Size:** the patch doubles the weapon's own size. The AK-74 GL, AT4 and FightLite MCR set none, so theirs becomes 2.
- **Sight:** none if a sight or scope is drawn, or if a top magazine is in the way.
- **Muzzle:** none on machine guns, on calibers that MW2 has no parts for, or where a device is drawn that leaves no room.
- **Underbarrel:** weapons with a `Bipod_` tag must not use `Mid`, `Long` or the AK mount, because CE already gives them a bipod.

Of the 42, 23 get a sight slot, 20 a muzzle slot and 11 an underbarrel slot. Fourteen get only the side device.

## Exceptions

### BAR

CE gives it `CompUnderBarrel` with `oneAmmoHolder`, so both modes use one magazine of 20. The fast mode fires 5 rounds with 7 ticks between shots, the slow mode 6 rounds with 12.

**What goes wrong:** when the second mode is selected, `RefreshPrimaryVerbProps` ([MW2CE_BreakpointActions.cs:230](../../../MW2Patch_CombatExtended/MW2CE_BreakpointActions.cs#L230)) uses CE's unmodified settings for it. That is right for a grenade launcher but not for the same barrel. For example, the ultratech FCS adds 8 to range, giving 67 in fast mode and 59 in slow mode. A suppressor would be silent in one mode only. Mass, sway, sight efficiency and recoil are stats, so they apply in both modes.

**Fix (decision 1):** when `oneAmmoHolder` is set, apply the fitted parts' verb changes to a copy of the second mode's settings. Do this after switching to the second mode as well, which this patch does not hook today.

**Ammunition:** opening the workbench switches modes and unloads twice. With one magazine, the first unload returns everything and the second finds it empty, so nothing should be duplicated.

**Underbarrel:** grips only. The MW2 bipod changes range and warmup, and today's code skips it in the second mode.

**Test:** switch modes with parts fitted, with full, partial and empty magazines. Compare range, warmup, sound, burst and rate of fire in both. Open the workbench in each mode and count the returned rounds. Save and restart in slow mode. Repeat barrel switching on the KSG and MCX, because they share this code.

The KSG's second tube also ignores these effects by the same code. That is existing behavior, so this plan leaves it alone.

### AK-74 GL

- Its launcher settings match the AKM-GL: 40x53 mm VOG-25, magazine 1, range 40.
- It does not need the GP-25 part, because the launcher is already drawn and built in. It can reuse the AKM-GL's slots.
- Its muzzle mount, `MW2CE_MountMuzzle_AssaultNoBayonet`, loads only with CE Attachments today. With CE Armory alone the mount would be missing. The foundation must load it for either add-on.
- **Test:** repeat the phase 1 checks for switching, reloading, firing, workbench unloading and save/load with either barrel selected.

### AT4

- It is used up by `Verb_ShootCEOneUse`, has no ammunition component and no quality, and stacks to 10.
- MW2 does not compare parts when stacks merge, so stacking could lose or copy parts. The M72 solution applies unchanged: a stack limit of 1 and `CompM72StackCompatibility`, which contains nothing specific to the M72.
- RimWorld's traders can still offer several as one item, whatever the stack limit. This was not covered in phase 1.
- **Test:** fire and consume, keep plain and fitted launchers apart, load an old save with a stack of 10 on the ground and in an inventory, and buy several from a trader and from a caravan.

### LAS-40C laser carbine

- It fires a CE laser beam with its own sound and a recoil of 0.01. It uses `Ammo_LaserChargePack`, the only ammunition here that CE Armory defines itself.
- A muzzle slot would replace the laser sound with a suppressed rifle shot, so it gets a side device only.
- **Test:** beam, damage at range and sound with each side device.

### Kord

- The sprite is drawn at 45°, and CE turns it back with `equippedAngleOffset`. An unrotated part would sit across the barrel.
- MW2 mounts accept a `rotation`, and the preview already understands it. The generator does not, and the preview cell is too low for a diagonal sprite and cuts it off.
- **Test:** placement in the hand in all four directions, on the ground and in the workbench window, plus its bipod.

### Carl Gustaf

- Magazine of 1, ten ammunition types, minimum range 8, and no recoil value. A side device changes none of these.
- The flashlight blinds within 10 cells, so it has only a narrow useful range.
- **Test:** reload and fire each ammunition type, including the time-fused and smoke rounds, and check the minimum range.

### Smaller points

| Weapon | Point | Extra check |
| --- | --- | --- |
| Taurus Judge | Seven ammunition types from two calibers, casings on reload, a 128 px texture | Change ammunition type, count casings, look at part sharpness |
| KS-23, M1903, Henry Big Boy, Henry Side Gate, Winchester 1886, sawed-off shotgun | Reload one round at a time | Interrupted reload, ammunition change and workbench unload, as on the Milkor |
| Sawed-off shotgun | Drops casings on reload | Count casings |
| M7 | Its `Long` slot adds inactive CE bipod and underbarrel components | Repeat the MCX launcher, shotgun and bipod checks |
| Hand mortar, wall gun | No slots | Workbench shows its usual "cannot be customized" message |

## Consolidation

The [three conditions](../issue_6/01-integrated-variants.md#decision) were applied to all 44 weapons and to every weapon in CE, CE Guns and CE Attachments that shares their ammunition. No candidate passes.

| Pair | Why not |
| --- | --- |
| AK-74 GL and a plain AK-74 | No plain AK-74 is defined in CE or its three add-ons |
| BAR | No base weapon. The second mode is a rate of fire, not an attachment |
| AK-12 and RPK-16 | Different barrel and class. The RPK-16 also has a 95-round magazine, a bipod and a scope |
| AK-74 GL and AK-12 | Different rifles, with different recoil, sway and rate of fire |
| AKS-74U and AKMS-U | Different caliber |
| Uzi and Micro Uzi | Different barrel, ammunition set and rate of fire |
| FAL and MosqueFAL | Automatic and bolt-action |
| M7 and M250 | Magazine-fed rifle and belt-fed machine gun |
| M1903 and M1917 | Different rifles and magazines. Only the M1903 has a scope |
| Henry Big Boy, Henry Side Gate, Winchester 94 and 1886 | Different calibers |
| Taurus Judge and S&W Governor | Different revolvers and ammunition sets |
| M82A2, Tac-50 and Hecate II | Different actions, barrels and layouts |

One statement in the integration plan needs a qualifier. It says the AKM-GL is the only installed weapon that uses VOG-25 grenades. With CE Armory, the AK-74 GL uses them too. No decision depends on it, so that document was not changed.

## Loading three add-ons together

**Definitions.** A script compared CE and the three add-ons. No defName, abstract base name, texture path or definition file path is shared. CE Armory has no patches in the folders that 1.7 loads. CE Guns has a RunAndGun patch that also names the Tac-50, but it changes no slots. The MW2 parts, bipods and presets from earlier phases do not name any of the 44 weapons.

**Load folders.** RimWorld loads a folder with `IfModActive="A,B"` when either mod is active. Shared definitions should therefore move, unchanged, to folders with two conditions:

| Content | Today | Proposed condition |
| --- | --- | --- |
| Armory patches | None | CE Armory |
| Muzzle mount without bayonet, and its part patch | `CEAttachments` | CE Attachments or CE Armory |
| AK underbarrel mount, GP-25 and its texture (decision 5) | `CEGuns` | CE Guns or CE Armory |

Do not move them to `Common`. The GP-25 there would make VOG-25 grenades craftable without any weapon that uses them. The defNames stay the same, so saves are unaffected.

**Files that need changes:**

| File | Change |
| --- | --- |
| `packaging/loadFolders.xml` | Three folders as above |
| `packaging/About/About.xml` | Load after CE Armory, and name it in the description |
| `tools/generate_weapons.py` | New output folder. Read one table per batch, so that batches do not edit the same file. Later: rotation for the Kord |
| `tools/package_mod.py` | Include the new folders |
| `tools/check_package.py` | An `--armory` argument, the new folders, and eight configurations instead of four. Later: allow the AT4's stack limit to change |
| `tools/preview_mounts.py` | An `--armory` argument, and the new folders for definitions, patches and textures. Later: a taller cell for the Kord |
| `README.md` | Supported add-ons, weapon list and commands |

The checker already combines any number of add-ons, so the eight configurations need no new logic. The numbers it should report once all 42 weapons are done are the current 3, 10, 29 and 36 without Armory, and 45, 52, 71 and 78 with it. The other 4 of the 82 are the four flintlocks without slots.

## Batches

| Batch | Name | Weapons | Contents |
| --- | --- | --- | --- |
| 0 | Foundation | 2 | Folders, packaging, checker, preview, one table per batch, shared mounts. AK-12 as the pilot, AK-74 GL to prove the shared muzzle mount |
| 1 | Rifles and shotguns | 16 | Ordinary weapons, plus the M7 with its launcher slot |
| 2 | Handguns and SMGs | 9 | Ordinary weapons |
| 3 | Native bipods | 10 | Mostly one side device each |
| 4 | Special weapons | 5 | BAR, AT4, Carl Gustaf, LAS-40C, Kord. Also records the two weapons without slots |
| 5 | Final check | 0 | All three add-ons together, results for all 82 weapons, README |

**Why this order:** every batch needs the foundation, and its pilot shows early whether the third add-on loads correctly. The ordinary weapons then carry little risk. The special weapons come after them because they change C#, the generator and the checker, which the ordinary batches rely on.

**Parallel work:** batches 1, 2 and 3 can run at the same time. Each writes only its own table, its own generated patches and its own document. The README waits for the final check. Batch 4 could also start early if nobody else edits the tools or C# meanwhile.

## Tests

Static checks run for every batch without the game: generator `--check`, the package checker in all configurations, an inspection of the previews, and a calculated recoil table as in [phase 2](../issue_2/05-special-guns.md#recoil-calculated).

| Batch | Checks in the game | Game starts |
| --- | --- | --- |
| 0 | Pilot: all slots, firing, workbench job, save and restart. AK-74 GL: second barrel. Short check of the M16A4-GL, AKM-GL and AKM, whose shared mounts moved | About 5: Armory alone and a restart, Attachments alone, Guns alone, all three |
| 1, 2, 3 | Shared checks from phase 2 on each weapon. One-at-a-time reloads, the M7 launcher parts and the bipods | 2 for all three batches together: Armory alone and a restart |
| 4 | The tests under [exceptions](#exceptions), and a short KSG and MCX check | 2 or 3, one of them with an old AT4 save |
| 5 | Parts and save/load on all 78 supported weapons, a battle, NPC weapons, the workbench message for the four flintlocks, and measured recoil | 4: all three add-ons and a restart, Armory with each other add-on |

This is about 13 or 14 starts if no defect is found. To test batches 1, 2 and 3 together, build one test package from their combined branches and then merge each branch on its own. If one fails, only that one waits.

The number of starts can stay low for these reasons:

- All five bipod categories used here (ATR, LMG, SAW, DMR and AMR) were already tested on CE Guns weapons.
- The parts are the same as before, so their own effects do not need a new full test. Each weapon still needs its placement and values checked.
- CE alone needs no new start, because its content does not change until batch 4. The C# change there is covered by the KSG and MCX checks and by the final run.

## Estimate

Phase 2 recorded no time per weapon, so this plan gives no hours.

| Group | Weapons | What each needs |
| --- | --- | --- |
| Ordinary | 26 | Up to four positions. Six also need one-at-a-time reload checks, and the M7 needs launcher checks |
| Native bipod | 10 | One position each, two for the FightLite MCR, plus bipod checks |
| Special | 6 | Own investigation and tests. The BAR needs C#, the AT4 a hand-written patch, the Kord a tool change, the AK-74 GL a shared mount |
| No slots | 2 | A note |

The roadmap allowed 50–100 hours for all 82 weapons: 4–8 for shared setup, 28–55 for slots and alignment, and 18–37 for special behavior and testing.

- **It can tell us** the expected proportions: about half the effort was meant for placing parts, and about a third for behavior and testing.
- **It cannot tell us** how much is left. No actual hours were recorded, so 44/82 of the total would not be a measured estimate. It also predates the generator, checker and preview, and it assumed one contributor.
- **What the counts suggest:** weapons are mostly routine here. 36 of 44 are ordinary or native-bipod weapons, and prototype positions exist for all 42. The effort is concentrated in the foundation, the BAR and the AT4.

To make later estimates possible, record the start and end of each batch.

## Risks

- **Moved mounts.** The M16A4-GL, AKM-GL and AKM depend on definitions that move in the foundation. A wrong condition would remove their slots in some configurations. The checker's eight configurations should catch this.
- **AT4 stacks.** Old saves and traders can hold several launchers in one stack. Losing items would be the worst outcome, so this needs a test with an old save.
- **BAR fix.** It touches code that every second barrel uses. Limiting it to `oneAmmoHolder` keeps the other weapons on their current path.
- **Workshop updates.** CE Armory can change its sprites or values. Record the version in every test.

## All 44 weapons

Every weapon with slots also gets a side device, and no weapon gets a stock slot. "Burst" is shots per burst and ticks between them. Every weapon fires with CE's normal `Verb_ShootCE`, except the AT4. Only the AK-74 GL and BAR have an underbarrel component. "Notes" gives the reason for anything unusual.

### Batch 0: foundation

| Weapon | Kind | Ammunition, magazine | Burst | Own size | Bipod tag | The sprite already shows | Sight | Muzzle | Underbarrel | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| AK-12<br>`CE_Gun_AKTwelve` | Assault rifle | 5.45x39 mm, 30 | 6 / 5 | 1.08 | None | Iron sights, top rail | Short | Assault | AK | Pilot with all four slots. `Mid` instead if decision 5 is declined. |
| AK-74 + GP-25<br>`CE_Gun_AK74GL` | Assault rifle + GP-25 | 5.45x39 mm, 30 | 6 / 6 | 1 (not set) | None | Iron sights, GP-25 | Short | Assault, no bayonet | None | Native second barrel. Same slots as the AKM-GL. Uses the shared narrower muzzle mount. |

### Batch 1: rifles and shotguns

| Weapon | Kind | Ammunition, magazine | Burst | Own size | Bipod tag | The sprite already shows | Sight | Muzzle | Underbarrel | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| AKS-74U<br>`CE_Gun_AKSSeventyFourU` | Compact assault rifle | 5.45x39 mm, short barrel, 30 | 6 / 6 | 1.11 | None | Iron sights, muzzle booster | Short | Assault | None | Short handguard directly in front of the magazine. |
| AVB-7.62<br>`CE_Gun_AVB` | Battle rifle | 7.62x54 mmR, 20 | 5 / 5 | 1.1 | None | Iron sights | Long | Assault | Mid | Like the FAL: grips and bipod, no launcher. |
| M7<br>`CE_Gun_MSeven` | Battle rifle | .277 Fury, 20 | 5 / 6 | 1.25 | None | Sight, suppressor | None | None | Long | Rail handguard like the MCX, so it takes the existing launcher and shotgun parts. |
| Tavor 7<br>`CE_Gun_TavorSeven` | Bullpup battle rifle | 7.62x51 mm, 20 | 5 / 5 | 1.1 | None | Folding iron sights, top rail | Long | Assault | None | Hand guard and front stop leave no room below. |
| SR-25<br>`CE_Gun_SRTweintyFive` | Semi-automatic sniper rifle | 7.62x51 mm, 20 | 1 | 1.25 | None | Scope | None | Assault | Mid | No CE bipod tag, so the MW2 bipod is allowed. |
| M1903 Springfield<br>`CE_Gun_M1903Springfield` | Bolt-action rifle | .30-06, 5 | 1 | 1.15 | None | Scope | None | Assault | Mid | Reloads one round at a time. |
| M1917 Enfield<br>`CE_Gun_M1917Enfield` | Bolt-action rifle | .30-06, 6 | 1 | 1.2 | None | Iron sights | Long | Assault | Mid | Ordinary. |
| M1 Garand<br>`CE_Gun_M1Garand` | Semi-automatic rifle | .30-06, 8 | 1 | 1.2 | None | Iron sights | Long | Assault | Mid | Ordinary. CE reloads all 8 rounds at once. |
| Mosin-Nagant<br>`CE_Gun_MosinNagant` | Bolt-action rifle | 7.62x54 mmR, 5 | 1 | 1.3 | None | Iron sights | Long | Assault | Mid | Ordinary. |
| MosqueFAL<br>`CE_Gun_MosqueFAL` | Bolt-action rifle | 7.62x51 mm, 5 | 1 | 1.15 | None | Iron sights, flash hider | Long | Assault | Mid | The part covers the flash hider, as on other rifles. |
| Barrett M82A2<br>`CE_Gun_M82A2Barrett` | Shoulder-fired anti-materiel rifle | .50 BMG, 10 | 1 | 1.4 | None | Red dot, muzzle brake, foregrip | None | None | None | Every other position is taken. No CE bipod tag. |
| Henry Big Boy<br>`CE_Gun_BigBoy` | Lever-action rifle | .45 Colt HV, 10 | 1 | 1.15 | None | Scope, magazine tube to the muzzle | None | None | None | Reloads one round at a time. |
| Henry Side Gate<br>`CE_Gun_HenrySideGate` | Lever-action shotgun | .410 bore, 6 | 1 | 1.25 | None | Iron sights, magazine tube to the muzzle | Mid | None | None | Range 16, so no sniper scope. Reloads one round at a time. |
| Winchester Model 1886<br>`CE_Gun_WinchesterEightySix` | Lever-action rifle | .45-70, 8 | 1 | 1.25 | None | Iron sights, magazine tube to the muzzle | Long | None | None | Same slots as the Winchester 94. Reloads one round at a time. |
| KS-23<br>`CE_Gun_KSTwentyThree` | Pump shotgun, 23 mm | 23x75 mmR, 3 | 1 | 1.2 | None | Bead sight, pump forend | Mid | None | None | MW2's shotgun muzzles are not made for 23 mm. The pump takes the underside. Reloads one round at a time. |
| Sawed-off shotgun<br>`CE_Gun_SawedOff` | Double-barreled shotgun | 12 gauge, short barrel, 2 | 1 | 0.95 | None | Two barrels | Micro | None | None | A single-bore muzzle part does not fit two barrels. Reloads one round at a time and drops casings on reload. |

### Batch 2: handguns and SMGs

| Weapon | Kind | Ammunition, magazine | Burst | Own size | Bipod tag | The sprite already shows | Sight | Muzzle | Underbarrel | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Desert Eagle<br>`CE_Gun_Deagke` | Heavy pistol | .44 Magnum, 8 | 1 | 0.75 | None | Iron sights, ported barrel | Micro | None | None | The sprite shows a built-in compensator. |
| Five-seveN<br>`CE_Gun_FNFiveSeven` | Pistol | 5.7x28 mm, 20 | 1 | 0.75 | None | Iron sights, lower rail | Micro | Pistol | None | Covers less than half of its texture: part scale 0.75. |
| Jericho 941<br>`CE_Gun_Jericho` | Pistol | 9x19 mm, short barrel, 15 | 1 | 0.82 | None | Iron sights | Micro | Pistol | None | Ordinary. |
| KelTec CP33<br>`CE_Gun_KelTecCPThirtyThree` | Pistol | .22 LR, 33 | 1 | 0.85 | None | Red dot | None | Pistol | None | The sight is drawn. |
| Taurus Judge<br>`CE_Gun_TaurusJudge` | Revolver, .45 Colt and .410 | .45 Colt / .410, 5 | 1 | 0.92 | None | Iron sights | Micro | Revolver | None | Same slots as the S&W Governor. Mixed ammunition, drops casings on reload. The texture is 128 px, not 256. |
| Micro Uzi<br>`CE_Gun_MicroUzi` | Machine pistol | 9x19 mm, short barrel, 32 | 6 / 3 | 0.85 | None | Iron sights | Micro | Pistol | None | Covers less than half of its texture: part scale 0.75. |
| Uzi<br>`CE_Gun_Uzi` | SMG | 9x19 mm, 32 | 6 / 6 | 0.8 | None | Iron sights, stock | Short | Pistol | Short | Grips only on the fore-end. |
| P90<br>`CE_Gun_PNinety` | Bullpup SMG | 5.7x28 mm, 50 | 6 / 4 | 1.15 | None | Built-in sight, molded grips | None | Pistol | None | Pistol muzzle parts, as on the charge SMG. |
| American-180<br>`CE_Gun_AmericanOneEighty` | SMG, .22 LR | .22 LR, 275 | 10 / 3 | 1.15 | None | Iron sights, top pan magazine, foregrip | Micro | Pistol | None | Room for a micro sight behind the pan only. |

### Batch 3: native bipods

| Weapon | Kind | Ammunition, magazine | Burst | Own size | Bipod tag | The sprite already shows | Sight | Muzzle | Underbarrel | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Boys anti-tank rifle<br>`CE_Gun_BoysRifle` | Anti-tank rifle | .50 BMG, 5 | 1 | 1.9 | ATR | Top magazine, muzzle brake, stand | None | None | None | The magazine blocks the sight line. |
| DP-27<br>`CE_Gun_DPtwentySeven` | Machine gun | 7.62x54 mmR, 47 | 10 / 7 | 1.3 | LMG | Pan magazine, flash hider, bipod | None | None | None | The pan takes the top. |
| Lewis gun<br>`CE_Gun_Lewis` | Machine gun | .30-06, 47 | 10 / 6 | 1.3 | LMG | Pan magazine, barrel shroud, folded bipod | None | None | None | The pan takes the top. |
| Madsen machine gun<br>`CE_Gun_MadsenLMG` | Machine gun | 7.62x51 mm, 30 | 10 / 9 | 1.3 | LMG | Top magazine, flash hider | None | None | None | The magazine blocks the sight line. |
| FightLite MCR<br>`CE_Gun_FightLiteMCR` | Machine gun | 5.56x45 mm, 100 | 10 / 5 | 1 (not set) | SAW | Iron sights, top rail, folded bipod | Mid | None | None | The only one here with a free sight rail. |
| M250<br>`CE_Gun_MTwoFifty` | Machine gun | .277 Fury, 100 | 10 / 6 | 1.25 | LMG | Sight, suppressor, folded bipod | None | None | None | The folded legs run under the handguard, unlike on the M249. |
| MG 338<br>`CE_Gun_MGThreeThreeEight` | Machine gun | .338 Norma, 50 | 8 / 6 | 1.35 | LMG | Sight, muzzle device, folded bipod, box on the rail | None | None | None | As on the M250. |
| RPK-16<br>`CE_Gun_RPKSixteen` | Machine gun | 5.45x39 mm, 95 | 10 / 5 | 1.26 | SAW | Scope, deployed bipod | None | None | None | Everything else is drawn. |
| SRS<br>`CE_Gun_SRS` | Bullpup sniper rifle | .338 Norma, 5 | 1 | 1.12 | DMR | Scope, muzzle brake, folded bipod | None | None | None | Everything else is drawn. |
| Tac-50<br>`CE_Gun_TacFifty` | Anti-materiel rifle | .50 BMG, 5 | 1 | 1.55 | AMR | Scope, muzzle brake, folded bipod | None | None | None | Same slots as the Hecate II. |

### Batch 4: special weapons

| Weapon | Kind | Ammunition, magazine | Burst | Own size | Bipod tag | The sprite already shows | Sight | Muzzle | Underbarrel | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Browning Automatic Rifle<br>`CE_Gun_BAR` | Automatic rifle | .30-06, 20 | 5 / 7 | 1.1 | None | Iron sights | Long | Assault | Short | `CompUnderBarrel` switches the rate of fire. See [exceptions](#exceptions). |
| AT4<br>`CE_ATFour` | Disposable launcher | Built in, 1 shot | 1 | 1 (not set) | None | Folding sights | Mid | None | None | One shot, no magazine, stacks to 10. Same slots as the M72. |
| Carl Gustaf<br>`CE_Gun_CarlGustaf` | Recoilless rifle | 84x246 mmR, 1 | 1 | 1.3 | None | Sight unit, three grips | None | None | None | Minimum range 8. No recoil value in the definition. |
| LAS-40C<br>`CE_Gun_LaserCarbine` | Laser carbine | Laser charge pack, 45 | 5 / 7 | 1.03 | None | Sight, foregrip | None | None | None | A suppressor would replace the laser sound, and a brake has no recoil to reduce. |
| Kord 6P50 machine gun<br>`CE_Gun_KordPortable` | Heavy machine gun | .50 BMG, 50 | 5 / 6 | 1.25 | ATR | Scope, muzzle brake, bipod | None | None | None | Sprite drawn at 45°, so the side device must be rotated. |

### No slots

| Weapon | Kind | Ammunition, magazine | Burst | Own size | Bipod tag | The sprite already shows | Sight | Muzzle | Underbarrel | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Hand mortar<br>`CE_Gun_HandMortar` | Hand mortar | Mortar grenade, 1 | 1 | 0.95 | None | Flintlock, full stock | None | None | None | Medieval, like the flintlock blunderbuss. No side device. |
| Wall gun<br>`CE_Gun_WallGun` | Wall gun | Mini cannonball, 1 | 1 | 1.3 | ATR | Flintlock, pivot, full stock | None | None | None | Medieval, drawn at 45°, like the flintlock musket. No side device. |
