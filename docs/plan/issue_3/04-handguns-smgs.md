# CE Armory handguns and SMGs

Batch 2 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to nine handguns and SMGs. The source is [armory-2-handguns-smgs.toml](../../../tools/weapons/armory-2-handguns-smgs.toml).

Everything here comes from the definitions, the decompiled assemblies and the static checks. The in-game checks passed on 2026-12-26, and nothing had to be changed. See [In-game results](#in-game-results).

Started 2026-12-26 22:01, static work finished 22:04 (UTC+9).

## Slots

All slots match the plan. Every weapon also has a side device, and none has a stock slot.

| Weapon | Sight | Muzzle | Underbarrel | Own size | Part scale |
| --- | --- | --- | --- | --- | --- |
| Desert Eagle | Micro | None | None | 0.75 | 1 |
| Five-seveN | Micro | Pistol | None | 0.75 | 0.75 |
| Jericho 941 | Micro | Pistol | None | 0.82 | 1 |
| KelTec CP33 | None | Pistol | None | 0.85 | 1 |
| Taurus Judge | Micro | Revolver | None | 0.92 | 1 |
| Micro Uzi | Micro | Pistol | None | 0.85 | 0.75 |
| Uzi | Short | Pistol | Short | 0.8 | 0.75 |
| P90 | None | Pistol | None | 1.15 | 0.75 |
| American-180 | Micro | Pistol | None | 1.15 | 0.75 |

### Reasons

- **No sight:** the CP33 already shows a red dot, and the P90 its built-in sight.
- **No muzzle:** the Desert Eagle's barrel is drawn with ports.
- **Revolver muzzle:** the Judge takes the pistol compensator and spike bayonet but no suppressor, like the S&W Governor.
- **Underbarrel:** only the Uzi has room, on its fore-end. `Short` offers the vertical grip and Odyssey's grip, so the weapon needs no CE bipod or underbarrel component. The P90's grips are molded, and the American-180 has a foregrip.
- **Part scale:** the Five-seveN and Micro Uzi cover less than half of their texture's width.

### Positions

They started from the prototype and were corrected on enlarged previews.

- **Side devices** moved on every weapon except the Desert Eagle, mostly back or down. The flashlight had stood out above the barrel or at the muzzle.
- **Muzzle parts** are up to 0.015 lower on the Five-seveN, Jericho, CP33 and Micro Uzi, closer to the bore.
- **Sights** moved on three weapons. On the Judge it is now above the cylinder, as on the Governor. The Jericho's moved back slightly, and the Uzi's is higher on the receiver.
- **American-180:** the micro sight sits on the rear sight and partly covers it, because the gap between the rear sight and the pan is too narrow.
- **CP33:** the flashlight still stands slightly above the barrel, because the barrel is thinner than the part.

## Taurus Judge

**Texture.** Its texture is 128 px wide, and the others are 256 px.

- MW2 makes the canvas twice as large as the weapon's texture: 256 px here and 512 px on the others. Positions and scales are relative to the sprite, so they need no correction.
- MW2's part textures are 128 px. At scale 1 they are drawn at their original resolution on the Judge and enlarged twice on a 256 px weapon. The parts lose no detail and match the Judge's own coarser pixels. A preview at the real canvas resolution confirmed this.
- The empty area of the texture is not fully transparent (alpha 6 of 255), which shows as a very faint square in the preview. The Governor has the same flaw at alpha 3. It comes from the original artwork, so nothing was changed.

**Ammunition.** `AmmoSet_45Colt410Bore_SB` has seven types: three .45 Colt (FMJ, AP, HP) and four .410 bore (buckshot, slug, beanbag, electro slug). No available part changes the projectile, ammunition, magazine or fire mode. The patch does not touch the draw extension that drops the casings on reload.

## Suppressors and firing sound

The pistol suppressor sets `soundCastOverride` to `MW2_Sound_SuppressedPistol`. MW2's `AffectVerbProps` then replaces `soundCast`, but not `soundCastTail`.

| Weapon | Sound without suppressor | Tail sound, unchanged |
| --- | --- | --- |
| Five-seveN, Jericho 941, CP33 | `Shot_Autopistol` | `GunTail_Light` |
| Micro Uzi, Uzi, P90, American-180 | `Shot_MachinePistol` | `GunTail_Medium` |

The Desert Eagle and Judge accept no suppressor, so they always keep `Shot_Revolver`. No other part available here changes the sound.

The suppressed sound allows only one instance at a time (`maxSimultaneous` 1). The Micro Uzi and American-180 fire every 3 ticks, so their suppressed bursts need a check by ear.

## Recoil (calculated)

The method is described in [Part recoil](../issue_2/04-part-recoil.md). The pistol compensator gives ×0.85, the suppressor ×0.95 and each grip ×0.95. MW2 adds the reductions together.

| Weapon | No parts | Lowest | Parts for the lowest |
| --- | --- | --- | --- |
| Desert Eagle | 2.54 | 2.54 (×1.00) | None available |
| Five-seveN | 2.39 | 2.03 (×0.85) | pistol compensator |
| Jericho 941 | 2.06 | 1.75 (×0.85) | pistol compensator |
| KelTec CP33 | 1.69 | 1.44 (×0.85) | pistol compensator |
| Taurus Judge | 3.17 | 2.69 (×0.85) | pistol compensator |
| Micro Uzi | 1.88 | 1.60 (×0.85) | pistol compensator |
| Uzi | 1.24 | 0.99 (×0.80) | pistol compensator, a grip |
| P90 | 1.14 | 0.97 (×0.85) | pistol compensator |
| American-180 | 0.81 | 0.69 (×0.85) | pistol compensator |

No part raises recoil. CE applies recoil to the aim only from the second shot of a burst. The five handguns fire single shots, so on them only the visible kick changes.

## Static results

Checked on 2026-12-26 with RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Armory 17.2.2.0 and the installed CE Guns, CE Attachments and ModularWeapons 2.

- The Release build finished with no warnings or errors.
- `generate_weapons.py --check` passed with 46 weapons. No other generated patch changed.
- `check_package.py` passed in all eight configurations.

| Add-ons | Without CE Armory | With CE Armory |
| --- | --- | --- |
| None | 3 | 14 |
| CE Attachments | 10 | 21 |
| CE Guns | 29 | 40 |
| Both | 36 | 47 |

- The preview drew 72 single-part variants on the nine weapons with no disconnected layer. All were inspected by eye at about twice the normal preview size.
- Two full sets of parts per weapon were also inspected: the ultratech pistol sight, suppressor or compensator, flashlight and grip, and then a red dot, compensator, green laser and Odyssey's grip. Slots that a weapon lacks were left out. Other combinations were not drawn.

## In-game results

Tested on 2026-12-26 on RimWorld 1.7.5041 with Combat Extended 17.8.0.0, ModularWeapons 2 and CE Armory, using a package built from commit `a658c9a` (SHA-256 `6358c5cd9298b4f7a677e6856eb581a8ea5bc31fdf73945861dd2b622da01e2c`). All 35 weapons of batches 1 to 3 were tested together, in a separate save folder and with a temporary test mod that is not part of the package. The final part of the check ran with all three add-ons. Work ran from 22:23 to 22:41 (UTC+9), with 15 game starts between 22:25 and 22:40.

**Every check listed here passed, and no weapon, part or position had to be changed.**
| Check | Result |
| --- | --- |
| Startup | No errors from this patch. All nine weapons appear once |
| Parts | Every part fits and comes off. Mass, bulk, sight efficiency and the other changed stats move by the part's value and return. Range, warmup, sound and recoil match too |
| Firing | Every weapon fired in every fire mode, plain and with each part fitted alone |
| Recoil | Measured on the shot itself. All nine weapons match the table above, plain and with the lowest-recoil parts |
| Workbench | A partial load comes back exactly once |
| Suppressors | All seven weapons used `MW2_Sound_SuppressedPistol` once per shot, including bursts of 6 on the Micro Uzi and 10 on the American-180. The gun tails are the ones listed above |
| Restart | Parts and ammunition were kept, for carried weapons and weapons on the ground |
| NPCs and battle | 3,600 generated pawns included carriers of every weapon, all loaded and without parts. A 900-tick battle had no errors. Only some of the weapons fired in it |
| All three add-ons | The nine weapons accept parts and fire. The Governor also passed the parts, workbench and firing checks, with recoil 3.11 as before |

### Taurus Judge

- All seven ammunition types load and fire the matching projectile, plain and with parts. The test changed from .45 Colt to .410 bore and back, and the old rounds came back each time.
- Each reload drops 5 casings, and firing drops none. CE always drops a full cylinder's worth, even if fewer rounds were fired.
- The faint square around the sprite is not visible in the game. It was looked for on concrete, on ice and in the workbench window, also with the brightness or contrast raised. The Governor shows none either.
- The sprite and its parts are slightly softer than on the Governor in the workbench window. The difference is hard to see at normal zoom.

### Appearance

Three full combinations of each weapon were inspected in the workbench window, on the ground and in the hand, facing three ways. No part is detached or clearly misplaced, and icons keep their original size.

- **American-180:** the micro sight sits on the rear sight and hides most of it, but looks attached.
- **CP33:** the flashlight stands slightly above the barrel, as described above, and meets the muzzle parts without a gap.

### Failures and causes

All failures came from the test, not from the mod:

- **Bipod button:** the first run looked for the button only among the weapon's own buttons. CE adds it through the pawn. The corrected run found exactly one button on every weapon.
- **After the restart:** some weapons did not fire a second time, and different ones each run. Ten such cases were recorded in one run. In seven, other colonists from the save stood in the line of fire, so CE held the shot. In three, the line was clear and the shooter was still aiming when the time ran out. With the others kept away, the only two failures left were AKS-74U rifles with colonists still in the line. Both rifles had fired in an earlier load of the same save.
- **Weapons reported missing after the restart:** in the first save for the M7, the fitted bipods and the FightLite MCR, the test did not find four weapons: an AVB-7.62, an M1903, an M1917 and an M1 Garand. No weapon or part was lost. The save holds all four in the inventories of their living, uninjured carriers, with both parts fitted and empty magazines. Hostile pawns and insects were on the map, and the battle log shows that weapons of these types had been fired before the save. CE puts an empty weapon away when no usable ammunition is left. The test looked only on the map and in the hands. It now looks in inventories too, but the corrected search has not been run in the game yet.
- **Failed shots in the same run:** four other weapons, an M7, SR-25, Mosin-Nagant and MosqueFAL, had empty magazines when their turn came. The M7 was already empty in the save. The other three were saved with 2 to 5 rounds. Other failures happened with loaded weapons, and the test did not record why. A new save without pawns from outside the colony kept all 33 weapons in place, and all of them fired.

### Not tested

- Sounds were checked by definition only. Nobody listened to them. Listening is still open, above all for bursts from the suppressed Micro Uzi and American-180.
- Every pair of parts. Three full combinations were looked at on each weapon, and each part was checked alone.
- Long play, other mods, and multiplayer.
