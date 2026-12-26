# CE Armory rifles and shotguns

Batch 1 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to 16 weapons. It builds on the [foundation](02-foundation.md) and changes no tool, shared folder, part, artwork, balance value or C# file.

Everything here comes from the definitions, this repository's code and the static checks. The in-game checks passed on 2026-12-26, and nothing had to be changed. See [In-game results](#in-game-results).

Started 2026-12-26 22:01, static work finished 22:05 (UTC+9).

## Slots

All slots match the plan. None had to be left out.

| Weapon | Sight | Muzzle | Underbarrel | Own size | Reason |
| --- | --- | --- | --- | --- | --- |
| AKS-74U | Short | Assault | None | 1.11 | The short handguard sits directly in front of the magazine |
| AVB-7.62 | Long | Assault | Mid | 1.1 | Like the FAL: room for grips and a bipod, not for a launcher |
| M7 | None | None | Long | 1.25 | A sight and suppressor are drawn. The rail handguard takes every underbarrel part, as on the MCX |
| Tavor 7 | Long | Assault | None | 1.1 | The hand guard and front stop take the underside |
| SR-25 | None | Assault | Mid | 1.25 | A scope is drawn |
| M1903 Springfield | None | Assault | Mid | 1.15 | A scope is drawn |
| M1917 Enfield | Long | Assault | Mid | 1.2 | The stock takes a clamp-on grip or bipod |
| M1 Garand | Long | Assault | Mid | 1.2 | As above |
| Mosin-Nagant | Long | Assault | Mid | 1.3 | As above |
| MosqueFAL | Long | Assault | Mid | 1.15 | As above. The muzzle part covers the drawn flash hider |
| Barrett M82A2 | None | None | None | 1.4 | A red dot, muzzle brake and foregrip are drawn |
| Henry Big Boy | None | None | None | 1.15 | A scope is drawn, and the magazine tube fills the space below the barrel |
| Henry Side Gate | Mid | None | None | 1.25 | Range 16, so no sniper scope. The magazine tube fills the space below the barrel |
| Winchester 1886 | Long | None | None | 1.25 | As on the Winchester 94 |
| KS-23 | Mid | None | None | 1.2 | MW2's shotgun muzzles are not made for 23 mm, and the pump takes the underside |
| Sawed-off shotgun | Micro | None | None | 0.95 | Muzzle parts have one bore, and the fore-end takes the underside |

Every weapon also has a side device. Parts are drawn at 0.75, and at 1 on the sawed-off shotgun. Like the other CE Armory weapons, none has an NPC preset.

### Positions

The prototype positions were the starting point. Muzzle positions were kept. The main corrections:

- **Sights:** on the M1917, M1 Garand and MosqueFAL the rail moved forward so that it no longer covers the rear sight. On the Mosin-Nagant it now sits between the bolt and the rear sight, and on the Tavor 7 midway between the folding sights.
- **M1903 and Henry Big Boy:** the side device moved forward to the end of the drawn scope, which it used to cover. The flashlight still touches the scope's lower edge on the M1903.
- **KS-23:** the side device moved from the pump to the barrel in front of it, because the pump slides.
- **Other side devices:** most are slightly lower, because the flashlight stood out above the weapon.
- **Underbarrel rails:** moved onto the straight part of the stock on the M1 Garand, Mosin-Nagant and MosqueFAL, and back onto the handguard on the AVB-7.62.

On the Barrett, the side device overlaps the lower edge of the red dot and the top of the foregrip. The short handguard leaves no better place.

## Behavior found in the source

