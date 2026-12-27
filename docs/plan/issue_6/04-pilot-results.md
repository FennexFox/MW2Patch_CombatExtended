# Are the weapon tools useful?

Evaluation of steps 1 to 3 of the [weapon tool plan](03-weapon-tool-plan.md) for [issue #6](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/6). The questions and measures below were written on 2026-12-27, before any export code existed. The results were added after step 3. A later change to a question or measure must be listed under "Changes to the method".

## Questions and measures

### 1. Does the export give right answers that cheaper methods miss?

Nine facts are looked up for six weapons, which makes 54 answers.

| Weapon | Why it is in the list |
| --- | --- |
| `CE_Gun_AKM` | Finished, ordinary |
| `CE_Gun_MTwoFourNine` | Finished, has a `Bipod_` tag |
| `CE_Gun_KSG` | Finished, has a second magazine |
| `VWE_Gun_BattleRifle` | VWE, converted by CE, the pilot weapon |
| `VWE_Gun_BattleRifle_Unique` | VWE, inherits from the pilot weapon |
| `VWE_Gun_HMG` | VWE, chosen by name only |

The mods are Core, Odyssey, MW2, CE, CE Attachments, CE Guns and VWE, without this patch. Each answer describes the weapon in the running game.

| Fact | A complete answer |
| --- | --- |
| Texture | `texPath` and graphic class |
| Size | `drawSize` |
| Angle | `equippedAngleOffset` |
| Verbs | For each firing verb: class, default projectile, burst count |
| Components | The class of every component |
| Tags | Every weapon tag |
| Ammunition | Ammunition set and magazine size, for each magazine |
| MW2 support | Whether another mod gives the weapon an MW2 component |
| Inheriting variants | Every definition that inherits from the weapon |

**Method.**

1. Answer all 54 by searching and reading the mods' XML files. Running the game, reading an export and decompiling code are not allowed. Save the answers with start and end times, and do not change them afterwards.
2. Answer the same facts from the export. Record the time to use it separately from the time to write it.
3. Where the two differ, find out from the XML or the code which one is right. For at least two weapons, also compare values with a source other than the export.

**Scores.** Right, incomplete (something is missing), wrong, or not found. For each answer that is not right, record the cause. Answers that were already known from the plan or from step 1 are marked, because they make the search look better than it is.

**Useful if** the export corrects at least one answer that would change the generated patch or a slot, and its own answers are right. If the search gets everything right in a similar time, the export is not worth its cost for single weapons.

### 2. What did it cost?

- Seconds per game run, from start to exit
- Number of game runs, and how many failed, including runs during development
- Lines of code to maintain, by file
- Setup steps for a contributor beyond those for a normal build

### 3. Where did the pilot's time go?

Start and end times for each activity in step 3: investigation, slot choice, placement, XML, checks, game runs and corrections. Waiting for the game or a script is recorded apart from work. State what the export saved or cost in each activity.

### 4. What would the later steps save?

For `inspect`, `build`, `draft` and the game tests: the measured time that each could remove, the errors that it could have caught, and the evidence that is still missing.

**Limits known in advance.** One weapon is a small sample. All times are those of an AI and not of a person. The same session wrote the tool, answers the questions and scores them.

## Known before the search

The plan and step 1 already told the session these facts:

- CE adds a bipod component at startup to weapons with a `Bipod_` tag, and the M249 has such a tag.
- `VWE_Gun_BattleRifle` has one firing verb and a 20-round magazine. CE converts it with its own patch type, and it has an inheriting unique variant without its own `drawSize`.
- The battle rifle's texture is `NewThings/BattleRifle`.
- The KSG has two magazines that feed the same barrel.
- The finished weapons' textures and sizes are in `tools/weapons.toml`. The search must take them from the mods instead.

## Changes to the method

The questions, facts, scores and criterion are unchanged. Two things differ from the text above:

- **Two more mods were loaded:** Harmony and Vanilla Expanded Framework (VEF). MW2, CE and VWE need them, and the list had missed them. The search did not look into VEF, which cost it one answer.
- **Activity times were reassigned.** The marks were set when a command started, so the work of preparing a command was booked on the activity before it. The table for question 3 corrects this, and two activities could not be separated.

Weaknesses of the comparison:

- The time to read the export was not measured. Only the game run was.
- The session that searched had just read the plan, which already contained several answers. Without it, the search would probably also have missed the bipod component of the M249 and the HMG.

## Results

Measured on 2026-12-27 with RimWorld 1.7.5041 on one computer.

**Summary:** the export is useful for checking a finished patch, and for reading many weapons at once. For researching one weapon, a text search was good enough. Placing the slots took little time. Preparing the game test took the most.

### 1. Right answers that a search misses

| | Right | Incomplete | Wrong | Time |
| --- | --- | --- | --- | --- |
| Search | 50 | 1 | 3 | 74 seconds |
| Export | 54 | 0 | 0 | 29 seconds with the build, plus reading time (not measured) |

- **Wrong: the tags of the three VWE weapons.** The search assumed that CE's conversion replaces a weapon's tags. It adds to them. CE's code confirms this. The search answers had been marked as unsure.
- **Incomplete: the components of the unique rifle.** VEF adds one by code.
- **None of the four would change a generated patch or a slot**, so the criterion set in advance is **not met** for these six weapons.

The export itself was checked against other sources. The 77 weapons in the tables agree on texture, size and angle. Nine values each for the AKM, M249 and KSG agree with a direct reading of the XML.

### 2. Cost

| Item | Result |
| --- | --- |
| Export runs | 21 to 26 seconds in the game. 6 weapons took 26 seconds, 80 weapons took 22. A run without a window took 15, but gave 878 startup errors and is not used. |
| Game test runs | 36 and 37 seconds |
| Number of runs | 5 in step 2 and 4 in step 3 |
| Failed runs | None crashed or timed out. One was started with an unknown weapon name on purpose. One game test reported 22 false failures because the test compared weights with and without ammunition. |
| Failed builds | 1, during development |
| Code | `game.py` 148 lines, `weapon_tool.py` 97, `export_mod` 232, `test_game.py` 153, `mods.py` 132 |
| Setup for a contributor | Copy one settings file, and list Harmony, the expansions and the mods that each mod needs. Exports work on Windows only. |

### 3. Where the pilot's time went

The pilot took 299 seconds from the first command to the last check, 160 of work and 139 of waiting. The preparation of the first command was not recorded.

| Activity | Work (s) | Waiting (s) |
| --- | --- | --- |
| Reading the export and choosing the slots | 1, incomplete | |
| Choosing positions, including a comparison with seven finished rifles | 16 | |
| Options for a separate table in the generator and preview, and the XML | 18 | |
| First look at the picture sheet and the first export | 8 | 26 |
| Close review of every slot, together with the variant correction | 45 | 25 |
| Writing and correcting the game test | 59 | 78 |
| Final checks | 12 | 10 |

The numbers are rounded, so the work column adds up to 159.

- **Positions were quick.** The offsets of similar rifles from their outline gave all four positions, and the review changed none.
- **The game test was the largest activity**, although it reused ideas from earlier tests.
- **The export saved no measurable research time.** It supplied the `Name` that the variant correction needs, which a search also finds. Two of its runs, 51 seconds of waiting, proved the size error and its correction.

### 4. What the later steps would save

| Step | Judgement | Evidence |
| --- | --- | --- |
| `inspect` | Not worth its own command | A 25-line throwaway script answered all 54 facts from an export. |
| `check` from an export | Worth building, small | The size error of the variant does not show in the picture sheet or in the package check. The export showed it at once. The plan had already predicted it from reading the XML, so the export confirmed it rather than found it. |
| `build` | Not worth it | `generate_weapons.py --table` and `--output` already do what the pilot needed, in about 1 second. |
| `draft` | Not worth it | It could remove at most 16 of 160 seconds, and every slot still needs a review. |
| Game tests | Worth building, small | 59 of 160 seconds, plus one false alarm that a tested version would avoid |

**Missing evidence:** one easy weapon with a free rail says little about hard pictures, where drafts might help more. How often a wrong patch gets past the existing checks is unknown. No person did the same work, and an AI's time is not a person's time.

### The parts separately

| Part | Judgement |
| --- | --- |
| Export for one weapon | Not needed for research. It did not meet the criterion. |
| Export for many weapons | Useful. 80 weapons took no longer than 6. A search at the measured pace would take about 16 minutes, but that is an extrapolation. The comparison with the tables found no error, so no benefit is proven yet beyond the confirmation. |
| Export as proof of a finished patch | Useful. It confirmed the wrong size of the variant, its correction, and that the variant received no MW2 component. |
| Settings file | Useful. One short command replaces seven paths. No time was measured. |
| Variant correction | Needed for every weapon that others inherit from. It works without the export if someone enters the `Name`. |

## The pilot weapon

`tools/pilots/vwe-battle-rifle.toml` holds the slots. The package does not contain them: `generate_weapons.py` reads the file only with `--table`, and `package_mod.py` ships only the content folders. The package contents are identical to those before step 3.

| Slot | Mount | Position | Unsure about |
| --- | --- | --- | --- |
| Sight | `MountSight_Long` | (-0.03, 0.089) | The drawn front sight is raised and stands in front of a scope. |
| Muzzle | `MountMuzzle_Assault` | (0.442, 0.02) | The drawn muzzle is thicker than the muzzle brake, and the bayonet covers part of it. |
| Side | Side device | (0.22, 0.015) | It covers the vents of the handguard. A little higher or further back is equally possible. |
| Underbarrel | `MountUnderbarrel_Long` | (0.21, -0.043) | Nothing |

All 22 parts were drawn without loose layers. A person has not reviewed the positions yet.

### Checked in the game

A throwaway test mod ran 31 checks with all three CE add-ons and VWE, and all passed after the correction of the test:

- Each of the 22 parts was attached and removed. The weapon's values returned to those before.
- The rifle fired without parts, and with a part in each of the four slots. The grenade launcher fired as well.
- After saving and loading, the parts, values and ammunition were the same, and the rifle fired.
- The unique variant had its original size and fired.
- There were no errors in the log.

Not checked: fitting parts by hand in the workbench window, the bipod and shotgun in use, the appearance on a pawn, and a game without VWE.

### Inheriting variants

| Definition | Size without the correction | Size with it | MW2 component |
| --- | --- | --- | --- |
| `VWE_Gun_BattleRifle` | 2 | 2 | Yes |
| `VWE_Gun_BattleRifle_Unique` | **2** | **1** | No |

The new field `name` holds the `Name` of the weapon's definition. The patch then sets the original size on every definition that inherits from it and does not set its own. Five invented variants confirmed this in a run with the correction: one with its own picture, one with its own size, one without any changes, one that inherits from another variant, and one that rejects the inherited picture entry. The existing generated files did not change.

**Open problem:** all 23 unique weapons in VWE replace the component list, so they receive no slots. A variant that keeps the list would receive the slots of the normal weapon. If it also has its own picture, the slots do not match it, and MW2's graphic class is missing. The invented variants show this combination. No installed weapon with slots has such a variant. **Proposal:** `check` should reject a weapon with such a variant and name it, instead of correcting it.

## Recommendation for decision point 1: shrink

| Step | Decision | Reason |
| --- | --- | --- |
| 4 | Keep, reduced to `check`: compare an export of the finished patch with one without it. Report wrong sizes, a second MW2 or bipod component, variants that receive slots, and startup errors. No `inspect` command. | The size error passes every other check, and only a careful reader of the XML would notice it |
| 5, `build` | Drop | The generator options are enough |
| 6, `draft` | Drop | Positions took 10% of the work, and none needed a correction |
| 7 | Keep, reduced to the pilot's test for any weapon: attach and remove each part, fire, save and load | Largest share of the work, 37% |
| 8 | Reduce to one weapon with a secondary function. Drop the comparison of manual work and tool. | Without `draft`, there is nothing to compare |
| 9, AI skill | Drop | Few commands remain, and the README describes them |

This follows the rules that the plan set for this point: skip step 6 if placing was a small part, and step 5 if the XML was quick as well. The plan keeps steps 4 and 7 only if more weapons are planned. **If no more weapons are planned, stop here.** The settings file, the export and the variant correction work without the rest.

**Decision on 2026-12-27:** the user followed this recommendation and asked for the reduced steps 4 and 7.

## Patch check and game test

Measured on 2026-12-27 with RimWorld 1.7.5041, all three CE add-ons, VWE and the package of `fork-0.4.0`. The [README](../../../README.md#check-the-weapons-in-the-game) describes both commands.

| Command | Result | Time |
| --- | --- | --- |
| `check`, 78 weapons and the pilot | No faults | 2 game runs, 45 to 47 seconds in the game |
| `test`, 78 weapons and the pilot | 67 passed, 12 partly covered, 0 failed. Three runs of the final test gave the same result file. | 67 to 75 seconds |
| `test`, one weapon | Passed | 33 seconds, almost all of it for starting the game |

The full test is short enough, so it is not split by add-on. Neither command found a fault in the released mod. The later test of second barrels [found one](#fault-found-in-the-released-mod).

### What the game test does not cover

| Weapons | Not covered |
| --- | --- |
| M72, AT4 | Firing, because they are used up |
| Flare gun | Firing, and its charge component |
| AKM-GL, M16A4-GL, AK-74 GL, Double Badger, LeMat, Savage 2400, TP-82, KSG, BAR | At first, the values of the second barrel or magazine with parts, and saving while it is selected. [Covered since](#second-barrels-magazines-and-launchers). |

The parts of these 12 weapons are attached and removed like all others, and the weapons are saved and loaded. The LAS-40C passed: its beam leaves no projectile, so the test looks for damage on the target.

Not covered on any weapon: appearance and position of the parts, the workbench window, sound, reload times, the bipod's buttons, and non-player characters. Only one part per slot is fired, and a launcher is preferred to a bipod.

### Deliberate faults

| Fault | Patch check | Game test |
| --- | --- | --- |
| Wrong size of a weapon | Found | Missed. The size is only visible. |
| Wrong size of an inheriting variant | Found | Not tried |
| Second MW2 component, second bipod | Found | Not tried |
| Variant that receives slots by inheritance | Found, with the reason | Not tried |
| Missing patch file | Found | Not tried |
| Error at startup | Found | Found |
| CE's ammunition component removed | Found | Not reported as a fault. The weapon counts as partly covered. |
| Launcher component missing | Not tried | Found |
| Bipod component missing | Not tried | Found |
| Picture that does not exist | Not tried | Found |
| Mount that does not exist | Not tried | Found |
| Weapon that starts with a part attached | Not tried | Found |
| Weapon that cannot reach its target | Not tried | Found |
| Mod code that keeps the bipod's values after its removal | Not tried | Found |
| Mod code that does not restore the verb after loading | Not tried | Found |

A missing picture is sometimes reported for the start of the game and not for the weapon.

The missing ammunition component led to one more rule in the patch check: it also reports components that the patch removes.

### False alarms during development

All of them were mistakes in the test and are fixed. The last three appeared only in some runs, because the map, the weather and the fragments are random. So a single clean run does not rule out others of this kind.

- **Folded bipod:** CE applies the values of a folded bipod when a weapon appears on the map. The test took the original values before that.
- **Wear:** weapons on the ground lose hit points while others are fired, which changes several values. The test now compares all weapons directly after loading.
- **Tired pawn:** the test takes more than a day in the game, and the pawn went to sleep instead of shooting. Its needs are now filled before each step.
- **Late fragments:** CE launches the fragments of an explosion over up to ten frames, even after the game was replaced by the loaded one. A fragment that then hit rock or a wall read freed memory, and the test reported an error of the game. A review found this. The test now waits after each weapon until nothing flies or explodes for twelve frames. An error during this wait counts for the weapon.
- **Sleeping enemies:** the random map can have ancient ruins with sleeping mechanoids, which the game does not list as pawns of the map. The test did not remove them, and they woke up and shot the pawn. It now removes them, and also hives and cryptosleep caskets, before each weapon.
- **Rain:** found later, in a run with only CE Attachments. The weather was changing while the test saved, so the deterioration rate of all ten weapons on the ground differed by 0.002 after loading. The test now sets clear weather before it reads the values. With rain forced just before that, all ten weapons had no faults.

The late fragments and the sleeping enemies were reproduced with two or three explosive weapons and temporary changes that made them likely:

| Test code | Temporary changes | Runs | Late fragments | Pawn shot or unable to shoot |
| --- | --- | --- | --- | --- |
| Before the fixes | Rock near the target, or a mechanoid on the map | 13 | 7 | 3 |
| Waits for late effects | Rock near the target | 22 | 0 | 4 |
| Both fixes | Rock near the target and a mechanoid on the map | 6 | 0 | 0 |

Two more of the 22 runs failed because of a mistake in the temporary logging.

### Cost

| Item | Result |
| --- | --- |
| Game runs | 63 in total: 8 exports, 14 tests, and 41 short tests to reproduce the last two false alarms. None crashed or timed out. Two commands refused to start because another project was using the game. |
| Code | 689 added lines: 192 in `weapon_tool.py`, 10 in `export_mod`, and 487 in `test_mod`, of which 458 are C#. Unit tests add 56 more. |

This is more than the 300 to 500 lines that were estimated. Naming what is not covered, checking values beyond the few that the pilot's test read, and readable formatting took the most.

## Second barrels, magazines and launchers

Added on 2026-12-27, with the same versions and package. The test now covers weapons with CE's `CompUnderBarrel`. It finds them from that component, and finds launcher parts from this patch's part extension. No weapon is named in the code.

### What is checked

| Check | How |
| --- | --- |
| Ammunition of both sides | Each side gets another kind and count, and not CE's default kind. Every part is attached and removed with each side selected. |
| Values of the second side | The verb, ammunition and fire-mode values must equal the definition. The KSG and BAR fire through the main barrel, so there the part's effects are added first. |
| Fire modes | CE's list for the selected side must not change when CE builds it again from the current values |
| Reloading and firing | Both sides, without parts, with a part in each slot, and after loading. The side that is not fired must keep its rounds. |
| Saving and loading | The weapon is saved with the second side selected, and a copy with the first. Selection, ammunition, parts, fire mode and values are compared. |
| Workbench | This patch's function for the opened window must return the rounds of both sides to the inventory and select the first side |
| Launcher parts | All checks above with the launcher attached. Then it is removed at the workbench, and once more while it is selected. Since the [correction](#correction), it is removed and also replaced with each other launcher part that fits, loaded and empty, with each side selected. The returned rounds are counted. |

### Loaded launcher rounds

**Rule, decided on 2026-12-27:** when a launcher part is removed or replaced, its rounds return to the inventory of the pawn who holds the weapon, whichever side is selected. A new launcher starts empty. The rounds of the main gun stay.

- **Opening the workbench** unloads both sides into the inventory and selects the first side. So a launcher is normally removed empty.
- **The pawn then works for 750 ticks**, and the player can still use the weapon and load the launcher again. In `fork-0.4.0`, a launcher removed with rounds left them hidden in the rifle, where they still counted in its mass. The [correction](#correction) returns them.
- **Without a holder**, for example when a weapon on the ground is changed by code, CE cannot unload it. The rounds then stay in the weapon, as before.

### Results

The full test ran 80 weapons with the package of `fork-0.4.0`: the 78 finished ones, the VWE pilot and the M16A4, which was given by name. [Correction](#correction) has the results since then.

| Weapons | Result |
| --- | --- |
| KSG, BAR, AK-74 GL, AKM-GL, M16A4-GL, Double Badger, LeMat, Savage 2400, TP-82 | Passed |
| AKM, AK-12, M7, SIG MCX, M16A4, VWE battle rifle, with each launcher part | Everything passed except removing the launcher while it is selected |
| M72, AT4, flare gun | Partly covered, as before |
| The other 62 weapons | Passed, as before |

Three runs of the final code took 114 to 117 seconds each and gave identical result files. The M16A4 is not in this fork's tables, so the test now accepts every weapon that the package changes, if it is named.

### Fault found in the released mod

`fork-0.4.0` has this fault. It was corrected afterwards, see [below](#correction).

**A rifle can lose its launcher and stay in launcher mode.** It affects all six rifles in this test that accept a launcher part: AKM, AK-12, M7, SIG MCX, M16A4 (`Gun_AssaultRifle`) and the VWE pilot.

1. Remove the launcher at the workbench and accept.
2. While the pawn works, press the button that switches to the launcher.
3. When the work is done, the rifle has no launcher, but it still uses the launcher's magazine and ammunition.

It was reproduced with the real window and job on the AKM and the M16A4. The AKM without a launcher then loaded a 40 mm grenade and fired it. The M16A4 did the same with shotgun shells. Burst fire is missing, and there is no button to switch back.

Saving and loading repaired both rifles in the game: the first side was selected again and the magazine reloaded normally. Opening the workbench again did not.

The cause is in `RefleshParts` in `MW2CE_BreakpointActions.cs`. It restores the settings of the weapon without a launcher, but leaves CE's `usingUnderBarrel` set. In a temporary build, calling CE's `SwithToB` before the launcher's settings are removed made the check pass on three rifles.

### Correction

`RefleshParts` now compares the ammunition settings of the second side with those of the attached parts. If they differ, the launcher was removed or replaced. It is then unloaded with CE's `TryUnload` and the first side is selected with `SwithToB`, in the same way as when the workbench opens. This happens while the old launcher's settings are still in place. The weapon's name plays no role. A built-in second barrel keeps its settings, so it stays loaded and selected.

**Replacing one launcher with another had two faults**, on the four rifles that accept both the grenade launcher and the shotgun. Both were seen on the M16A4 with the real window and job:

| Case | `fork-0.4.0` | Now |
| --- | --- | --- |
| Replaced while it is selected | The second side stays selected, with the new launcher's settings and the old launcher's ammunition type | The first side is selected |
| Removed or replaced while loaded | The rounds stay hidden in the rifle, or are in the new launcher | The rounds are in the inventory |
| Replaced in any way, old launcher empty | The new shotgun still expects 40 mm grenades. With such a grenade in the inventory, it loaded that one and would fire it as a rifle bullet. | The new launcher starts with its own first ammunition type and loads it |

| Test with the corrected build | Result |
| --- | --- |
| Six rifles, every launcher part | All passed. With `fork-0.4.0`, all six fail. |
| Real window and job, AKM and M16A4, launcher loaded again during the work, then removed or replaced | In all 15 cases, every launcher round was in the inventory once, also when the pawn carried far too much. The first side was selected with the correct magazine, ammunition and fire modes. The rifle and the new launcher reload and fire. |
| Weapon on the ground, changed by code | The rounds stay in the weapon. After a replacement, they are in the new launcher. |
| CE's ammunition system switched off | No errors. The launcher is empty afterwards. CE forgets the ammunition type of the main gun, as it does with its own switch. |
| Full test, 83 weapons with both pilot tables | 80 passed, 3 partly covered as before, 0 failed. Three runs took 93 to 107 seconds and gave identical result files. |
| `check`, 82 weapons | No faults |

### Rounds of the main gun

**Rule, decided on 2026-12-27:** when a part changes the caliber or makes the magazine smaller, the main gun's rounds that no longer fit return to the holder's inventory. Rounds that still fit stay loaded.

Opening the workbench already empties the main gun. If the player reloaded it during the work, the rounds that no longer fit were lost. This was measured with the real window and job on the build before this correction. `fork-0.4.0` has the same code for it.

| Weapon | Part change | Rounds in the weapon before | Lost before the correction | Returned now |
| --- | --- | --- | --- | --- |
| `MW2_AssaultCarbine` | To the 9 mm magazine | 30 | 30 | 30 |
| `MW2_AssaultCarbine` | From the 9 mm magazine | 32 | 32 | 32 |
| `MW2_AssaultCarbine` | To the 7.62 mm magazine | 30 | 30 | 30 |
| `MW2_AssaultCarbine` | From the 7.62 mm magazine | 20 | 20 | 20 |
| `Gun_Autopistol` | Longer magazine removed | 10 | 3 | 3 |

`RefleshParts` gives only the rounds that no longer fit to CE's `TryUnload`, with the old settings. This works for either selected side.

**Without a holder**, the rounds stay in the weapon, even if they no longer fit. Nothing is lost: opening the workbench unloads them once a pawn holds the weapon. Until then, the weapon can hold rounds of the wrong caliber or more than its magazine allows. From reading the code, this does not happen in normal play, because the gunsmith job works on the pawn's own weapon and new weapons are empty. The test did it by code.

Parts of this kind fit only four of the weapons that the package changes: the autopistol, and the assault carbine, battle rifle and hunting rifle of MW2. The last three start with parts that cannot all be removed, so the game test changes only their magazines and reports the rest as not covered.

| Test | Result |
| --- | --- |
| The four weapons with the build before this correction | All four fail |
| The same with the correction, every pair of magazines, each side selected | No faults |
| Full test, 87 weapons | 81 passed, 6 partly covered, 0 failed, in one run of 111 seconds. The 83 weapons of the earlier runs have the same results. The three MW2 weapons are new among the partly covered ones. |

### Deliberate faults on the second side

All were made in one temporary build, each on one weapon. The repository was not changed.

| Fault | Weapon | Result |
| --- | --- | --- |
| Rounds of the selected second side lost on a part change | AK-74 GL | Found |
| Rounds of the first side lost while the second is selected | Double Badger | Found |
| Ammunition of both sides swapped | AKM-GL | Found |
| Fire mode of the second side lost | BAR | Found |
| Parts have no effect on the shared barrel | KSG | Found |
| Second side fires with the first side's verb values | LeMat | Found |
| Selection lost after loading | M16A4-GL | Found |
| Rounds of the second side lost after loading | TP-82 | Found |
| Settings of the launcher part not restored while loading | AKM | Found as an error of the game while loading, without the weapon's name |
| Workbench does not unload the second side | Savage 2400 | Found |

### Last check: three Rimsenal weapons

Rimsenal - Augmented Vanilla Pack (Workshop 849231601, `rimsenal.EVP`) shows whether the tool works on weapons that it was not built with. The test was committed first and was not changed afterwards. The mod was loaded before MW2 and CE. `export` and `check` confirm the order of the loaded mods, and `test` used the same settings.

| Weapon | Second side | Slots | Result on the first run |
| --- | --- | --- | --- |
| `Gun_FragcatRifle` | 40 mm launcher, 1 round | Sight, muzzle, side | Passed |
| `Gun_ThundercatRifle` | EMP emitter, 15 charges | Sight, muzzle, side | Passed |
| `Gun_ThumpercatCarbine` | Launcher, 3 rounds | Muzzle, side. A sight is already drawn. | Passed |

- **The tool lacked nothing for these weapons.** `export`, `check` and `test` ran without a change. `check` found no faults on 82 weapons.
- **Repeated runs:** two more runs of all three weapons passed as well.
- **Fault check:** with a temporary build that swapped the ammunition of the Fragcat, emptied the Thundercat's emitter on a part change and lost the Thumpercat's selection after loading, all three failed for the right reason.
- **Work by hand:** the slots and positions in `tools/pilots/rimsenal-cats.toml`. They were placed from the sprites, and all 33 pictures of the preview were looked at. Nobody has looked at them in the game.

**What this does not show.** CE replaces Rimsenal's own launcher component with the one that the test already knows. A mod with its own component for a second barrel would only be reported as not covered. The Thundercat uses five charges per shot. The test sees that charges are used, but does not check how many.

### Cost of this step

| Item | Result |
| --- | --- |
| Tool code | 250 added and 45 removed lines: 243 added in `TestMod.cs` and 7 in `weapon_tool.py`. Unit tests add 9. The change after the Rimsenal test is 0 lines. |
| Game runs | 16 in total: 8 while building and proving the test, of which 3 are the final full runs, and 8 with Rimsenal. None crashed or timed out. |
