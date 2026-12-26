# Ordinary CE Guns weapons

This slice of [issue #2](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/2) adds 15 conventional firearms after the [AKM pilot](01-ce-guns-foundation.md). They were added before the in-game test because the table keeps the sprite positions separate from the shared XML and scale rules. A fault in the shared rules can be fixed in the generator without placing the parts again.

## Slots

| Weapon | Sight mount | Muzzle mount | Side device |
| --- | --- | --- | --- |
| S&W Governor | Micro | Revolver | Yes |
| Winchester 94 | Long | None, the magazine tube reaches the muzzle | Yes |
| USAS-12 | Mid | Shotgun | Yes |
| SIG MCX, AKMS-U | Short | Assault | Yes |
| FN FAL, Mini-14, SKS | Long | Assault | Yes |
| SVD | None, the sprite shows a scope | Assault | Yes |
| Hecate II | None, the sprite shows a scope | None, the sprite shows a muzzle brake | Yes |
| PTRS | Long | None, the sprite shows a muzzle brake | Yes |
| M249, M60, RPD, PKM | Mid | None, as on the MW2 LMG | Yes |

The Long mount also accepts the sniper scope and the ultratech FCS. The Governor draws parts at scale 1 and the long guns at 0.75. No weapon has an underbarrel slot until the AKM-GL merge settles how those parts work.

## Static results

Checked on 2026-12-26 with the versions listed in the pilot notes. `check_package.py` passed with 3 weapons for CE alone, 10 with CE Attachments, 19 with CE Guns and 26 with both. The preview drew every single-part combination for the 15 weapons with no disconnected layers, and the sheets were inspected by eye.

## Pending

Nothing here has been run in the game. Test these weapons only after the ten Phase 1 weapons and the AKM pass. For each one, check its size, slots, ammo and reloading, fire and aim modes, and save/load. Confirm that every muzzle part suits the weapon in play.

The other 12 weapons are not included: three flintlocks, the RPG-7, the Milkor MGL, six charge weapons and the flamethrower. Their part choices and special behavior need the in-game results first.