- **Ammunition and reloading.** The checker found no change to any weapon's own ammunition, fire-mode or verb data. A script also read every part that these weapons accept, after the part patches. None carries the ammunition extension, and none changes magazine size, reload time or burst count. The M1903, both Henrys, the Winchester 1886, the KS-23 and the sawed-off shotgun therefore keep reloading one round at a time.
- **Bipods.** None of the 16 weapons has a `Bipod_` tag, so CE adds no second bipod. Seven get the inactive bipod component from `Mid`, and the M7 gets it from `Long`.
- **M7.** Its generated underbarrel and bipod components are identical, line for line, to those of the SIG MCX. The launcher and shotgun bring their own ammunition, magazine and reload settings for the second barrel only.
- **Suppressor.** It is the only part here that replaces the firing sound. The M7 has no muzzle slot and keeps its own sound.
- **Sawed-off shotgun.** CE drops its casings through a draw extension, which the patch does not change.

## Recoil (calculated)

The method is described in [Part recoil](../issue_2/04-part-recoil.md). Values are without a deployed bipod.

| Weapon | No parts | Lowest | Parts for the lowest |
| --- | --- | --- | --- |
| AKS-74U | 1.53 | 1.30 (×0.85) | muzzle brake |
| AVB-7.62 | 2.04 | 1.63 (×0.80) | muzzle brake, vertical grip |
| M7 | 1.89 | 1.59 (×0.84) | M203 |
| Tavor 7 | 2.11 | 1.79 (×0.85) | muzzle brake |
| SR-25 | 1.81 | 1.45 (×0.80) | muzzle brake, vertical grip |
| M1903 Springfield | 1.97 | 1.58 (×0.80) | muzzle brake, vertical grip |
| M1917 Enfield | 2.07 | 1.66 (×0.80) | muzzle brake, vertical grip |
| M1 Garand | 2.03 | 1.62 (×0.80) | muzzle brake, vertical grip |
| Mosin-Nagant | 2.02 | 1.62 (×0.80) | muzzle brake, vertical grip |
| MosqueFAL | 2.02 | 1.62 (×0.80) | muzzle brake, vertical grip |

No part raises recoil. A muzzle brake and a deployed bipod give ×0.595 on the seven weapons with `Mid`. The M7 has no muzzle slot, so its bipod gives ×0.70, or 1.32. CE applies recoil only from the second shot of a burst, so only the AKS-74U, AVB-7.62, M7 and Tavor 7 gain accuracy from it.

The other six weapons take no part that affects recoil: Barrett 2.51, Big Boy 1.68, Side Gate 2.20, Winchester 1886 2.24, KS-23 3.89 and sawed-off shotgun 3.58.

## Static results

Checked on 2026-12-26 with RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Armory 17.2.2.0 and the installed CE Guns, CE Attachments and ModularWeapons 2.

- `generate_weapons.py --check` passed with 53 weapons. No other generated patch changed.
- `texture` and `draw_size` match the installed definition on all 16 weapons.
- The Release build finished with no warnings or errors.
- `check_package.py` passed in all eight configurations:

| Add-ons | Without CE Armory | With CE Armory |
| --- | --- | --- |
| None | 3 | 21 |
| CE Attachments | 10 | 28 |
| CE Guns | 29 | 47 |
| Both | 36 | 54 |

- The preview drew 205 single-part variants on the 16 weapons, with no disconnected layers. All were inspected by eye at about 2.5 times the normal preview size. After the corrections, all but the unchanged muzzle parts were inspected again at about 1.9 times the normal size. Combinations of parts were not drawn.

## In-game results

Tested on 2026-12-26 on RimWorld 1.7.5041 with Combat Extended 17.8.0.0, ModularWeapons 2 and CE Armory, using a package built from commit `a658c9a` (SHA-256 `6358c5cd9298b4f7a677e6856eb581a8ea5bc31fdf73945861dd2b622da01e2c`). All 35 weapons of batches 1 to 3 were tested together, in a separate save folder and with a temporary test mod that is not part of the package. The final part of the check ran with all three add-ons. Work ran from 22:23 to 22:41 (UTC+9), with 15 game starts between 22:25 and 22:40.

