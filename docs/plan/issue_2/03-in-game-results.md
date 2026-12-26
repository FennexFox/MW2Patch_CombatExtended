# In-game results

Tested on 2026-12-26 with the packaged ZIP (SHA-256 `0d7feae2687cafb46ac41b6e532b972536cf670dc7968a0a3c9ef2e8e9088bee`), whose contents match commit `3bcb9a0`.

| Item | Version |
| --- | --- |
| RimWorld | 1.7.5041 rev1065, Steam build 27448281, with Biotech and Odyssey active |
| Harmony | 3.0.5.0 |
| Combat Extended | 17.8.0.0 |
| CE Guns, CE Attachments | 1fe6095, 7275bf5 |

The game ran with a separate save folder. A temporary test mod, which is not in the repository or the ZIP, spawned pawns and weapons, gave jobs and advanced the game. It compared range, warmup, recoil and firing sound with values computed from the definitions. Parts were chosen through code, not by clicking in the workbench window. Placement and icons were inspected on screenshots.

## Results

| Add-ons | Weapons | Checks passed |
| --- | --- | --- |
| None | 3 supported weapons | 102 |
| CE Attachments | 10 supported weapons | 492 |
| CE Guns | AKM, run first | 40 |
| CE Guns | 19 supported weapons | 982 |
| Both | 26 supported weapons | 1372 |
| None | Vanilla M16A4 | 144 |
| None | 16 weapons with MW2 slots, including the vanilla ones | 1088 |
| None | 3 native-bipod weapons without MW2 slots | 95 |

These runs showed no failure from this mod. Two kinds of message were unrelated:

- Every start logged one error about a duplicate package ID in another installed mod (`Alias.Doormats`).
- The three weapons without MW2 slots listed their aim modes twice after the test initialized them again. CE appends to that list, and this patch corrects it only for MW2 weapons.

Each supported weapon went through these checks:

- Fitting and removing every compatible part, with the original values restored afterwards.
- A full workbench job: walking to the bench, unloading, fitting one part per slot, consuming materials, then removing the parts again.
- Reloading and firing up to two ammo types, and using every fire and aim mode. The M72 has no magazine, so it was only fired.
- Moving while drafted, dropping and picking up.
- Saving and loading with parts, ammo, a deployed bipod and the selected second barrel.

Specific behavior that passed:

- **KSG:** both tubes were loaded, unloaded by the workbench, reloaded, fired and switched. Each kept its own count.
- **Other second barrels:** those of the M16A4-GL, AKM-GL, Double Badger, LeMat, Savage 2400 and TP-82 fired, switched and reloaded.
- **M72:** the launcher is used up after one shot.
- **MCX and vanilla M16A4:** the launcher and shotgun parts fired, switched and reloaded. They kept their own values while moving, after dropping and after loading.
- **Bipods:** the bipod part on the M16A4, FAL, Mini-14, SVD and MCX, and the native bipods on the Hecate II, PTRS, M249, M60, RPD and PKM, applied their multipliers once on deploying. Closing or moving restored the stowed values. Manual and automatic deployment both work.
- **Icons:** all 26 weapons keep the icon size they have without this patch.
- **Placement:** no part looked misplaced on any of the 26 weapons, including those whose part scale changed to 0.75.

## Defects fixed

**Loading a save with an underbarrel part selected.** If the launcher or shotgun part was selected when the game was saved, loading raised errors and the pawn holding the weapon disappeared. CE reads the selected weapon's settings before MW2 refreshes the parts, so the settings are now supplied first. If the part no longer exists, the weapon returns to its main gun and magazine. That case was checked by editing a save.

**Bayonet in front of a built-in launcher.** On the M16A4-GL and AKM-GL the bayonet covered the launcher's muzzle. These two now use `MW2CE_MountMuzzle_AssaultNoBayonet`, which takes only the suppressor and muzzle brake. `MountMuzzle_Assault` accepts that mount's parts, so other rifles keep all three.

## Comparison with the previous DLL

The DLL built from `943bc81`, before the bipod fix, was run with the same XML on the vanilla M16A4 with a sight and suppressor. As soon as the pawn moved, range fell from 61 to 55, warmup from 1.2 to 1.1, and the suppressed firing sound was lost. A selected launcher took the rifle's values. The loading defect also occurred, so it predates the bipod fix.

## Not checked or not changed

- Firing sounds were compared by definition, not by ear.
- Saves were loaded in the same game process, not after a restart.
- M72 stacking was not repeated. [Phase 1](../issue_8/01-dual-version.md) covered it.
- Enemy pawns, raids, long play sessions and other mods were not tested.
- A bayonet can still be combined with a launcher part on the MCX and the vanilla M16A4, because MW2 treats the two slots separately.
- If the workbench is opened while the second barrel is selected, the magazine row compares against that barrel, such as +29 on the M16A4-GL. MW2 records its starting values before the weapon switches back. The capacity itself is correct.
