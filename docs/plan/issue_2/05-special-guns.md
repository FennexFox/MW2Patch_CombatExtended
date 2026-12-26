# Special CE Guns weapons

This slice of [issue #2](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/2) covers the last 12 weapons. Ten receive workbench slots. The flintlock blunderbuss and musket receive none, because no MW2 part suits them. No part, artwork, mount or balance value was added.

**Nothing here has been tested in the game.** The results below come from the definitions, the decompiled assemblies and the static checks.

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
- **Tooltip bugs.** The two deferred bugs concern magazine size and burst count in part descriptions. No part on these weapons changes either, so they do not appear.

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

## Checks to do in the game

Run these with CE Guns alone and with both add-ons:

- [ ] Every new weapon: fit and remove each part, check placement and icon size, save and load with parts fitted, and check the log for errors.
- [ ] Flintlock pistol: with each stock, range is 16 or 18 and returns to 12 on removal. The pistol reloads after each shot.
- [ ] Flintlock blunderbuss and musket: they fire and reload as before, and opening the workbench with one causes no error.
- [ ] RPG-7: opening the workbench returns the loaded rocket once. All three rocket types fire with a side device, the minimum range stays 5, and recoil stays 0.
- [ ] Milkor MGL: load three rounds, open the workbench and confirm that three come back. Then reload one at a time to six, interrupt a reload, change ammo type, and check that casings drop on reloading.
- [ ] Charge shotgun: the same reload checks with 12 rounds.
- [ ] Charge pistol and SMG: with the suppressor the firing sound changes, and removing it restores the charge sound. The SMG still fires 6 shots, or 3 when aimed.
- [ ] Charge sniper rifle: suppressor sound, warmup, range and recoil stay correct while the bipod deploys, closes, moves, is dropped and is loaded from a save.
- [ ] Charge LMG and anti-materiel rifle: the same bipod checks with a laser. The LMG still fires 10 shots, or 5 when aimed.
- [ ] Flamethrower: with each side device it fires 20 shots, or 10 when aimed. Check the flame sound, warmup effect and aiming sound, and fire each fuel type.
- [ ] Flashlight on the flamethrower and launchers: the beam draws while aiming, and a target within 10 cells is blinded.

## Decision for review

The flintlock pistol's stock slot is the least certain choice. It gives the weapon its only customization, but raises its range by up to half and includes a modern wire stock. To leave the pistol unsupported like the other two flintlocks, remove its table entry and generated patch.
