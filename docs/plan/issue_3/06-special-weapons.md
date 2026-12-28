# CE Armory special weapons

> **Changed on 2026-12-28:** the slot layout now follows the upstream repository, and the disposable launchers (M72, AT4) have no slots any more. `CompM72StackCompatibility` and the muzzle mount without a bayonet were removed. The text below describes the earlier state.

Batch 4 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to the BAR, AT4, Carl Gustaf, LAS-40C and Kord. It also records why the hand mortar and the wall gun get none. No part, artwork or balance value was added.

All five weapons were tested in the game and passed. One small defect in the stack handling was found and fixed. See [In-game results](#in-game-results). The sections before that come from the definitions, the decompiled assemblies, the static checks and a test program that runs the code outside the game.

Started 2026-12-26 22:09, static work finished 22:21, game tests from 22:51 to 23:19 (UTC+9).

## Slots

| Weapon | Own size | Sight | Muzzle | Side device sits on | Underbarrel | Special |
| --- | --- | --- | --- | --- | --- | --- |
| BAR | 1.1 | `Long` on the receiver | `Assault` | Wooden forend | `Short`, grips only | C# fix for the slow mode |
| AT4 | 1 (not set) | `Mid`, between the folding sights | None | Tube, behind the rear sight | None | Stack limit 1 |
| Carl Gustaf | 1.3 | None. Sight unit is drawn | None | Tube, below the carrying handle | None. Three grips are drawn | None |
| LAS-40C | 1.03 | None. Optic is drawn | None. It would replace the laser sound | Handguard | None. Foregrip is drawn | None |
| Kord | 1.25 | None. Scope is drawn | None, like the MW2 LMG | Barrel jacket, rotated by −45° | None. CE already gives it a bipod | Rotated part |

Parts are drawn at 0.75, and the canvas is twice the weapon's own size. Three side devices moved from the prototype positions: on the BAR from the end of the forend onto the wood, on the AT4 away from the trigger lever, and on the Kord away from the carrying handle.

## BAR

CE treats the slow rate of fire as a second barrel that shares the magazine (`oneAmmoHolder`). Before this change, that mode used CE's unmodified settings, so range, warmup and sound ignored the fitted parts.

### How the fix works

`RefleshParts` in [MW2CE_BreakpointActions.cs](../../../MW2Patch_CombatExtended/MW2CE_BreakpointActions.cs) runs whenever the parts change and after a save is loaded. For a weapon with `oneAmmoHolder`, it now does the following:

1. Copy the slow mode's settings from the definition.
2. Apply the fitted parts' verb changes to the copy, in the order that MW2 uses.
3. Give the copy to this one weapon.

CE reads the weapon's own settings each time it switches modes, so it picks up the copy by itself. The plan expected an extra step after switching, and that was not needed. CE's tooltip and info card read the same settings, so they should show the changed values too. The game test did not read either of them.

- **No accumulation.** Every copy starts from the definition. The definition is never changed.
- **No parts, no copy.** Without a part that changes the verb, the weapon uses CE's own settings again.
- **Burst and rate of fire.** The slow mode keeps its 6 rounds and 12 ticks. No part that fits the BAR changes these values.

### Which weapons it can affect

A weapon must have an MW2 component and a CE second barrel with `oneAmmoHolder` in its own definition. In this package, that is only the BAR. The launcher rifles and barrels that a part adds do not take the new path. The KSG was added later: its second magazine feeds the same barrel, so `shared_barrel` in the weapon table marks it with `SharedBarrelExtension`. CE's compatibility patches set `oneAmmoHolder` on many weapons from other mods. If one of them gets MW2 slots later, the fix will apply to it as well.

### Values (calculated)

Range is in cells and warmup in seconds. Both modes now have the same values.

| Parts | Range | Warmup |
| --- | --- | --- |
| None | 59 | 1.10 |
| Ultratech FCS | 67 | 1.25 |
| Sniper scope | 62 | 1.20 |
| `Sight_UltPS` | 65 | 1.10 |
| Suppressor, with its own sound | 59 | 1.20 |
| Muzzle brake | 58 | 1.30 |
| Laser | 59 | 1.05 |

### Ammunition

- **Workbench.** Opening it switches to the slow mode, unloads, switches to the fast mode and unloads again. Both modes use one magazine, so the first unload returns every round and the second finds nothing. The weapon is always in fast mode afterwards.
- **Existing CE behavior.** Saving in slow mode stores the round count for both modes. After switching to the fast mode, CE counts those rounds twice in the weapon's mass and bulk. No round is added. This happens without this patch, so it was left alone.

## AT4

The table sets `single_item`, which gives it the M72's solution: a stack limit of 1 and `CompM72StackCompatibility`. Despite its name, the component contains nothing specific to the M72, and no Harmony patch refers to it. The plan expected a patch written by hand, but the generator now covers it.

| Case | What the source shows |
| --- | --- |
| Old stack on the ground | When the save loads, the original item keeps one launcher. The others become separate items nearby. |
| Old stack in an inventory | The same, but the others go into the same container. |
| Trade ship or trader caravan | The trader may still offer several as one item. On delivery, RimWorld places them one by one. |
| Bought by a caravan on the world map | They stay one oversized item in the inventory until they are dropped or the save is loaded. CE takes one from it when a pawn equips a launcher. |

The M72 passed the first two cases [in the game](../issue_8/01-dual-version.md#m72-stacks-and-ce-component-refresh). Other containers were not tested there. `Verb_ShootCEOneUse` destroys the whole equipped item, so firing from an oversized stack would lose the others. The equip paths that were read all take a single launcher, and the [game test](#at4-counts) confirmed it.

A settlement also loads its unsold stock. RimWorld restores that list without its owner, so the component found nowhere to put the surplus, logged a warning and left the stack as it was. No launcher was lost. `TryStoreLauncher` in [CompM72StackCompatibility.cs](../../../MW2Patch_CombatExtended/CompM72StackCompatibility.cs) now puts them back into the same list. The M72 uses the same code, but only the AT4 was tested in a settlement.

## Carl Gustaf and LAS-40C

The side devices change only warmup, and only the lasers do that (−0.05 seconds). They leave ammunition, minimum range, projectile, beam and sound alone. The checker also confirms that the patch leaves the verb and the ammunition component unchanged.

## Kord

The sprite points up and to the right, and CE turns it back with an `equippedAngleOffset` of 45. The new `rotation` field turns the parts by the opposite angle, −45.

- **Direction.** A positive MW2 rotation is clockwise, so −45 lines the part up with the barrel. The preview uses the same direction.
- **Position.** MW2 does not rotate the offset of a mount on the weapon itself, so `at` stays a position on the sprite. The part and its adapter share the position and angle.
- **In the hand, on the ground and in the workbench.** MW2 draws the weapon and its parts into one picture first. The game then turns or mirrors the whole picture, so the parts follow in every direction. The workbench window shows the weapon diagonally.

The generator accepts `rotation` only with muzzle and side slots, because a sight or underbarrel rail would also need its height turned.

## Weapons without slots

These are medieval flintlocks, so the [reasons for CE's own flintlocks](../issue_2/05-special-guns.md#flintlocks) apply. MW2's sights, muzzle parts, lasers and flashlights belong to a later technology level.

- **Hand mortar** (`CE_Gun_HandMortar`): like the blunderbuss, it has a full stock, and no MW2 muzzle part fits the wide barrel.
- **Wall gun** (`CE_Gun_WallGun`): like the musket, it is drawn diagonally with a full stock and a bayonet. Its `Bipod_ATR` tag already gives it a CE bipod.

## Recoil (calculated)

| Weapon | Recoil | Lowest | Parts for the lowest |
| --- | --- | --- | --- |
| BAR | 1.57 | 1.26 (×0.80) | Muzzle brake, vertical grip |
| LAS-40C | 0.01 | 0.01 | None |
| Kord | 1.76 | 1.76 | None |

No part raises recoil. The BAR's recoil is a stat, so it is the same in both modes. The AT4 and Carl Gustaf define no recoil and take no part that changes it.

The Kord always has its CE bipod closed or deployed, unless bipod mechanics are off:

| Kord | Definition | Closed | Deployed |
| --- | --- | --- | --- |
| Range | 75 | 75 | 80 |
| Warmup | 1.4 | 2.940 | 1.190 |
| Warmup with a laser | 1.35 | 2.835 | 1.148 |
| Recoil | 1.76 | 3.080 | 1.584 |
| Sway | 3.19 | 5.104 | 1.595 |

## Static results

Checked on 2026-12-26 with RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Armory 17.2.2.0 and the installed CE Guns, CE Attachments and ModularWeapons 2.

- The Release build finished with no warnings or errors.
- `generate_weapons.py --check` passed with 77 weapons. No existing generated patch changed.
- `check_package.py` passed in all eight configurations.
- Without CE Armory, the package loads the same definitions and patch operations as the one from `a658c9a`. Only the DLL differs.

| Add-ons | Without CE Armory | With CE Armory |
| --- | --- | --- |
| None | 3 | 45 |
| CE Attachments | 10 | 52 |
| CE Guns | 29 | 71 |
| Both | 36 | 78 |

The preview drew 38 single-part variants: 18 on the BAR, 11 on the AT4 and 3 on each of the others. All were inspected by eye, enlarged, and no layer was disconnected. Combinations of parts were not drawn. A weapon with rotated parts gets a taller cell, and all 73 older sheets stayed byte-identical.

### New checker rules

- Only the M72 and AT4 may change their stack limit. It must be 1, and exactly one component must split old stacks. No other weapon may have that component.
- Every part must be rotated by the opposite of the weapon's own `equippedAngleOffset`, or not at all if the definition sets none.

Ten packages with one deliberate error each were rejected with the expected message:

| Weapon | Errors |
| --- | --- |
| AT4 | No component. Old stack limit. Stack limit of 2 |
| M72 | No component. Stack limit of 10 |
| BAR | Changed stack limit |
| Carl Gustaf | Stack component added |
| Kord | No rotation. Rotation in the wrong direction |
| LAS-40C | Rotated part |

### Test program for the C# change

A small program outside the repository loaded the built DLL with the real RimWorld, CE and MW2 assemblies and ran the mode switch, part refresh, load and workbench code.

- **BAR:** all 57 checks passed. They cover fitting and removing parts in either mode, repeated switching and refreshing, loading in slow mode, two differently fitted BARs side by side, and an unchanged definition.
- **Workbench:** with 0, 7 and 20 rounds in either mode, it returned exactly the loaded rounds to the pawn's inventory. Opening it again returned nothing.
- **Previous DLL:** 8 of the 57 checks failed, all in slow mode, as expected.
- **Other weapons:** a stand-in for the KSG and one for a launcher rifle gave identical output with both DLLs.

It cannot prove firing, sounds, drawing, the workbench window or a real save file. The weapon definitions were written by hand with the real values. The stat system, item IDs and inventory updates were replaced or skipped.

## In-game results

Tested on 2026-12-26 on RimWorld 1.7.5041 rev1065 with Combat Extended 17.8.0.0, ModularWeapons 2 and CE Armory, in a separate save folder and with a temporary test mod that is not part of the package. The final package has the SHA-256 `df1fbac74e6a6214652ae76e2f34f2e1fce0553268aa1ce4a0416132aa2a997a`. The first AT4 runs used the package from `badd3da`. After the stack fix they were repeated, and all results below come from the final package. KSG and SIG MCX were tested with all three add-ons. The [final check](07-final-check.md) covers the five weapons with the other add-ons.

**Every check passed after the fix.**

| Check | Result |
| --- | --- |
| Startup | No errors from this patch |
| Parts | Every part fits and comes off, and the values return. Placement was inspected in the workbench window, on the ground and in the hand |
| BAR, both modes | Range, warmup and sound match the table above in both modes, for no part, single parts and combinations |
| BAR, bursts | 5 rounds with an interval of 7 ticks in fast mode, 6 rounds with 12 ticks in slow mode, whichever parts are fitted |
| BAR, recoil when firing | The same in both modes: 1.57 plain, 1.33 with a brake, 1.26 with a brake and grip |
| BAR, fitting and removing | Done in each mode, followed by several switches. The mode stays, and the values return to 59 and 1.1 |
| BAR, workbench | Empty, partial and full magazines in each mode return exactly the loaded rounds once. The weapon is in fast mode afterwards |
| BAR, restart | Weapons saved in slow and in fast mode, with 7 and 20 rounds and with different parts, kept mode, parts and rounds. All fired, switched and reloaded |
| Two BARs | Different parts on two weapons did not affect each other or a third one without parts |
| KSG and SIG MCX | Both barrels switched, fired and reloaded with parts fitted. The workbench returned the rounds of each barrel once |
| Kord bipod | Range, warmup, recoil and sway match the table above, closed and deployed, with and without a laser |
| Kord side device | Lies along the barrel in all four directions, on the ground at several angles and in the workbench window |
| Carl Gustaf | Both ammunition types reload and fire. A target at 7 cells is refused, and one at 8 is accepted, with and without a side device |
| LAS-40C | Same projectile, sound and recoil with each side device. Damage was equal at 8, 25 and 45 cells: 15.14, 9.53 and 6.17. The beam looks the same |
| Restart | All five kept their parts and ammunition, and the Kord its open bipod |
| Hand mortar and wall gun | The workbench shows the usual "cannot be customized" message. Both reload and fire |

The first two shots of a BAR burst are 6 or 11 ticks apart instead of 7 or 12. The intervals are the same without this patch.

### AT4 counts

The launchers were counted on the map, in the hands, in inventories, on corpses, in caravans, in drop pods and with traders. **None was lost or duplicated in any case, and each shot used up exactly one.**

| Case | Before | After |
| --- | --- | --- |
| Save from `a658c9a` with stacks of 10 on the ground, on a shelf and in a walled cell, in two pawns' and a pack animal's inventory, on a corpse, in a pawn's arms, in one hand and in a caravan | 115 | 115 single launchers after loading, after 600 ticks, and after saving and loading again |
| Three fired from an inventory, two from the ground and one from the caravan, from that save. The test itself also deleted one | 115 | 108 |
| Seven bought from a trade ship | 7 | 7 separate launchers from the drop pods |
| Six bought from a visiting trader | 6 | 6 separate launchers |
| Six bought by a caravan in a settlement | 6 | One item of six in the inventory. See the next table |
| Five in an inventory and six in a caravan, both as one item, saved and restarted | 11 | 11 single launchers |
| Seven unsold launchers in the settlement, saved and restarted | 7 | 7 single launchers, no warning. Four of them could be bought |

The oversized item from a settlement was used in every way that was found:

| Action | Result |
| --- | --- |
| Equip from the caravan's gear tab, put away and take again | One in the hand, five left |
| Enter a map, then equip from the inventory tab, by the equip job or by CE's own weapon switch | One in the hand, five left |
| Fire with the rest in the inventory | One used. CE equips the next one by itself, until all six are fired |
| Drop it, drop everything on entering a map, or let the carrier die and be stripped | Six separate launchers on the ground |
| Unload by the carrier, or by a colonist from a pack animal | Six separate launchers in the storage zone. One trip carries all six |
| Pick up from the ground and fire | One used, five left |
| Move to another carrier, or sell two back | The counts add up |

A pawn with CE's default loadout unloads nothing on its own. This is how CE works, and it also applies to other items.

Plain and fitted launchers stayed separate when dropped, hauled and carried. Firing used up only the one in the hand.

### Failures and causes

One failure came from the mod:

- **Settlement stock:** after a restart, the log said that the launchers in a loaded stack could not be separated. The save showed that this was the unsold stock of a settlement. The cause and the fix are described [above](#at4).

The others came from the test:

- **Trade ship:** the first count included three launchers that were still on the ship.
- **Unloading:** the test pawn had the default loadout, so CE left everything in its inventory. For the pack animal, the test itself kept interrupting the colonist's work.
- **BAR burst:** the test expected the same interval for every shot. The BAR without this patch also starts with a shorter one.
- **BAR parts:** one combination used an angled grip that the BAR does not accept.
- **LAS-40C projectile:** the test looked for projectiles after each tick, when the beam was already gone. It now records them when they are fired.

### Not tested

- Oversized AT4 items in transport pods or shuttles, and launchers carried by other factions' caravans.
- M72 stacks in a settlement's stock.
- Sounds were identified by name. Nobody listened to them.
- Every pair of parts, long play, other mods and multiplayer.
