# Part recoil

MW2's suppressors, muzzle brakes, grips, stocks and some barrels, magazines and receivers now change the recoil that Combat Extended fires with. The table below is calculated from the definitions. The game was then measured against it, and every value matched. See [in-game results](#in-game-results).

## Cause

The upstream patch gives 35 parts a `CE_RangedWeapon_RecoilMultiplier` factor. CE 17.8's `Verb_LaunchProjectileCE.RecoilAmount` calculates verb recoil × that multiplier, then replaces the result with the weapon's `Recoil` stat when the stat is above 0 and `useEquipmentStatValues` is true. That setting is on by default. CE also gives every gun a `Recoil` stat equal to its verb recoil at startup, so the multiplier was never used. The launcher consolidation fixed the M203 only. The other 34 are:

| Upstream file | Parts | Factors |
| --- | --- | --- |
| `Muzzle.xml` | 6 suppressors, compensators and the muzzle brake | −0.05 or −0.15 |
| `Stock.xml` | 4 | −0.175 to −0.25 |
| `Underbarrel.xml` | Underbarrel shotgun, vertical grip, custom grip | −0.15, −0.05, −0.05 |
| `AssaultCarbine.xml` | 7 | −0.25 to +0.20 |
| `BattleRifle.xml` | 5 | −0.25 to +0.20 |
| `HuntingRifle.xml` | 9 | −0.30 to +0.20 |

Eight of them raise recoil.

## Fix

[UseRecoilStat.xml](../../../Common/Patches/Parts/CommonParts/UseRecoilStat.xml) contains one `PatchOperationSetName` that renames the factor to `Recoil` on every MW2 part. It replaces the M203-only patch.

- The upstream numbers are not copied, so they cannot drift.
- A C# change was not needed. Changing CE's getter would affect weapons without MW2 parts, and the static check could not cover it.
- RimWorld applies patch files by folder depth, then name. The file name sorts after every upstream part patch.

## Behavior found in the source

- **Several parts.** MW2 adds the factors: 1 + the sum of the fitted parts. The multiplier was combined in the same way. The lowest possible sum on any supported weapon is ×0.14, so none reaches 0, where CE would return to the verb's recoil.
- **Bipods.** CE's `Bipod_Recoil_StatPart` multiplies the `Recoil` stat after the parts. CE also scales the verb's recoil, but that value is replaced, so the bipod counts once. MW2's bipod gives ×0.7 when deployed and ×1 when closed. It shares a slot with grips and launchers.
- **Launcher mode.** The launcher's verb also uses equipment stats, so CE fires it with the rifle's `Recoil` stat, not the 2.51, 2.71 or 3.10 in the launcher's own definition. The parts therefore change it too. CE applies recoil only from the second shot of a burst, and all three launchers fire one shot per attack, so their aim does not change. The visible kick does. CE's fixed launcher rifles follow the same rule, so it was left alone.
- **Other weapons.** All supported weapons that accept an affected part have verb recoil above 0 and leave `useEquipmentStatValues` on. No installed mod definition turns it off. A third-party weapon that did would no longer receive the part effect.
- **Text.** Each part has one recoil entry, so its description shows one line, now labeled "recoil amount" instead of "recoil multiplier". Reductions are green and increases red, because both labels are in MW2's `lessIsBetter` list. The workbench and info card show the changed `Recoil` stat. The multiplier stat is always hidden. The info card's explanation does not name the parts, as with MW2's other stat factors. This does not touch the two known tooltip bugs in magazine size and burst count.

## Before and after (calculated)

Values are rounded to two decimals. Before the fix, each weapon fired with the recoil in the second column whichever parts were fitted, except that an M203 or GP-25 already reduced it. "Default parts" is the weapon as crafted. MW2's three modular rifles are crafted with parts that affect recoil, so their recoil changes even if the player fits nothing. This is how MW2 works: default parts also apply their other stats, such as mass and cooldown. Lowest and highest cover every combination that the slots allow, without a deployed bipod.