**Every check listed here passed, and no weapon, part or position had to be changed.**
| Check | Result |
| --- | --- |
| Startup | No errors from these patches. All 16 weapons appear once |
| Parts | Every part fits and comes off. Mass, bulk, sight efficiency and the other changed stats move by the part's value and return. Range, warmup, sound and recoil match too |
| Firing | Every weapon fired in every fire mode, with each part fitted alone |
| Recoil | Measured on the shot itself. All 16 weapons match the table above, plain and with the lowest-recoil parts. No other combination goes lower |
| Workbench | A partial load comes back exactly once. Opening it again returns nothing more |
| One-at-a-time reload | M1903, both Henrys, Winchester 1886, KS-23 and sawed-off shotgun: an interrupted reload keeps the loaded rounds and resumes. Changing ammunition returns the old rounds, with and without parts |
| Sawed-off casings | 2 on each reload, none on firing. CE always drops a full magazine's worth, even for a partial reload, so interrupting and resuming gives 4 |
| M7 launcher and shotgun | Each selects, loads, fires and switches back. With 0 to 20 rounds in the rifle and 0 or 1 in the other barrel, the workbench returned both exactly once, with either barrel selected |
| M7 and the seven `Mid` weapons, bipod | One button. Deploying and closing changes range, warmup and recoil once. Deployed recoil is ×0.70 on the M7 and ×0.595 with a brake on the others. No bipod remains after removing the part |
| Restart | Parts, partial loads, selected barrel and deployed bipods were kept, for carried weapons and weapons on the ground |
| NPCs and battle | 3,600 generated pawns included carriers of every weapon, all loaded and without parts. A 900-tick battle had no errors. Only some of the weapons fired in it |
| All three add-ons | Parts, workbench, firing and the recoil table repeated without failures |

### Appearance

Three full combinations of each weapon were inspected in the workbench window, on the ground and in the hand, facing three ways. No part is detached or clearly misplaced, and icons keep their original size.

- **M1903:** the side device stays clear of the bayonet and suppressor. The flashlight touches the lower edge of the scope, as the previews showed.
- **Barrett M82A2:** the side device sits between the sight and the front grip and covers a little of both. Both remain recognizable.
- **M7:** the launcher and shotgun hang below the handguard and do not cover the side device.

### Failures and causes

All failures came from the test, not from the mod:

- **Bipod button:** the first run looked for the button only among the weapon's own buttons. CE adds it through the pawn. The corrected run found exactly one button on every weapon.
- **After the restart:** some weapons did not fire a second time, and different ones each run. Ten such cases were recorded in one run. In seven, other colonists from the save stood in the line of fire, so CE held the shot. In three, the line was clear and the shooter was still aiming when the time ran out. With the others kept away, the only two failures left were AKS-74U rifles with colonists still in the line. Both rifles had fired in an earlier load of the same save.
- **Weapons reported missing after the restart:** in the first save for the M7, the fitted bipods and the FightLite MCR, the test did not find four weapons: an AVB-7.62, an M1903, an M1917 and an M1 Garand. No weapon or part was lost. The save holds all four in the inventories of their living, uninjured carriers, with both parts fitted and empty magazines. Hostile pawns and insects were on the map, and the battle log shows that weapons of these types had been fired before the save. CE puts an empty weapon away when no usable ammunition is left. The test looked only on the map and in the hands. It now looks in inventories too, but the corrected search has not been run in the game yet.
- **Failed shots in the same run:** four other weapons, an M7, SR-25, Mosin-Nagant and MosqueFAL, had empty magazines when their turn came. The M7 was already empty in the save. The other three were saved with 2 to 5 rounds. Other failures happened with loaded weapons, and the test did not record why. A new save without pawns from outside the colony kept all 33 weapons in place, and all of them fired.

### Not tested

- Sounds were checked by definition only. Nobody listened to them.
- Every pair of parts. Three full combinations were looked at on each weapon, and each part was checked alone.
- Long play, other mods, and multiplayer.
