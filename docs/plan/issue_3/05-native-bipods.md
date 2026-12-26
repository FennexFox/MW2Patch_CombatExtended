# CE Armory weapons with a native bipod

Batch 3 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to ten weapons that already have a CE bipod. No part, artwork, balance value or code was added.

Everything here comes from the definitions, the decompiled assemblies and the static checks. **Nothing was tested in the game.** See [In-game checks still needed](#in-game-checks-still-needed).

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

## In-game checks still needed

- [ ] The game starts without errors from this patch with CE Armory alone, and all ten weapons appear.
- [ ] Fit and remove every part. Check placement on the ground, in the hand and in the workbench window, and check the icon size, above all on the FightLite MCR.
- [ ] Each weapon has one bipod button. Deploying and closing changes range, warmup, recoil and sway once, to the values above. Repeat with a laser fitted.
- [ ] The bipod values also hold after firing, moving, dropping, picking up and using the workbench.
- [ ] FightLite MCR: check `Sight_UltPS` with the bipod closed and deployed.
- [ ] Mass, bulk, sight efficiency and warmup change with the parts and return to normal without them.
- [ ] Each weapon fires in every fire mode with a part fitted, and the workbench returns a partial load once.
- [ ] The flashlight shows its beam and blinds a target within 10 cells.
- [ ] After a restart, the weapons keep their parts, ammunition and deployed bipod.
- [ ] All three add-ons together: a short repeat without errors.
