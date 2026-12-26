# CE Armory rifles and shotguns

Batch 1 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It adds workbench slots to 16 weapons. It builds on the [foundation](02-foundation.md) and changes no tool, shared folder, part, artwork, balance value or C# file.

Everything here comes from the definitions, this repository's code and the static checks. **Nothing was tested in the game.** See [In-game checks still needed](#in-game-checks-still-needed).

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

## In-game checks still needed

With CE Armory alone, then again after a restart:

- [ ] The game starts without errors from these patches, and all 16 weapons appear.
- [ ] Fit and remove every part. Check placement on the ground, in the hand and in the workbench window, and check the icon size.
- [ ] Mass, range, warmup, sound and recoil change with the parts and return to normal without them.
- [ ] Look at combinations that share space: side device with bayonet or suppressor on the M1903, and side device with grip or bipod.
- [ ] Each weapon fires in every fire mode with parts fitted.
- [ ] M1903, both Henrys, Winchester 1886, KS-23 and sawed-off shotgun: interrupt a reload, change ammunition, and open the workbench with a partial load. The rounds must come back once.
- [ ] Sawed-off shotgun: count the casings dropped on reload.
- [ ] M7: fit the launcher and the shotgun in turn. Switch barrels, load, fire, and open the workbench with both barrels loaded. Then check the bipod.
- [ ] Bipod on the AVB-7.62, SR-25, M1903, M1917, M1 Garand, Mosin-Nagant and MosqueFAL: deploying and closing it changes range, warmup and recoil once.
- [ ] After a restart, the weapons keep their parts, partial loads, selected barrel and deployed bipod.

With all three add-ons, repeat a short check of parts, firing and the workbench.