| Weapon | Before the fix (part effects ignored) | After, default parts | After, lowest | After, highest | Parts for the lowest |
| --- | --- | --- | --- | --- | --- |
| Revolver | 2.96 | 2.96 | 1.78 (×0.60) | 2.96 (×1.00) | wooden pistol stock, pistol compensator |
| Autopistol | 2.72 | 2.72 | 1.50 (×0.55) | 2.72 (×1.00) | pistol compensator, vertical grip, wooden pistol stock |
| Machine pistol | 1.71 | 1.71 | 1.37 (×0.80) | 1.71 (×1.00) | vertical grip, pistol compensator |
| Bolt-action rifle | 2.04 | 2.04 | 1.41 (×0.69) | 2.04 (×1.00) | M203, muzzle brake |
| Pump shotgun | 2.72 | 2.72 | 2.18 (×0.80) | 2.72 (×1.00) | shotgun compensator, vertical grip |
| Chain shotgun | 2.54 | 2.54 | 1.75 (×0.69) | 2.54 (×1.00) | shotgun compensator, M203 |
| Heavy SMG | 1.79 | 1.79 | 1.52 (×0.85) | 1.79 (×1.00) | pistol compensator |
| Assault rifle | 1.50 | 1.50 | 1.04 (×0.69) | 1.50 (×1.00) | muzzle brake, M203 |
| Charge rifle | 1.46 | 1.46 | 1.24 (×0.85) | 1.46 (×1.00) | muzzle brake |
| Modular assault carbine | 2.00 | 1.60 | 0.58 (×0.29) | 2.50 (×1.25) | muzzle brake, M203, fixed stock, pistol round magazine |
| Modular battle rifle | 2.50 | 1.88 | 0.48 (×0.19) | 3.00 (×1.20) | long barrel, M203, muzzle brake, wide-caliber magazine, fixed stock |
| Modular hunting rifle | 2.04 | 2.14 | 0.29 (×0.14) | 3.06 (×1.50) | sawed-off stock, M203, muzzle brake, pistol magazine |
| AKM + GP-25 | 1.55 | 1.55 | 1.32 (×0.85) | 1.55 (×1.00) | muzzle brake |
| KSG | 3.10 | 3.10 | 2.64 (×0.85) | 3.10 (×1.00) | shotgun compensator |
| M16A4 + M203 | 1.26 | 1.26 | 1.07 (×0.85) | 1.26 (×1.00) | muzzle brake |
| S&W Governor | 3.11 | 3.11 | 2.64 (×0.85) | 3.11 (×1.00) | pistol compensator |
| USAS-12 | 2.04 | 2.04 | 1.63 (×0.80) | 2.04 (×1.00) | shotgun compensator, vertical grip |
| SIG MCX | 1.68 | 1.68 | 1.16 (×0.69) | 1.68 (×1.00) | muzzle brake, M203 |
| AKMS-U | 2.01 | 2.01 | 1.71 (×0.85) | 2.01 (×1.00) | muzzle brake |
| FN FAL | 1.92 | 1.92 | 1.54 (×0.80) | 1.92 (×1.00) | muzzle brake, vertical grip |
| Ruger Mini-14 | 1.52 | 1.52 | 1.22 (×0.80) | 1.52 (×1.00) | muzzle brake, vertical grip |
| SKS | 1.73 | 1.73 | 1.47 (×0.85) | 1.73 (×1.00) | muzzle brake |
| AKM | 1.87 | 1.87 | 1.27 (×0.68) | 1.87 (×1.00) | muzzle brake, GP-25 |
| SVD | 1.94 | 1.94 | 1.55 (×0.80) | 1.94 (×1.00) | muzzle brake, vertical grip |
| M249 | 1.25 | 1.25 | 1.19 (×0.95) | 1.25 (×1.00) | vertical grip |
| M60E6 | 1.25 | 1.25 | 1.19 (×0.95) | 1.25 (×1.00) | vertical grip |

The highest values use these parts:

- Modular assault carbine: carbine barrel and DMR magazine.
- Modular battle rifle: battle rifle magazine.
- Modular hunting rifle: tactical receiver, sawed-off barrel and magnum magazine.

