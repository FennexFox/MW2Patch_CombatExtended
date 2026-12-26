# Weapons with built-in attachments

## Goal

Some CE weapons are another weapon with an attachment drawn in and wired up as a separate definition. Once the base weapon accepts that attachment at the MW2 workbench, the two do the same job. This plan decides which weapons to consolidate and how. It replaces the open question about detachable launchers in [issue #6](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/6) and applies to phases 2 and 3 of the [roadmap](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/4).

## Decision

Consolidate a weapon only when all three conditions hold:

1. A base weapon exists with the same caliber, action and barrel.
2. The only functional difference is an attachment that an MW2 part can reproduce.
3. The fitted base weapon passes the parity checks below.

The base weapon becomes the one players and NPCs obtain. The fixed variant is **retired from new generation, and its definition stays**. Existing saves keep their weapons, with the same defName, quality and Phase 1 mounts. Do not convert saved weapons or delete definitions.

Retire a variant only while its base weapon is loaded. Otherwise it remains the only source of that weapon and stays fully available.

## Classification

| Weapon | Base weapon | Decision |
| --- | --- | --- |
| `CE_Gun_M16A4GL` (CE Attachments) | `Gun_AssaultRifle`, which CE renames to M16A4 | **Consolidate.** The upstream patch already lets the base rifle mount `Underbarrel_UBGL_Frag`. |
| `CE_Gun_AKMGL` (CE Attachments) | `CE_Gun_AKM` (CE Guns) | **Consolidate when CE Guns is active.** Needs a new GP-25 part. |
| `CE_Gun_AK74GL` (CE Armory) | None in CE or its add-ons. The AK-12 and AKS-74U are different rifles. | **Keep.** Give it sight, muzzle and side-device mounts, like the other fixed-launcher rifles. Reconsider if a plain AK-74 is added. |
| KSG, LeMat, Double Badger, Savage 2400, TP-82 | None | **Keep.** The second tube or barrel is part of the gun. |
| `CE_Gun_BAR` (CE Armory) | None | **Keep.** CE uses its underbarrel component to switch the rate of fire, with one shared magazine. |
| AKMS-U, AKS-74U, Micro Uzi, RPK-16, MosqueFAL, sawed-off shotgun and similar relatives | A related model | **Keep.** Barrel, receiver, action or caliber differ, and custom receiver and barrel artwork is outside the roadmap. |

Nine weapons in CE and the three add-ons use the CE underbarrel component. The table covers all nine.

Several weapons are described as having a scope, including the Hecate II, M1903, Henry Big Boy, SRS, Tac-50, Kord and Carl Gustaf. They have no scopeless twin, so there is nothing to consolidate. If the scope is drawn into the sprite, leave out the sight mount so that a second optic cannot overlap it. Check each sprite when its patch is written.

## Evidence for the two consolidations

Values come from the installed definitions on 2026-12-26 (CE 17.8.0.0, CE Attachments 7275bf5, CE Guns 1fe6095). None of this has been checked in the game.

| M16A4 | Base + `Underbarrel_UBGL_Frag` | `CE_Gun_M16A4GL` |
| --- | --- | --- |
| Mass | 3.26 + 1.36 = 4.62 | 4.62 |
| Bulk | 10.03 + 1.47 = 11.50 | 11.50 |
| Recoil | 1.50 × 0.84 = 1.26 | 1.26 |
| Launcher ammo, range, warmup | 40x46 mm, 35, 0.55 | Same |
| Launcher magazine, reload, recoil, projectile | 1, 3 s, 2.51, 40x46 mm HE | Same |
| Rifle sway, spread, cooldown, warmup, range | 1.33, 0.07, 0.36, 1.1, 55 | Same |
| Ticks between burst shots | 4 | 6 |
| Steel / components / chemfuel | 85 / 7 / 10 | 75 / 7 / 15 |
| Launcher shot spread | 0.16 override | Rifle's 0.07 |
| Launcher's default NPC aim mode | Snapshot | Aimed shot |
| Work to make | 30000, plus fitting the part | 32000 |
| Research | Precision rifling, plus mortars for the part | Precision rifling |

The table was rechecked against the installed definitions before implementation. The first version left out chemfuel, work, research and the aim mode.

Accept the differences from the rate of fire down. The base rifle keeps CE's own rate of fire, and the part keeps its upstream price, spread and research. NPCs never select the launcher (see [NPCs](#npcs)), so its default aim mode does not matter to them. The research requirement is the one change a player will notice: a launcher rifle now needs mortars.

| AKM | `CE_Gun_AKM` | `CE_Gun_AKMGL` | GP-25 part |
| --- | --- | --- | --- |
| Mass | 3.30 | 4.80 | +1.50 |
| Bulk | 8.80 | 12.03 | +3.23 |
| Sway | 1.21 | 1.36 | +0.15 |
| Recoil | 1.87 | 1.55 | about −0.17 (factor) |
| Steel / components | 45 / 5 | 75 / 7 | 30 / 2 |
| Cooldown | 0.37 | 0.36 | None |
| Work to make | 27000 | 28000 | Fitting the part |
| Research | Precision rifling | Precision rifling | Mortars |

The rifle's shot spread is 0.09 in both definitions, so the launcher needs no override to match. The last three rows are accepted. The part requires mortars because `Underbarrel_UBGL_Frag` does.

The AKM and AKM-GL sprites have the same outline apart from the launcher.

## NPCs

MW2 applies a `GunsmithPresetDef` when a non-player pawn first equips a weapon. It picks evenly among the presets whose `weaponTags` match the pawn kind. Each base rifle gets one preset without parts and one with the launcher.

| Preset pair | Loaded when |
| --- | --- |
| `Gun_AssaultRifle` | CE Attachments is active |
| `CE_Gun_AKM` | CE Guns and CE Attachments are both active |

These are the only setups where the fixed variant could appear next to its base rifle. The launcher presets carry the fixed variant's weapon tags. The presets set no custom name, because MW2 would keep it after the launcher is removed.

### How often the launcher appears

RimWorld picks a pawn's weapon by tag, price limit and price-weighted chance. The estimate below uses the installed definitions, before other mods and without weapons made of a chosen material. Prices are 386 for the M16A4, 516 for the M16A4-GL, 355 for the AKM and 479 for the AKM-GL.

| Pawn kinds (weapon budget) | M16A4-GL share of the pair | AKM-GL share of the pair | With presets |
| --- | --- | --- | --- |
| Mercenary gunners, Traders Guild gunners (330-650) | 35% | 38% | 50% |
| Ancient soldiers (300-900) | 46% | 47% | 50% |
| Elites, bosses, sanguophages and thralls (500 or more) | 57% | 57% | 50% |
| Town guards (250-400) | 0% | 0% | 50% |

Equal odds stay within 15 points of the original wherever the fixed variant could appear, so the presets need no weighting. Town guards could not afford a launcher rifle before. They now get one in half of the cases where they carry the base rifle, which is about 1% of guards for the M16A4 and 2% for the AKM. Presets have no price limit, so this cannot be prevented without also taking the launcher from mercenary gunners, who share the `Gun` tag.

Removing the fixed variants also removes their own chance of being picked. With both add-ons, an elite carries an M16A4 of either kind in about 6% of cases instead of 12%, and an AKM of either kind in about 5% instead of 11%. Other weapons fill the gap. For gunners the drop is from 5% to 3% and from 6% to 4%. Raising the base rifles' `generateCommonality` would restore the total, but it would also hand more of them to guards who never carried the fixed variants. Leave it unchanged unless playtesting shows a problem.

### Ammunition and firing

From the CE and MW2 code, a fixed variant and a fitted base rifle behave the same for NPCs:

1. The rifle is equipped, and the preset attaches the launcher. The launcher's magazine is empty.
2. CE then loads the rifle's own magazine and adds spare ammunition for the selected barrel only. It gives no grenades.
3. Only the player's gizmo switches barrels during play. No NPC code does, so NPCs fire the rifle and never the launcher.

A captured rifle therefore comes with an empty launcher, as before.

MW2 marks a weapon as equipped only once a pawn has held it. If an enemy is the first to pick up a rifle that was customized at the workbench but never carried, the preset replaces its parts. This is how MW2 treats every weapon with presets. It now applies to these two rifles as well.

## Ammunition for the GP-25

CE makes ammunition craftable and tradable only when a weapon definition uses it. The fixed AKM-GL is the only installed weapon that uses 40x53 mm VOG-25. With CE Guns but not CE Attachments, a GP-25 would have had no ammunition. The integration code now also reports the launcher ammunition of MW2 parts to CE.

## Implementation

1. **M16A4.** No new part is needed. Verify the upstream mount and launcher against the table, then retire the fixed variant.
2. **GP-25 part.** Add `Underbarrel_GP25` using the CE launcher values from `CE_Gun_AKMGL`: `AmmoSet_40x53mmVOG25Grenade`, magazine 1, range 40, warmup 1.1, recoil 2.71. Start with MW2's launcher texture, then judge whether it needs its own artwork.
3. **AK mount.** Add a `MountUnderbarrel_AK` that accepts the GP-25 and adapts to `MountUnderbarrel_Mid` for grips and the bipod. This keeps the M203-style launcher off AK rifles. Use it on `CE_Gun_AKM`, with the empty CE underbarrel and `MW2CE_noBipod` components that the upstream rifles use.
4. **NPCs.** Add the presets described [above](#npcs).
5. **Retirement patch.** For the fixed variant, remove the recipe, the pawn weapon tags and the reward tags, and stop traders from stocking it while keeping it sellable. Make the AKM-GL patch conditional on `CE_Gun_AKM` being defined.

Keep the part and mount in the CE Guns content, and the retirement patches in the CE Attachments content.

## Parity checks before retirement

- [ ] Fitting and removing the launcher at the workbench updates the sprite, stats and fire modes. Removal leaves only the rifle's own modes.
- [ ] Both barrels fire, switch and reload. Opening the workbench returns ammunition from both.
- [ ] Ammo type, counts, the selected barrel and the part survive save/load.
- [ ] NPCs can spawn with the fitted rifle and use it without errors.
- [ ] The fixed variant no longer appears in crafting, new traders, rewards or new pawns. One from an older save still loads, fires and opens at the workbench.
- [ ] With CE Attachments but not CE Guns, the AKM-GL remains fully available.

If a rifle fails, keep its fixed variant available and record the reason.

## Order

1. Finish the phase 2 foundation. Its AKM pilot leaves out the underbarrel slot.
2. Add the 15 ordinary CE Guns weapons. The user moved them ahead of the consolidations. They use existing MW2 mounts, except that the AKMS-U gets no underbarrel slot yet.
3. Run the in-game tests for the Phase 1 weapons, the AKM and the 15 weapons. Done on 2026-12-26; see the [results](../issue_2/03-in-game-results.md).
4. Implement both consolidations. Decide then whether the AKMS-U also uses `MountUnderbarrel_AK`.
5. Add the remaining 12 CE Guns weapons, which need special handling.
6. In phase 3, apply the table to the AK-74 + GP-25 and the BAR. For any newly found weapon, apply the three conditions above.

The roadmap still covers 82 weapons. Retired variants stay supported.
