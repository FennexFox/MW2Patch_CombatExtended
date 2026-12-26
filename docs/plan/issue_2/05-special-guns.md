# Special CE Guns weapons

This slice of [issue #2](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/2) covers the last 12 weapons. Ten receive workbench slots. The flintlock blunderbuss and musket receive none, because no MW2 part suits them. No part, artwork, mount or balance value was added.

All ten were tested in the game, and no defect was found. See [In-game results](#in-game-results). The sections before that come from the definitions, the decompiled assemblies and the static checks.

## Slots

| Weapon | Muzzle mount | Side device | Stock mount | Own size | Part scale |
| --- | --- | --- | --- | --- | --- |
| Flintlock pistol | None | No | Pistol | 0.85 | 1 |
| Flintlock blunderbuss | None | No | None | 0.95 | Not patched |
| Flintlock musket | None | No | None | 1.3 | Not patched |
| RPG-7 | None | Yes | None | 1.45 | 0.75 |
| Milkor MGL | None | Yes | None | 0.9 | 0.75 |
| Charge pistol | Pistol | Yes | None | 1.15 | 0.75 |
| Charge shotgun | Shotgun | Yes | None | 1.15 | 0.75 |
| Charge SMG | Pistol | Yes | None | 0.9 | 0.75 |
| Charge sniper rifle | Assault | Yes | None | 1.3 | 0.75 |
| Charge LMG | None | Yes | None | 1.25 | 0.75 |
| Charge anti-materiel rifle | None | Yes | None | 1.6 | 0.75 |
| Flamethrower | None | Yes | None | 1 (not set) | 0.75 |

None of them has a sight or underbarrel slot. The canvas is twice the weapon's own size, as on every other weapon. The RPG-7 writes its size as a single number, which the patch replaces in the same way.

### Flintlocks

These are medieval weapons that need only CE's gunpowder research. MW2's suppressors, compensators, lasers, flashlights and most sights need industrial research or components, so they are left out.

- **Pistol:** the wooden and wire pistol stocks need 15 steel and no research. Detachable shoulder stocks also existed for flintlock pistols. MW2 has no mount for the wooden stock alone, so the wire stock comes with it. The spike bayonet would also need no research, but its mount accepts the compensator.
- **Blunderbuss:** it already has a full stock, and no MW2 muzzle part fits the flared barrel.
- **Musket:** its sprite and its melee attacks already include a bayonet, which was the one suitable part. The sprite is also drawn diagonally.

The stocks add 4 (wire) or 6 (wood) to the pistol's range of 12, the same bonus as on MW2's revolver and autopistol. With the wooden stock it reaches 18, which is more than the blunderbuss at 16. See [Decision for review](#decision-for-review).

### Launchers and flamethrower

- **RPG-7:** the sprite shows a scope, and CE's sight efficiency of 2.16 already includes one. The rocket fills the muzzle, and the two grips take the underside. The side device sits on the tube between the scope and the rocket.
- **Milkor MGL:** the sprite shows a sight and a foregrip. No MW2 muzzle part is made for a 40mm barrel.
- **Flamethrower:** the fuel tanks take the top and bottom, and there is a foregrip. A muzzle part would block the igniter, and a suppressor would replace the sound of the flame. The side device sits on the tube behind the nozzle.

### Charge weapons

The upstream patch removes MW2's sight and underbarrel slots from the vanilla charge rifle when CE is loaded. It keeps the muzzle and side device. These weapons follow the same rule.

- **Sights:** every sprite shows a built-in sight or scope. The sight efficiency is 2.6 on the sniper rifle, 3.2 on the anti-materiel rifle, 0.8 on the pistol and 1.1 on the rest.
- **Muzzle:** the vanilla charge rifle accepts a suppressor and muzzle brake, so charged ammunition does not rule them out. The pistol and SMG share a pistol cartridge and take the pistol parts, as MW2's heavy SMG does. The LMG has no muzzle slot, like the other machine guns. MW2's parts are made for rifle calibers, so the 12x72mm anti-materiel rifle has none either.
- **Underbarrel:** the sniper rifle, LMG and anti-materiel rifle have a `Bipod_` tag, and their sprites show the bipod. The SMG's foregrip is part of its body, the shotgun's forend has a hand stop, and the pistol's trigger guard fills the space.
- **Part scale:** the charge pistol covers less than half of its texture, so its parts use 0.75 instead of the handgun scale of 1.

## Behavior found in the source

- **Ammo and reloading.** No part on these weapons carries a CE ammo, fire-mode, bipod or underbarrel extension. `RefleshParts` therefore keeps CE's own ammo and fire-mode settings, including one-at-a-time reloading on the Milkor and charge shotgun, and their magazine sizes and burst counts.
- **Opening the workbench.** The patch calls CE's `TryUnload` with its force option. Without that option, CE does not unload a weapon that reloads one round at a time.
- **Firing.** MW2 copies the whole verb and then changes only warmup, range, burst count, burst interval, sound and projectile. On these weapons, parts change only warmup, range and the firing sound. The projectile, burst, minimum range, location targeting, warmup effect and aiming sound stay the same. The pistol and rifle suppressors are the only parts that replace a firing sound. The shotgun suppressor does not, as on other shotguns.
- **Side devices.** They add no sound, projectile or ammo change. Lasers reduce warmup by 0.05 seconds. The flashlight's blinding effect needs a target within 10 cells. The flamethrower's range is 3 to 11 and the launchers' minimum range is 5, so it can apply to all three.
- **RPG-7.** The definition has no `recoilAmount`, so its recoil and `Recoil` stat are 0. No available part changes recoil. The weapon definition and CE's code contain no back-blast behavior. The rocket is part of the sprite and stays visible after firing, as it does without this patch.
- **Milkor casings.** CE drops six casings on reloading through a draw extension, which the patch does not change.
- **Bipods.** The three weapons with a `Bipod_` tag get CE's component at startup. They use the bipod code already tested on the Hecate II, M60 and PKM. The sniper rifle's DMR category is new for a native bipod here.
- **Tooltip bugs.** The two deferred bugs concern magazine size and burst count in part descriptions. No part on these weapons changes either, so they do not appear. Both were fixed later.

## Recoil (calculated)

The method is described in [Part recoil](04-part-recoil.md). Values are without a deployed bipod.

| Weapon | No parts | Lowest | Part for the lowest |
| --- | --- | --- | --- |
| Flintlock pistol | 3.59 | 2.69 (×0.75) | wooden pistol stock |
| Charge pistol | 2.33 | 1.98 (×0.85) | pistol compensator |
| Charge shotgun | 2.68 | 2.28 (×0.85) | shotgun compensator |
| Charge SMG | 1.39 | 1.18 (×0.85) | pistol compensator |
| Charge sniper rifle | 1.82 | 1.55 (×0.85) | muzzle brake |

No part raises recoil. A deployed bipod multiplies the sniper rifle's value by 0.7, so the lowest is 1.08. CE applies recoil only from the second shot of a burst. Of these five, only the SMG fires bursts, so on the others the change affects the visible kick but not the aim. The other weapons take no part that affects recoil.

## Static results

Checked on 2026-12-26 with RimWorld 1.7.5041 rev1065, CE 17.8.0.0 and the installed CE Guns and CE Attachments.

- `generate_weapons.py --check` passed with 35 weapons. No existing patch changed. The generator gained a `stock` slot for the flintlock pistol.
- The Release build finished with no warnings or errors.
- `check_package.py` passed with 3 weapons for CE alone, 10 with CE Attachments, 29 with CE Guns and 36 with both. The checker did not need a new rule, because it already compares ammo, fire-mode and verb data, canvas size, mounts, textures and bipods.
- The preview drew 40 single-part variants on the ten weapons, with no disconnected layers. All were inspected by eye. The RPG-7's side device was moved back to keep the flashlight off the rocket.

## In-game results

Tested on 2026-12-26 with RimWorld 1.7.5041 rev1065, Combat Extended 17.8.0.0, Harmony 3.0.5.0, ModularWeapons 2 (Workshop 3497834944), Combat Extended Attachments (3565026147) and Combat Extended Guns (3565025938). Biotech and Odyssey were on. The package was built from `eab2339`, with SHA-256 `260587f8ef2fec2a6cf5e4433ebd8a4434439a478f0ae2ca4cfb83e66ef61abb`.

A temporary test mod fitted the parts by code and read the values, sounds and ammunition from the running game. **No defect was found in the mod, and no patch was changed.**

- [x] **Parts.** Every part was fitted and removed on all ten weapons. Mass, range, warmup, sound and recoil were correct and returned to the original values. The parts sit correctly on the sprites on the ground, in the hand and in the workbench window. Icons keep their size.
- [x] **Firing.** Each weapon fired in every fire mode with each part, using the expected projectile and number of shots: 6 and 3 on the SMG, 10 and 5 on the LMG, 20 and 10 on the flamethrower. Every ammunition type that was loaded fired.
- [x] **Workbench ammunition.** Every weapon returned its exact partial load once: for example 3 grenades from the Milkor, 6 shells from the charge shotgun and 1 rocket from the RPG-7. Closing and reopening the window returned nothing more.
- [x] **Milkor MGL and charge shotgun.** Both reloaded one round at a time. An interrupted reload kept its rounds and then continued. Changing ammunition returned the old rounds and loaded the new type one at a time. The Milkor dropped six casings on each reload. Results were the same with parts fitted.
- [x] **RPG-7.** Recoil stayed 0 and minimum range 5 with every side device. All three rocket types fired.
- [x] **Flamethrower.** The flame sound, aiming sound and warmup effect stayed with every side device. Napalm and prometheum fired.
- [x] **Suppressors.** The firing sound changed on the pistol, SMG and sniper rifle, but not on the shotgun. Removing the part restored it.
- [x] **Bipods.** On the sniper rifle, LMG and anti-materiel rifle, deploying and closing changed recoil, warmup and range once. This also held after firing, moving, dropping and picking up. A deployed bipod stayed deployed after loading a save.
- [x] **Flashlight.** The beam appeared while aiming on the flamethrower, RPG-7, Milkor and charge pistol. A target 8 cells away was blinded. One 13 cells away was not, on the three weapons that reach that far.
- [x] **Flintlock pistol.** Range was 12, then 16 with the wire stock and 18 with the wooden stock, and 12 again after removal. With the stocks it could aim at targets 15 and 17 cells away, which it could not do without them. It reloaded after each shot.
- [x] **Blunderbuss and musket.** They fired and reloaded. The workbench shows its usual "cannot be customized" message without an error.
- [x] **Saves.** 36 weapons kept their parts, partial loads and bipods after a full restart, and then fired, reloaded and opened at the workbench.
- [x] **Saves from before this change.** A save made with the earlier package, `074a052`, held 36 copies of the 12 weapons, most of them partly loaded. All kept their ammunition. They fired and reloaded, and the ten supported weapons accepted parts.
- [x] **Add-ons.** With CE Guns alone, parts, firing, reloading, the workbench and saves passed on every weapon. With CE Attachments alone and with no add-on, the game started without errors from these weapons.
- [x] **Earlier weapons.** The AKM, KSG, M249 and M16A4 passed a short check of parts, workbench and firing.

### Recoil (measured)

These values were read from CE's firing code during real shots, without a deployed bipod.

| Weapon | No parts | Lowest |
| --- | --- | --- |
| Flintlock pistol | 3.59 | 2.693 |
| Charge pistol | 2.33 | 1.981 |
| Charge shotgun | 2.68 | 2.278 |
| Charge SMG | 1.39 | 1.182 |
| Charge sniper rifle | 1.82 | 1.547 |

All match the calculated table. The sniper rifle with a muzzle brake and deployed bipod measured 1.083. The LMG measured 2.10 with its bipod closed and 1.26 deployed, and the anti-materiel rifle 3.99 and 2.26.

### NPCs and battles

- 1,050 generated pawns produced all 12 weapons without errors. None of the weapons had parts, because no NPC preset was added for them.
- In three battles, 12 enemies with fitted weapons attacked 12 colonists, and no error appeared. Two used all ten weapons and one used mostly RPG-7s and anti-materiel rifles. Each weapon fired in at least one battle.
- The RPG-7 fires rarely. In the first battle its single user did not fire before the fight ended. In the third, four users fired 8 rockets, against 4 with the earlier package. This change is therefore not the cause.

### Failures and causes

All failures came from the test, and the affected checks passed when repeated:

- CE puts a weapon away when it is empty and the pawn has no ammunition. The test expected it to stay in the hand.
- The test left ammunition over from an earlier step and counted it.
- The test took sparks from a fire for the flamethrower's own projectile and stopped too early.
- The test required one RPG-7 user to fire in a short battle.

The first launches also logged one error about two installed copies of an unrelated mod. MW2 logged its `job.placedThings is null` warning when parts were removed at the workbench. It also did so in earlier tests with other weapons.

### Not tested

- Fitting parts with mouse clicks.
- Bioferrite fuel, because Anomaly was off.
- How the sounds are heard. The test confirmed which sounds the game started, with the volume at 0.
- Long play sessions, storyteller raids and other mods.

## Notes for the CE Armory estimate

[Issue #2](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/2) asks for the exceptions found here, to revise the estimate for the 44 CE Armory weapons.

| Kind | Weapons | Extra work |
| --- | --- | --- |
| No suitable part | Flintlock blunderbuss and musket | A decision and a note, no patch |
| Unusual slot | Flintlock pistol | A new `stock` slot in the generator |
| Slots limited by the sprite or function | RPG-7, Milkor MGL, flamethrower, six charge weapons | A decision for each weapon |
| Special behavior to test | RPG-7, Milkor MGL, charge shotgun, flamethrower | Extra game checks, no code |
| Native bipod | Charge sniper rifle, LMG and anti-materiel rifle | Bipod checks, no code |

None of the 12 needed C# code, a new part or artwork. The two launcher rifles in [issue #6](../issue_6/01-integrated-variants.md) needed all three between them. For CE Armory, a weapon with a built-in launcher or no matching part is therefore the main risk to the estimate, not reloading or ammunition.

All game runs for this document took about 11 minutes of machine time. The commits do not show how long the slot choices, patches or test code took, so no time per weapon is given.

## Decision for review

The user chose to test the flintlock pistol with its stock slot, and it worked as designed. It remains the least certain choice. It gives the weapon its only customization, but raises its range by up to half and includes a modern wire stock. To leave the pistol unsupported like the other two flintlocks, remove its table entry and generated patch.
