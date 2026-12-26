# In-game results for the launcher consolidation

Tested on 2026-12-26 with the packaged ZIP (SHA-256 `8a74b51596e3d583c63eae4877a0fe4746bc14f5a34f15f5193eb38118d0ad73`), whose contents match commit `b32c5b4`.

| Item | Version |
| --- | --- |
| RimWorld | 1.7.5041 rev1065, Steam build 27448281, with Biotech and Odyssey active |
| Harmony | 3.0.5.0 |
| Combat Extended | 17.8.0.0 |
| CE Guns, CE Attachments | 1fe6095, 7275bf5 |

The game ran with a separate save folder. A temporary test mod, which is not in the repository or the ZIP, gave jobs, advanced the game and compared the results with the definitions. Old saves were written with the same package minus the two retirement patches.

Every start logged one unrelated error about a duplicate package ID in another installed mod (`Alias.Doormats`). It is left out of the counts below.

## Passed

| Add-ons | Checked | Checks passed |
| --- | --- | --- |
| Both | Values against the fixed variants, ammunition returned by the workbench, placement | 71 |
| Both | Fitting, firing, switching, reloading, moving, dropping, bipods, workbench jobs, save/load | 253 |
| Both | Loading 27 weapons after a full restart of the game | 170 |
| Both | Buttons of the workbench window | 72 |
| Both | NPC weapons | 19 |
| Both | Two battles and the captured rifles | 44 |
| Both | Idle colonists with full, partly used and empty magazines | 25 |
| Both | Old save with fixed variants, loaded with the retirement patches | 100 |
| CE Attachments | Startup, availability, NPC weapons, and crafting the AKM-GL | 29 and 22 |
| CE Guns | Startup, availability, NPC weapons and VOG-25 | 33 and 11 |
| None | Startup and availability | 5 |
| CE Guns, CE Attachments, none | Short regression of the 19, 10 and 3 supported weapons: parts and save/load | 268, 120, 36 |

- **Values.** Mass, bulk, sway, recoil, range, warmup, reload and launcher values equal the fixed variants, apart from the differences accepted in the [plan](01-integrated-variants.md#evidence-for-the-two-consolidations). Market value is also lower: 385 instead of 515 for the M16A4, and 355 instead of 480 for the AKM.
- **Workbench.** With the launcher selected, opening the window returned 30 rounds and the grenade. Fitting a launcher consumed 35 steel for the M203 and 30 for the GP-25. Cancel restored the earlier parts. Accept was unavailable while the materials were not in a stockpile.
- **Restart.** Held and dropped rifles kept their parts, ammunition, counts, selected barrel and deployed bipod, and then fired.
- **NPC presets.** Of 2,500 weapon rolls for each of eight pawn kinds, 40% to 54% of the base rifles had a launcher. No pawn received a fixed variant. All 200 launcher rifles checked had an empty launcher and no grenades. 400 fully generated pawns also carried no fixed variant.
- **Battles.** Six enemies with M16A4 launcher rifles fired 708 rounds, reloaded 19 times and won. Six with AKM launcher rifles fired 660 rounds and reloaded 16 times; two died and four left the map, and two rifles were dropped. None used the launcher. A captured rifle of each kind had an empty launcher, which then loaded and fired.
- **CE Attachments only.** The AKM-GL was crafted, and appeared with traders, in rewards and gifts, and on NPCs. The M16A4-GL did not appear anywhere. General quest rewards contained either rifle too rarely to sample, so rewards were drawn from the category that includes them.
- **Both add-ons.** Neither fixed variant had a recipe or appeared with traders, in rewards or in gifts. A debug-only caravan generator can still list them.
- **CE Guns only.** VOG-25 grenades were crafted, loaded and fired. All four types can be made, and nine trader kinds stocked them.
- **Old save.** Finished fixed variants kept their state, fired both barrels, switched, reloaded and opened at the workbench. Only the retired bills were dropped, with the [listed messages](01-integrated-variants.md#retirement). Unfinished weapons showed no recipe, and cancelling them returned materials.
- **Placement.** The GP-25, grips and bipod line up on the AKM in the hand, on the ground and in the workbench window.

## Failed

None in the final runs. Some earlier runs failed because of mistakes in the test mod, such as an unpowered crafting table, and were repeated after correcting it.

## Defects fixed

**Launchers did not reduce recoil.** A fitted rifle kept its recoil of 1.50 or 1.87, while the fixed variants have 1.26 and 1.55. The parts changed `CE_RangedWeapon_RecoilMultiplier`, but CE ignores it when the weapon has a `Recoil` stat, which it adds to these guns. The GP-25 and MW2's M203 part now change `Recoil`. The M203 fix also applies to other weapons that accept that part, such as the MCX.

The GP-25 also received its own sprite instead of MW2's M203-style texture.

## Not checked

- **Mouse input.** The test mod triggered the window's own slot, part, accept and cancel buttons. Nobody clicked them with a mouse.
- Firing sounds were compared by definition, not by ear.
- **Cover.** Enemies moved and were suppressed in the battles, but their use of cover was not measured.
- Raids from the storyteller, long play sessions and other mods were not tested.

## Known limits

- MW2's other parts for CE that use the recoil multiplier, such as muzzles, grips and stocks, had no effect on recoil in the tested package. This comes from the upstream patch. It was fixed later, and the fix matched its calculated values in the game. See [part recoil](../issue_2/04-part-recoil.md#in-game-results).
- Without this patch, an idle colonist holding an M16A4 with MW2's launcher raised an `InvalidCastException` in CE. It did not occur with the patch.
- A launcher rifle needs mortar research, and about 1% of town guards now carry one.
