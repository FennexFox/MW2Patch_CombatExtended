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

The Long mount also accepts the sniper scope and the ultratech FCS. The Governor draws parts at scale 1 and the long guns at 0.75.

## Underbarrel slots

`MountUnderbarrel_Short` takes vertical grips. `Mid` adds the angled grip and the bipod, and `Long` adds the M203-style launcher and the shotgun. The slot is chosen per weapon:

| Weapon | Mount | Reason |
| --- | --- | --- |
| SIG MCX | Long | The accessory rail on the handguard takes every part. |
| FN FAL | Mid | The handguard has room for grips and a bipod, but not for a launcher made for AR-style rails. |
| Mini-14, SVD | Mid | The stock or handguard takes a clamp-on grip or bipod, but not a launcher. |
| USAS-12 | Short | A bipod does not suit a short-range automatic shotgun. |
| M249, M60 | Short | CE already gives them a bipod. |
| AKMS-U | None | Waits for the AK mount in the [integration plan](../issue_6/01-integrated-variants.md). |
| SKS | None | The folding bayonet stows below the barrel. |
| Winchester 94 | None | The magazine tube fills the space. |
| S&W Governor | None | There is no rail below the barrel. |
| Hecate II, PTRS, RPD, PKM | None | The native bipod takes the space. |

`Mid` adds CE's bipod component with `MW2CE_noBipod`, and `Long` also adds an empty underbarrel component. Both stay inactive until a part is fitted. At startup, CE gives its own bipod component to every weapon with a `Bipod_` tag: Hecate II, PTRS, M249, M60, RPD and PKM. These weapons must not use `Mid` or `Long`, because that would add a second bipod. `check_package.py` rejects that, as well as missing or unneeded components.

## Static results

Checked on 2026-12-26 with the versions listed in the pilot notes. `check_package.py` passed with 3 weapons for CE alone, 10 with CE Attachments, 19 with CE Guns and 26 with both. The preview drew every single-part combination for the 15 weapons with no disconnected layers. It leaves out the five underbarrel parts that the upstream patch removes. The sheets were also inspected by eye.

## Pending

Nothing here has been run in the game. Test these weapons only after the ten Phase 1 weapons and the AKM pass. For each one, check its size, slots, ammo and reloading, fire and aim modes, and save/load. On weapons with an underbarrel slot, also fit and remove each part type, deploy the bipod, and fire, switch and reload the MCX launcher and shotgun. Confirm that every muzzle part suits the weapon in play.

Check one risk found in the CE 17.8.0.0 source. `BipodComp` resets the weapon's verb to its definition when the weapon is placed on the ground or unequipped, and while a drafted pawn moves. That could discard MW2 changes to range, warmup and firing sound until the parts are refreshed. It could also interfere with an active underbarrel weapon. It would affect weapons with a native bipod, those with a `Mid` or `Long` slot, and the vanilla weapons in the upstream patch. To test it, fit a sniper scope and a suppressor to the FN FAL, note its range and firing sound, then move while drafted, drop the rifle and pick it up again. Repeat the move with the MCX launcher selected.

The other 12 weapons are not included: three flintlocks, the RPG-7, the Milkor MGL, six charge weapons and the flamethrower. Their part choices and special behavior need the in-game results first.
