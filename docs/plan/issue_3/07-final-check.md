# CE Armory final check

Batch 5 of the [CE Armory plan](01-ce-armory-plan.md) for [issue #3](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/3). It checks all 82 roadmap weapons with the three CE add-ons together. **78 weapons work at the workbench. The other four are flintlocks without slots, as planned.** No weapon, part or position had to be changed.

## Setup

Tested on 2026-12-26 with RimWorld 1.7.5041 rev1065, Biotech and Odyssey, Harmony 3.0.5.0, Combat Extended 17.8.0.0, ModularWeapons 2 (Workshop 3497834944), CE Attachments (3565026147), CE Guns (3565025938) and CE Armory (2911110083).

- **Package:** built from this branch with the stack fix from [batch 4](06-special-weapons.md#at4), SHA-256 `df1fbac74e6a6214652ae76e2f34f2e1fce0553268aa1ce4a0416132aa2a997a`. The Release build had no warnings or errors, and `check_package.py` passed in all eight configurations.
- **Old save:** made with the package from `develop` (`0ea6c44`), SHA-256 `260587f8ef2fec2a6cf5e4433ebd8a4434439a478f0ae2ca4cfb83e66ef61abb`.
- **Method:** a temporary test mod operated the weapons in a separate save folder. It is not part of the package and was removed afterwards.
- **Time:** batch 4 and this check ran together, from 22:51 to 23:37 (UTC+9). The final check started at 23:20.

## Results

| Check | Result |
| --- | --- |
| Parts | On all 78 weapons, every part that fits was fitted and removed, and the values returned to normal |
| Firing | All 78 fired, with every fire mode and both barrels where they have two |
| Workbench | All 76 weapons with ammunition gave a partial load back exactly once. The M72 and AT4 have none |
| Recoil | The value used by a shot matched the documented one on every weapon, plain and with the parts for the lowest recoil |
| Restart | All 78 kept their parts, ammunition, selected barrel and open bipod, and fired afterwards |
| Weapon in an inventory | The corrected search found a rifle in a pawn's inventory before and after the restart |
| Old save | The 36 older weapons kept their parts and ammunition, and fired with the new package |
| NPC weapons | 4,000 generated pawns carried 75 different weapons, all valid and loaded. The two retired launcher rifles never appeared |
| Launcher presets | About half of the generated M16A4 and AKM rifles had a launcher, as before. It was empty, and the rifle was selected |
| Battles | A battle with 16 weapon types and the launcher rifle battle ran to their end without errors. The Lewis was in the first one but did not fire |
| Flintlocks | All four show "This weapon cannnot be customized", and they reload and fire |
| Error log | With all three add-ons, the start had the same errors and warnings as one without this patch. Memory notices that Unity writes when the game closes were left out |
| Appearance | All 78 were looked at in the workbench window with several parts fitted. No part was detached or misplaced |

CE Armory was also tested with one other add-on at a time. Parts, workbench, firing, recoil and a restart passed with CE Attachments (52 weapons) and with CE Guns (71 weapons). Batches 1 to 4 cover CE Armory alone (45 weapons).

## All 82 weapons

"Passed" covers parts, firing, workbench and restart. Recoil is the measured value without parts and with the parts that lower it most, without the bipod factor. "Kept" lists what was saved and found again. A second barrel or bipod may come from a part.

| Add-on | Weapon | Result | Recoil | Kept after the restart | Old save |
| --- | --- | --- | --- | --- | --- |
| CE | Grenade launcher | Passed | 3.28 | Parts, ammunition | Yes |
| CE | Disposable rocket launcher (M72) | Passed | None | Parts | Yes |
| CE | Flare gun | Passed | None | Parts, ammunition | Yes |
| Attachments | AKM + GP-25 | Passed | 1.55 → 1.32 | Parts, ammunition, second barrel | Yes |
| Attachments | M16A4 + M203 | Passed | 1.26 → 1.07 | Parts, ammunition, second barrel | Yes |
| Attachments | KSG | Passed | 3.10 → 2.64 | Parts, ammunition, second barrel | Yes |
| Attachments | LeMat | Passed | 2.95 | Parts, ammunition, second barrel | Yes |
| Attachments | Double Badger | Passed | 0.84 | Parts, ammunition, second barrel | Yes |
| Attachments | Savage 2400 | Passed | 2.23 | Parts, ammunition, second barrel | Yes |
| Attachments | TP-82 | Passed | 3.63 | Parts, ammunition, second barrel | Yes |
| Guns | AKM | Passed | 1.87 → 1.27 | Parts, ammunition, second barrel, open bipod | Yes |
| Guns | AKMS-U | Passed | 2.01 → 1.71 | Parts, ammunition | Yes |
| Guns | SIG MCX | Passed | 1.68 → 1.16 | Parts, ammunition, second barrel, open bipod | Yes |
| Guns | FN FAL | Passed | 1.92 → 1.54 | Parts, ammunition, open bipod | Yes |
| Guns | Ruger Mini-14 | Passed | 1.52 → 1.22 | Parts, ammunition, open bipod | Yes |
| Guns | SKS | Passed | 1.73 → 1.47 | Parts, ammunition | Yes |
| Guns | SVD | Passed | 1.94 → 1.55 | Parts, ammunition, open bipod | Yes |
| Guns | Hecate II | Passed | 2.35 | Parts, ammunition, open bipod | Yes |
| Guns | PTRS | Passed | 2.48 | Parts, ammunition, open bipod | Yes |
| Guns | Winchester 94 | Passed | 2.37 | Parts, ammunition | Yes |
| Guns | USAS-12 | Passed | 2.04 → 1.63 | Parts, ammunition | Yes |
| Guns | S&W Governor | Passed | 3.11 → 2.64 | Parts, ammunition | Yes |
| Guns | M249 | Passed | 1.25 → 1.19 | Parts, ammunition, open bipod | Yes |
| Guns | M60E6 | Passed | 1.25 → 1.19 | Parts, ammunition, open bipod | Yes |
| Guns | RPD | Passed | 1.21 | Parts, ammunition, open bipod | Yes |
| Guns | PKM | Passed | 1.44 | Parts, ammunition, open bipod | Yes |
| Guns | RPG-7 | Passed | None | Parts, ammunition | Yes |
| Guns | Milkor MGL | Passed | 2.93 | Parts, ammunition | Yes |
| Guns | Flintlock pistol | Passed | 3.59 → 2.69 | Parts, ammunition | Yes |
| Guns | Flamethrower | Passed | 0.35 | Parts, ammunition | Yes |
| Guns | Charge pistol | Passed | 2.33 → 1.98 | Parts, ammunition | Yes |
| Guns | Charge shotgun | Passed | 2.68 → 2.28 | Parts, ammunition | Yes |
| Guns | Charge SMG | Passed | 1.39 → 1.18 | Parts, ammunition | Yes |
| Guns | Charge sniper rifle | Passed | 1.82 → 1.55 | Parts, ammunition, open bipod | Yes |
| Guns | Charge LMG | Passed | 1.40 | Parts, ammunition, open bipod | Yes |
| Guns | Charge anti-materiel rifle | Passed | 2.66 | Parts, ammunition, open bipod | Yes |
| Guns | Flintlock blunderbuss | No slots | – | – | Message shown, fires |
| Guns | Flintlock musket | No slots | – | – | Message shown, fires |
| Armory | AK-12 | Passed | 1.39 → 0.95 | Parts, ammunition, second barrel, open bipod | New |
| Armory | AK-74 + GP-25 | Passed | 1.18 → 1.00 | Parts, ammunition, second barrel | New |
| Armory | AKS-74U | Passed | 1.53 → 1.30 | Parts, ammunition | New |
| Armory | AVB-7.62 | Passed | 2.04 → 1.63 | Parts, ammunition, open bipod | New |
| Armory | M7 | Passed | 1.89 → 1.59 | Parts, ammunition, second barrel, open bipod | New |
| Armory | Tavor 7 | Passed | 2.11 → 1.79 | Parts, ammunition | New |
| Armory | SR-25 | Passed | 1.81 → 1.45 | Parts, ammunition, open bipod | New |
| Armory | M1903 Springfield | Passed | 1.97 → 1.58 | Parts, ammunition, open bipod | New |
| Armory | M1917 Enfield | Passed | 2.07 → 1.66 | Parts, ammunition, open bipod | New |
| Armory | M1 Garand | Passed | 2.03 → 1.62 | Parts, ammunition, open bipod | New |
| Armory | Mosin-Nagant | Passed | 2.02 → 1.62 | Parts, ammunition, open bipod | New |
| Armory | MosqueFAL | Passed | 2.02 → 1.62 | Parts, ammunition, open bipod | New |
| Armory | Barrett M82A2 | Passed | 2.51 | Parts, ammunition | New |
| Armory | Henry Big Boy | Passed | 1.68 | Parts, ammunition | New |
| Armory | Henry Side Gate | Passed | 2.20 | Parts, ammunition | New |
| Armory | Winchester 1886 | Passed | 2.24 | Parts, ammunition | New |
| Armory | KS-23 | Passed | 3.89 | Parts, ammunition | New |
| Armory | Sawed-off shotgun | Passed | 3.58 | Parts, ammunition | New |
| Armory | Desert Eagle | Passed | 2.54 | Parts, ammunition | New |
| Armory | Five-seveN | Passed | 2.39 → 2.03 | Parts, ammunition | New |
| Armory | Jericho 941 | Passed | 2.06 → 1.75 | Parts, ammunition | New |
| Armory | KelTec CP33 | Passed | 1.69 → 1.44 | Parts, ammunition | New |
| Armory | Taurus Judge | Passed | 3.17 → 2.69 | Parts, ammunition | New |
| Armory | Micro Uzi | Passed | 1.88 → 1.60 | Parts, ammunition | New |
| Armory | Uzi | Passed | 1.24 → 0.99 | Parts, ammunition | New |
| Armory | P90 | Passed | 1.14 → 0.97 | Parts, ammunition | New |
| Armory | American-180 | Passed | 0.81 → 0.69 | Parts, ammunition | New |
| Armory | Boys | Passed | 2.24 | Parts, ammunition, open bipod | New |
| Armory | DP-27 | Passed | 1.30 | Parts, ammunition, open bipod | New |
| Armory | Lewis | Passed | 1.14 | Parts, ammunition, open bipod | New |
| Armory | Madsen | Passed | 1.29 | Parts, ammunition, open bipod | New |
| Armory | M250 | Passed | 1.52 | Parts, ammunition, open bipod | New |
| Armory | MG 338 | Passed | 1.78 | Parts, ammunition, open bipod | New |
| Armory | FightLite MCR | Passed | 1.27 | Parts, ammunition, open bipod | New |
| Armory | RPK-16 | Passed | 1.26 | Parts, ammunition, open bipod | New |
| Armory | SRS | Passed | 2.34 | Parts, ammunition, open bipod | New |
| Armory | Tac-50 | Passed | 2.60 | Parts, ammunition, open bipod | New |
| Armory | BAR | Passed | 1.57 → 1.26 | Parts, ammunition, slow mode | New |
| Armory | AT4 | Passed | None | Parts | New |
| Armory | Carl Gustaf | Passed | None | Parts, ammunition | New |
| Armory | LAS-40C | Passed | 0.01 | Parts, ammunition | New |
| Armory | Kord | Passed | 1.76 | Parts, ammunition, open bipod | New |
| Armory | Hand mortar | No slots | – | – | Message shown, fires |
| Armory | Wall gun | No slots | – | – | Message shown, fires |

## Failures and causes

There was one failure, and it came from the test. It expected the TP-82 to fire one shot after changing its ammunition. The weapon's normal mode fires both barrels, and the corrected test counted two shots of the new type.

## Acceptance criteria of issue #3

| Criterion | Status | Evidence |
| --- | --- | --- |
| Slot rules and aligned attachments for all 44 weapons | Met for 42. The hand mortar and wall gun stay without slots by decision | [Foundation](02-foundation.md), batches [1](03-rifles-shotguns.md), [2](04-handguns-smgs.md), [3](05-native-bipods.md) and [4](06-special-weapons.md) |
| Second barrel switching and reloading on the AK-74 with the GP-25 | Met | [Foundation](02-foundation.md), repeated here |
| CE Armory as the only add-on: workbench, CE functions, saving and loading | Met | Batches 0 to 4 |
| All three add-ons together, with results for 82 weapons | Met | This document |

The issue itself was not edited.

## Not tested

- Sounds were identified by name. Nobody listened to them.
- Every pair of parts. Each part was checked alone, and several combinations on each weapon.
- NPCs and battles with only two add-ons.
- Long play, other mods, multiplayer, and DLCs other than Biotech and Odyssey.
- The gaps listed for the [AT4](06-special-weapons.md#not-tested).
