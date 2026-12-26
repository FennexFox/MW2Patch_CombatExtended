# CE Armory handguns and SMGs

Batch 2 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to nine handguns and SMGs. The source is [armory-2-handguns-smgs.toml](../../../tools/weapons/armory-2-handguns-smgs.toml).

Everything here comes from the definitions, the decompiled assemblies and the static checks. **Nothing was tested in the game.** See [In-game checks still needed](#in-game-checks-still-needed).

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

## In-game checks still needed

**With CE Armory alone**

- [ ] The game starts without errors from this patch, and all nine weapons appear.
- [ ] Fit and remove every part on each weapon. Check placement on the ground, in the hand and in the workbench window, and check the icon size.
- [ ] Mass, range, warmup, sound and recoil change with the parts and return to normal without them.
- [ ] Each weapon fires in every fire mode, with and without parts.
- [ ] Opening the workbench returns a partial load exactly once.
- [ ] Suppressors change the sound on the seven weapons listed above. Listen to bursts from the Micro Uzi and American-180.
- [ ] Taurus Judge: load and fire all seven ammunition types, change between the two calibers with parts fitted, and count the casings on reload.
- [ ] Taurus Judge: look at part sharpness and for the faint square around the sprite, and compare it with the Governor.
- [ ] American-180: the micro sight looks right on the rear sight.
- [ ] After a restart, all nine weapons keep their parts and ammunition.

**With all three add-ons**

- [ ] The nine weapons accept parts, and the Governor still behaves as before.