The [special CE Guns weapons](05-special-guns.md#recoil-calculated) were added later and have their own table. Other weapons supported at the time take no affected part. These are the LMG, grenade launcher, rocket launcher, flare gun, Double Badger, LeMat, Savage 2400, TP-82, Winchester 94, Hecate II, PTRS, RPD and PKM.

For weapons that take MW2's bipod, the lowest deployed value is ×0.595 (muzzle brake or compensator and bipod). The modular carbine, battle rifle and hunting rifle reach ×0.315, ×0.245 and ×0.21. The M249 with a grip gives 1.43 with its own bipod closed (×1.2) and 1.07 deployed (×0.9). The M60 gives 1.78 closed (×1.5) and 1.07 deployed.

### Large changes

- **Modular battle rifle, 2.50 to 0.475.** This needs five specific parts, including a launcher and the pistol-caliber magazine. With its default stock, the rifle has 1.88.
- **Modular hunting rifle, 2.04 to 0.29.** It fires single shots, so recoil does not affect its aim.
- **Modular assault carbine, 2.00 to 0.58.** With its default parts it has 1.60.

The upstream patch appears to expect these factors to work. It raises the carbine's base recoil from 1.50 to 2.00 and the battle rifle's from 2.00 to 2.50, keeps the old values as comments, and notes that the battle rifle's stats have the stock's effect subtracted. With a −25% stock, the carbine returns to exactly 1.50.

CE's AI also reads recoil when it picks a fire mode, so enemies with these parts may use automatic fire at longer range. The [battles](#battles) showed this for the battle rifle.

## Static checks

`check_package.py` applies the upstream part patches and then the packaged ones. It fails if a part still uses the multiplier, if a value differs from upstream, if a part without an upstream value gains one, or if a launcher does not reduce recoil. It found problems in all ten deliberately broken packages:

- the rename patch missing, sorted too early, limited to one part, or renaming to another stat
- a reducing value changed, a raising value made negative, a factor counted twice, and the multiplier added again
- the GP-25 using the multiplier, or raising recoil

The unchanged package passed with no add-on, each add-on and both.

## In-game results

Tested on 2026-12-26 with RimWorld 1.7.5041 rev1065, Combat Extended 17.8.0.0, Harmony 3.0.5.0, ModularWeapons 2 (Workshop 3497834944), Combat Extended Attachments (3565026147) and Combat Extended Guns (3565025938). Biotech and Odyssey were on. The package was built from `074a052`, with SHA-256 `9ed24de923bb43353e30d14f5e924e3eb0db3cffc42734e27bf9a1fc546defcb`.

A temporary test mod fitted the parts by code and read `RecoilAmount` from the weapon's verb, both at rest and during real shots. "Matches" means within 0.0015 of the unrounded calculated value.

- [x] **Definitions.** All 35 upstream parts and the GP-25 had one `Recoil` factor with the expected value. No part kept the multiplier, and no other part changed recoil. The GP-25 loads only with CE Guns. Each part showed one recoil line with the right sign and color.
- [x] **Table.** All 26 weapons matched the table with default, lowest and highest parts, and fired with those values. Fitting each affected part on its own also matched. The two machine guns were measured with their bipods closed, so their values were the table's ×1.2 and ×1.5.
- [x] **MW2's modular rifles.** With default parts, the carbine measured 1.60, the battle rifle 1.875 and the hunting rifle 2.142.
- [x] **Launcher rifles.** The M16A4 with an M203 measured 1.26, the same as the fixed variant. The AKM with a GP-25 measured 1.552, against 1.55.
- [x] **Removal.** Removing a part restored the earlier recoil. It also did on the 37 weapons with affected parts that were loaded from a save. The hunting rifle's barrel slot cannot be empty, so its default barrel stays and keeps its +5%.
- [x] **Save and restart.** 92 weapons kept their recoil, parts, selected barrel and deployed bipod after a full restart.
- [x] **Bipods.** On all 14 weapons that took a bipod, deploying and closing it multiplied recoil once. The M249 with a grip measured 1.425 closed and 1.069 deployed, and the M60 1.781 and 1.069. The lowest deployed values of the modular rifles were 0.63, 0.6125 and 0.4284, as calculated.
- [x] **Launchers.** With a launcher or underbarrel shotgun selected, CE used the rifle's recoil, and its single shot had no recoil deviation. The rifle's recoil was correct after switching back. This was checked on five combinations, covering all three launchers.
- [x] **Workbench and info card.** The muzzle brake showed 1.28 with a green −0.22 on the M16A4. The DMR magazine showed 2.00 with a red +0.4 on the carbine. Each appeared once. The info card also showed recoil once, with the fired value.
- [x] **Saves from before the fix.** A save made with the previous package held the three modular rifles at 2.00, 2.50 and 2.04. They loaded at 1.60, 1.875 and 2.142 and fired normally. An older save with 43 affected weapons, 15 of them modular rifles, also loaded with the calculated values, and those 15 rifles fired.
- [x] **Add-ons.** The game started without patch errors with no add-on, each add-on and both. The table also matched for the 12, 15 and 23 affected weapons available in the other three configurations.

The only startup error came from two installed copies of an unrelated mod.

### Battles

Six enemies with level 10 shooting attacked six colonists with bolt-action rifles, twice for each row. The battles were not seeded, so the numbers of wounds and casualties cannot be compared. Deviation is the average recoil deviation per shot.

| Rifle | Package and parts | Recoil | Shots | Fire modes | Sideways | Vertical |
| --- | --- | --- | --- | --- | --- | --- |
| Assault carbine | Before the fix, default | 2.00 | 231, 173 | automatic | 0.67°, 0.63° | 1.11°, 1.12° |
| Assault carbine | Default | 1.60 | 174, 333 | 63% and 94% automatic, otherwise burst | 0.46°, 0.52° | 0.79°, 0.93° |
| Assault carbine | Lowest | 0.58 | 109, 111 | automatic | 0.20°, 0.20° | 0.31°, 0.27° |
| Battle rifle | Before the fix, default | 2.50 | 71, 78 | burst | 0.47°, 0.49° | 0.83°, 0.84° |
| Battle rifle | Default | 1.875 | 192, 136 | automatic | 0.62°, 0.56° | 1.08°, 1.05° |
| Battle rifle | Lowest | 0.475 | 126, 84 | automatic | 0.17°, 0.16° | 0.28°, 0.28° |
| Hunting rifle | Before the fix, default | 2.04 | 21, 42 | single | 0° | 0° |
| Hunting rifle | Default | 2.142 | 22, 35 | single | 0° | 0° |
| Hunting rifle | Lowest | 0.286 | 37, 39 | single | 0° | 0° |

Enemies with the default battle rifle switched from burst to automatic fire. They fired about twice as many shots, and the average deviation rose because the bursts were longer. Aimed shots stayed the normal choice, and the lowest recoil did not cause unusual behavior. No balance value was changed.

### Not tested

- Fitting parts with mouse clicks. The parts were fitted by code while the workbench window was open.
- Every combination of parts. The game measured each part alone, plus the default, lowest and highest sets.
- Battles at a fixed range, or with the add-on weapons.
- A long-running colony or other mod lists.
