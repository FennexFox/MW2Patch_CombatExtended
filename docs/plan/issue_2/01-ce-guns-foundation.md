# CE Guns foundation and AKM pilot

[Issue #2](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/2) covers 28 CE Guns weapons. This first slice adds conditional loading, packaging and preview support for the add-on, plus one weapon: `CE_Gun_AKM`. The [second slice](02-ordinary-guns.md) adds 15 ordinary weapons. The remaining 12 need special handling and come after the in-game tests.

## Decisions

- `CE_Gun_AKM` is the pilot. Its receiver, barrel and handguard have the same outline as the AKM-GL sprite supported in Phase 1, so the muzzle and side-device offsets carry over.
- The installed definition has no `drawSize`, so its effective size is 1. MW2 composites on a canvas twice the sprite size, so the patch sets 2.
- The pilot has no underbarrel slot. The [integration plan](../issue_6/01-integrated-variants.md) merges the AKM-GL into the AKM and adds a GP-25 part with an AK-specific underbarrel mount. This reason applies only to the AK family. Adding a generic MW2 underbarrel mount now would mean changing the slot again.

## Part scale

MW2 draws its shared parts for sprites as thick as the vanilla assault rifle. CE long guns are drawn thinner, so sights and suppressors looked oversized at scale 1. MW2 uses 0.75 for the same purpose on its own LMG mounts.

- The eight long guns use `(0.75,0.75)` on every mount: AKM, AKM-GL, M16A4-GL, KSG, Double Badger, Savage 2400, M79 and M72.
- The flare gun, LeMat and TP-82 stay at 1. Their sprites are drawn larger and they take only micro sights and side lasers.
- Scaling shrinks a part around its mount point. To keep the rail seated, lower the sight offset by `d * (1 - scale)`, where `d` is the distance from the texture center to the bottom of the adapter: 6/128 for `Upward`, 10/128 for `Upward_Bridge` and 3/128 for a sight with no adapter.
- MW2 does not scale the offsets of intermediate adapters, so check micro sights in the preview after changing a scale.

`tools/generate_weapons.py` applies these rules from `tools/weapons.toml`. Its output has the same effect on the installed definitions as the ten hand-written patches it replaced. The only omission is `baseGraphicData/drawSize` on three weapons, which MW2 does not read. `tools/check_package.py` repeats the static checks below.

## Static results

Checked on 2026-12-26 against the installed RimWorld 1.7.5041 rev1065, CE 17.8.0.0, CE Guns 1fe6095 and CE Attachments 7275bf5.

- The Release build finished with zero warnings and errors.
- The ZIP passed its integrity test, contains one DLL, and matches the repository XML and the built DLL byte for byte.
- Resolving `loadFolders.xml` selects 3 of this fork's weapon patches with CE alone, 10 with CE Attachments, 4 with CE Guns and 11 with both.
- Applying the patch to the installed CE Guns XML changed only `graphicData` and `comps`. The existing ammo and fire-mode components were unchanged.
- The preview drew 14 AKM variants with no disconnected layers. No variant of the ten Phase 1 weapons is disconnected after the scale change. All sheets were also inspected by eye.

## Pending in-game checks

Nothing in this slice has been run in the game. The installed game will move to the stable branch first, so rebuild the DLL against it and repackage before testing. Test the packaged ZIP in this order and fix any failure in the first group before adding weapons.

1. CE Guns disabled: startup log, then the ten Phase 1 weapons at the workbench, including fitting, removal and save/load. Seven of them have new part scales and sight offsets, so inspect their placement again. Check icon sizes on the M16A4-GL, Savage 2400 and TP-82, where CE Attachments now sets `uiIconScale`. The Phase 1 mounts do not accept bipods, so check bipod recoil and warmup on a weapon that does, such as the vanilla assault rifle. CE 17.8 applies those penalties differently.
2. CE Guns enabled, with and without CE Attachments: startup log, then the AKM's size on the ground, in hand and as an icon, all three slots, ammo switching and reloading, fire and aim modes, and save/load of a customized rifle.
