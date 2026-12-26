# CE Armory weapons with a native bipod

Batch 3 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to ten weapons that already have a CE bipod. No part, artwork, balance value or code was added.

Everything here comes from the definitions, the decompiled assemblies and the static checks. The in-game checks passed on 2026-12-26, and nothing had to be changed. See [In-game results](#in-game-results).

Started 2026-12-26 22:01, static work finished 22:04 (UTC+9).

## Slots

All slots are the ones in the plan. Every weapon has a side device, and only the FightLite MCR has a sight. None has a muzzle, underbarrel or stock slot. Parts are drawn at 0.75, and the canvas is twice the weapon's own size.

| Weapon | Own size | Side device sits on | Why nothing else fits |
| --- | --- | --- | --- |
| Boys anti-tank rifle | 1.9 | Front of the receiver | Top magazine, muzzle brake |
| DP-27 | 1.3 | Barrel jacket, between the pan and the front sight | Pan magazine |
| Lewis gun | 1.3 | Barrel shroud | Pan magazine, folded bipod |
| Madsen machine gun | 1.3 | Barrel jacket | Top magazine |
| FightLite MCR | 1 (not set) | Handguard | `Mid` sight on the receiver rail. Folded bipod |
| M250 | 1.25 | Handguard | Sight, suppressor, folded bipod |
| MG 338 | 1.35 | Handguard, below the box on the rail | Sight, muzzle device, folded bipod |
| RPK-16 | 1.26 | Handguard | Scope, deployed bipod |
| SRS | 1.12 | Front of the handguard | Scope, muzzle brake, folded bipod |
| Tac-50 | 1.55 | Front of the stock | Scope, muzzle brake, folded bipod |

The machine guns have no muzzle slot, like the MW2 LMG. The FightLite MCR sets no `drawSize`, so its table entry has none, and the patch adds a size of 2.

### Positions changed from the prototype

All ten side devices and the sight moved. The larger corrections:

- **Boys:** from the thin barrel to the receiver, where the device has a surface behind it.
- **Tac-50:** from the barrel, where it covered the folded bipod legs, to the stock behind the bipod hinge.
- **SRS:** forward, because the flashlight overlapped the scope.
- **DP-27, Lewis, Madsen:** lower, because the flashlight stood out above the barrel.
- **MG 338:** lower, to clear the box on the rail.
- **FightLite MCR:** the sight moved forward, because its adapter overlapped the rear sight.

## Bipods

Each definition has exactly one `Bipod_` tag, and none defines a bipod component itself. `Bipod_Injector` adds one at startup to every weapon with the tag. No slot here uses a mount that adds a second one, and the table has no underbarrel entry.

| Category | Weapons | Range, deployed | Warmup, closed / deployed | Recoil, closed / deployed | Sway, closed / deployed | Setup ticks |
| --- | --- | --- | --- | --- | --- | --- |
| ATR | Boys | +5 | ×2.1 / ×0.85 | ×1.75 / ×0.9 | ×1.6 / ×0.5 | 360 |
| LMG | DP-27, Lewis, Madsen, M250, MG 338 | +7 | ×1.5 / ×0.85 | ×1.5 / ×0.9 | ×1.4 / ×0.9 | 240 |
| SAW | FightLite MCR, RPK-16 | +4 | ×1.2 / ×0.9 | ×1.2 / ×0.9 | ×1.25 / ×1 | 180 |
| DMR | SRS | +10 | ×1 / ×0.75 | ×1 / ×0.7 | ×1 / ×0.5 | 180 |
| AMR | Tac-50 | +10 | ×1.5 / ×0.75 | ×1.5 / ×0.85 | ×1.25 / ×0.5 | 240 |

The setup ticks are the base value. CE's job adjusts them for the pawn. With bipod mechanics turned off in CE's settings, no multiplier applies.

### Range and warmup (calculated)

Range is in cells and warmup in seconds, without parts. The last column has a laser fitted. It takes 0.05 seconds off before the bipod multiplier applies.

| Weapon | Range, closed / deployed | Warmup in definition | Closed | Deployed | With laser, closed / deployed |
| --- | --- | --- | --- | --- | --- |
| Boys anti-tank rifle | 62 / 67 | 2.8 | 5.880 | 2.380 | 5.775 / 2.338 |
| DP-27 | 62 / 69 | 1.3 | 1.950 | 1.105 | 1.875 / 1.063 |
| Lewis gun | 68 / 75 | 1.3 | 1.950 | 1.105 | 1.875 / 1.063 |
| Madsen machine gun | 62 / 69 | 1.3 | 1.950 | 1.105 | 1.875 / 1.063 |
| FightLite MCR | 55 / 59 | 1.3 | 1.560 | 1.170 | 1.500 / 1.125 |
| M250 | 65 / 72 | 1.2 | 1.800 | 1.020 | 1.725 / 0.978 |
| MG 338 | 75 / 82 | 1.2 | 1.800 | 1.020 | 1.725 / 0.978 |
| RPK-16 | 51 / 55 | 1.4 | 1.680 | 1.260 | 1.620 / 1.215 |
| SRS | 81 / 91 | 1.8 | 1.800 | 1.350 | 1.750 / 1.313 |
| Tac-50 | 86 / 96 | 3.8 | 5.700 | 2.850 | 5.625 / 2.813 |

On the FightLite MCR, two sights also reduce warmup by 0.05 seconds (`Sight_OpenReddot`, `Sight_HoloReddot`), and `Sight_UltPS` adds 6 to range: 61 closed and 65 deployed.

### Recoil and sway (calculated)

No part that fits these weapons changes recoil or sway, so these values hold with any part. "Definition" is the value without a bipod multiplier. A weapon in the game always has one of the other two, unless bipod mechanics are off.

| Weapon | Recoil in definition | Closed | Deployed | Sway in definition | Closed | Deployed |
| --- | --- | --- | --- | --- | --- | --- |
| Boys anti-tank rifle | 2.24 | 3.920 | 2.016 | 2.21 | 3.536 | 1.105 |
| DP-27 | 1.30 | 1.950 | 1.170 | 1.53 | 2.142 | 1.377 |
| Lewis gun | 1.14 | 1.710 | 1.026 | 1.79 | 2.506 | 1.611 |
| Madsen machine gun | 1.29 | 1.935 | 1.161 | 1.44 | 2.016 | 1.296 |
| FightLite MCR | 1.27 | 1.524 | 1.143 | 1.00 | 1.250 | 1.000 |
| M250 | 1.52 | 2.280 | 1.368 | 1.21 | 1.694 | 1.089 |
| MG 338 | 1.78 | 2.670 | 1.602 | 1.57 | 2.198 | 1.413 |
| RPK-16 | 1.26 | 1.512 | 1.134 | 1.05 | 1.313 | 1.050 |
| SRS | 2.34 | 2.340 | 1.638 | 1.13 | 1.130 | 0.565 |
| Tac-50 | 2.60 | 3.900 | 2.210 | 1.92 | 2.400 | 0.960 |

CE applies recoil only from the second shot of a burst. The Boys, SRS and Tac-50 fire single shots, so on them it changes the visible kick but not the aim.

## Static results

Checked on 2026-12-26 with RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Armory 17.2.2.0 and the installed CE Guns, CE Attachments and ModularWeapons 2.

- The Release build finished with no warnings or errors. No C# file changed.
- `generate_weapons.py --check` passed with 47 weapons. The 37 older generated patches did not change.
- `check_package.py` passed in all eight configurations.

| Add-ons | Without CE Armory | With CE Armory |
| --- | --- | --- |
| None | 3 | 15 |
| CE Attachments | 10 | 22 |
| CE Guns | 29 | 41 |
| Both | 36 | 48 |

The preview drew 38 single-part variants on the ten weapons: 11 on the FightLite MCR and 3 on each of the others. All were inspected by eye at three times the normal preview size, and no layer was disconnected. The sight and side device of the FightLite MCR were not drawn together.

## In-game results

Tested on 2026-12-26 on RimWorld 1.7.5041 with Combat Extended 17.8.0.0, ModularWeapons 2 and CE Armory, using a package built from commit `a658c9a` (SHA-256 `6358c5cd9298b4f7a677e6856eb581a8ea5bc31fdf73945861dd2b622da01e2c`). All 35 weapons of batches 1 to 3 were tested together, in a separate save folder and with a temporary test mod that is not part of the package. The final part of the check ran with all three add-ons. Work ran from 22:23 to 22:41 (UTC+9), with 15 game starts between 22:25 and 22:40.

**Every check listed here passed, and no weapon, part or position had to be changed.**
| Check | Result |
| --- | --- |
| Startup | No errors from this patch. All ten weapons appear once |
| Parts | Every part fits and comes off. Mass, bulk, sight efficiency, warmup and the other changed stats move by the part's value and return |
| Bipod button | Exactly one on each weapon, also after using the workbench |
| Bipod values | Range, warmup, recoil and sway match the tables above on all ten weapons, closed and deployed, plain and with a laser |
| Values over time | The same values held after firing, closing again, moving, dropping, picking up and using the workbench. Moving and dropping fold the bipod |
| FightLite MCR | `Sight_UltPS` gives range 61 closed and 65 deployed. `Sight_OpenReddot` and `Sight_HoloReddot` lower the closed warmup from 1.56 to 1.50 seconds |
| Recoil when firing | The shot itself used the closed or deployed value from the table |
| Firing and workbench | Every weapon fired in every fire mode with each part fitted alone. A partial load comes back exactly once |
| Flashlight | The beam shows while aiming on all ten weapons and blinds a target 8 cells away. A target 13 cells away, tested with the DP-27, was not blinded |
| Restart | Parts, ammunition and deployed bipods were kept |
| NPCs and battle | 3,600 generated pawns included carriers of every weapon, all loaded and without parts. A 900-tick battle had no errors. Only some of the weapons fired in it |
| All three add-ons | Parts, workbench and firing repeated without failures |

### Appearance

Every weapon was inspected with a flashlight and a laser in the workbench window, on the ground and in the hand, facing three ways. No part is detached or clearly misplaced, and icons keep their original size.

- **FightLite MCR:** sights sit on the receiver rail, clear of the side device on the handguard.
- **Tac-50:** the side device touches the lower front of the scope.
- **Boys:** the side device covers the front of the receiver, beside the magazine and above the folded bipod.

The drawn bipod does not change when it is deployed, because it is part of CE's weapon image.

### Failures and causes

All failures came from the test, not from the mod:

- **Bipod button:** the first run looked for the button only among the weapon's own buttons. CE adds it through the pawn. The corrected run found exactly one button on every weapon.
- **After the restart:** some weapons did not fire a second time, and different ones each run. Ten such cases were recorded in one run. In seven, other colonists from the save stood in the line of fire, so CE held the shot. In three, the line was clear and the shooter was still aiming when the time ran out. With the others kept away, the only two failures left were AKS-74U rifles with colonists still in the line. Both rifles had fired in an earlier load of the same save.
- **Weapons reported missing after the restart:** in the first save for the M7, the fitted bipods and the FightLite MCR, the test did not find four weapons: an AVB-7.62, an M1903, an M1917 and an M1 Garand. No weapon or part was lost. The save holds all four in the inventories of their living, uninjured carriers, with both parts fitted and empty magazines. Hostile pawns and insects were on the map, and the battle log shows that weapons of these types had been fired before the save. CE puts an empty weapon away when no usable ammunition is left. The test looked only on the map and in the hands. It now looks in inventories too, and the [final check](07-final-check.md) confirmed that it finds a weapon there.
- **Failed shots in the same run:** four other weapons, an M7, SR-25, Mosin-Nagant and MosqueFAL, had empty magazines when their turn came. The M7 was already empty in the save. The other three were saved with 2 to 5 rounds. Other failures happened with loaded weapons, and the test did not record why. A new save without pawns from outside the colony kept all 33 weapons in place, and all of them fired.

### Not tested

- Sounds were checked by definition only. Nobody listened to them.
- Every pair of parts. Three full combinations were looked at on each weapon, and each part was checked alone.
- Long play, other mods, and multiplayer.
