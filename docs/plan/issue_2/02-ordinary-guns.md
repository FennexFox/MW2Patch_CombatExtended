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

## Bipod and part effects

In CE 17.8.0.0, `BipodComp` rebuilds a weapon's primary verb from its definition when the weapon is placed on the ground or unequipped, when its bipod is deployed or closed, and while a drafted pawn moves. That discarded MW2 changes to range, warmup and firing sound, and it replaced an active underbarrel weapon with the main gun's settings. Weapons with `MW2CE_noBipod` were affected too.

`RefreshPrimaryVerbProps` now runs after each of those CE methods, after switching back to the main gun, and after MW2 rebuilds the verbs. It starts from MW2's values and applies the current bipod multipliers once. While the underbarrel weapon is selected, it uses that weapon's settings without the bipod multipliers. It always assigns a copy. Weapons without the MW2 component keep CE's behavior.

Two results differ from CE on MW2 weapons. The multipliers for a stowed bipod apply as soon as the weapon is unequipped or refitted, not only after the next move. When bipod mechanics are disabled in the CE settings, no multipliers apply.

A test program outside the game called the installed CE methods with the patches applied. It covered moving, deploying, closing, unequipping, spawning, loading, refitting and switching barrels, on placeholder weapons with fixed MW2 values. All cases passed, and most of them failed with the new patches removed. The full game flow has not been run. Check in the game:

- [ ] FN FAL with a sniper scope and suppressor: range, warmup and firing sound stay the same after moving while drafted and after dropping and picking up the rifle.
- [ ] FN FAL with a bipod: range, recoil and warmup change once when it deploys and return when it closes. Repeat after save/load with the bipod deployed.
- [ ] M249 or M60, whose bipods are native: the same checks, with and without a sight.
- [ ] MCX with the launcher selected: range, warmup and sound stay those of the launcher after moving, dropping, and save/load. Switching back restores the rifle's values.
- [ ] Vanilla M16A4 (`Gun_AssaultRifle`): fit a bipod and the launcher in turn, and repeat the bipod and launcher checks.
- [ ] A CE weapon with a native bipod and no MW2 slots: unchanged behavior.

The other 12 weapons are not included: three flintlocks, the RPG-7, the Milkor MGL, six charge weapons and the flamethrower. Their part choices and special behavior need the in-game results first.
