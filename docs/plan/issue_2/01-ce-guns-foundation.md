# CE Guns foundation and AKM pilot

[Issue #2](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/2) covers 28 CE Guns weapons. This first slice adds conditional loading, packaging and preview support for the add-on, plus one weapon: `CE_Gun_AKM`. The other 27 weapons are not part of it.

## Decisions

- `CE_Gun_AKM` is the pilot. Its receiver, barrel and handguard have the same outline as the AKM-GL sprite supported in Phase 1, so the sight, muzzle and side-device offsets carry over.
- The installed definition has no `drawSize`, so its effective size is 1. MW2 composites on a canvas twice the sprite size, so the patch sets 2.
- The underbarrel slot uses `MountUnderbarrel_Short`, which accepts the two foregrips. They change stats only. The longer mounts also accept the bipod, shotgun and grenade launcher, which need CE bipod and underbarrel components that the AKM does not have.

## Static results

Checked on 2026-12-26 against the installed RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Guns 1fe6095 and CE Attachments 7275bf5.

- The Release build finished with zero warnings and errors.
- The ZIP passed its integrity test, contains one DLL, and matches the repository XML and the built DLL byte for byte.
- Resolving `loadFolders.xml` selects 3 of this fork's weapon patches with CE alone, 10 with CE Attachments, 4 with CE Guns and 11 with both.
- Applying the patch to the installed CE Guns XML changed only `graphicData` and `comps`. The existing ammo and fire-mode components were unchanged.
- The preview drew 16 AKM variants with no disconnected layers. The preview sheets of the ten Phase 1 weapons did not change.

## Pending in-game checks

Nothing in this slice has been run in the game. Test the packaged ZIP in this order and fix any failure in the first group before adding weapons.

1. CE Guns disabled: startup log, then the ten Phase 1 weapons at the workbench, including fitting, removal and save/load. Check icon sizes on the M16A4-GL, Savage 2400 and TP-82, where CE Attachments now sets `uiIconScale`. The Phase 1 mounts do not accept bipods, so check bipod recoil and warmup on a weapon that does, such as the vanilla assault rifle. CE 17.8 applies those penalties differently.
2. CE Guns enabled, with and without CE Attachments: startup log, then the AKM's size on the ground, in hand and as an icon, all four slots, ammo switching and reloading, fire and aim modes, and save/load of a customized rifle.
