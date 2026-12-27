# A tool for adding MW2 slots to other CE weapons

Plan for [issue #6](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/6), written on 2026-12-27. Nothing in it is implemented yet.

## Terms

| Term | Meaning |
| --- | --- |
| MW2, CE | ModularWeapons 2 and Combat Extended, the two mods this patch connects |
| Slot, mount | A place on a weapon that accepts parts at the MW2 workbench, and the MW2 definition that decides which parts fit |
| Position (`at`) | Where a slot sits on the weapon's picture, as a fraction of the picture's width from its center |
| Effective definition | What the game holds for a weapon after inheritance and every loaded patch |
| Finished weapons | The 78 weapons that already have slots. 77 come from `tools/weapons.toml` and `tools/weapons/*.toml`. The M72 is written by hand. |

## Recommendation

**Build it, but as a drafting tool with a review step.** The tool should read the weapon, propose slots and positions, draw them and check the result. A person or an AI must look at every slot before it is accepted.

- **Start with reading definitions.** This is the largest gap. The current checker cannot process the patch that turns another mod's gun into a CE weapon.
- **Automate heights and muzzles, not whole placements.** In a test on 41 finished weapons, the tool put 19 of 20 muzzles and 22 of 23 sight heights in the right place. It got side devices right in only 5 of 41 cases.
- **Do not promise time savings.** None were measured. The dated reports suggest that placement was already quick, and that investigation and game tests took longer.
- **Decide again after the first pilot weapon.** Steps 1 and 2 are useful even if the rest is dropped.

## What the issue asks for and what exists

Checked against the code at `6832009`.

| Issue #6 asks for | Today | Still missing |
| --- | --- | --- |
| Resolve load folders, inheritance, patches and textures | `check_package.py` reads raw definitions and applies this fork's own patches | Inheritance, other mods' patches, and folders that depend on another mod |
| Detect existing MW2 support | The checker rejects a second MW2 component in the package | Looking before anything is generated |
| Keep choices in data, with no weapon names in the generator | Done: the tables and `generate_weapons.py` | The checker still names weapons in `SINGLE_ITEMS`, `SHARED_BARRELS` and `RETIRED`, and folders are fixed in `package_mod.py` |
| Smallest possible XML, and no change on a second run | Done, with `--check` | Nothing |
| Preview through adapters, and flag loose layers | Done: `preview_mounts.py` | One weapon at a time, any mod's textures, and better warnings |
| Reuse a reviewed template | People copied positions by hand | A `draft` command |
| Keep reviewed positions | The tables are the only source, and nothing overwrites them | A mark that separates a draft from a reviewed position |
| Package and check all add-on combinations | Done for the three CE add-ons | Any other mod |
| Reproducible game tests | Not in the repository. Every report describes a temporary test mod that was removed | The whole test harness |
| Discover special behavior from components and verbs | Done by reading | A list of features and the test that each one needs |
| Measure time | Start and end times exist for the CE Armory batches only | A measured comparison |

### Outdated parts of the issue

- **The detachable M203 pilot is finished.** See the [consolidation plan](01-integrated-variants.md) and its [results](02-in-game-results.md).
- **The M72 already uses the medium sight mount** that the issue asks to verify.
- **"Extend the preview, which covers Phase 1"** is out of date. It now covers all four weapon folders, but it requires all three CE add-ons to be installed.
- **Reproducing the old floating sights from the first revision** is no longer a useful test. Deliberately wrong positions test the same thing without old files.
- **CE Guns and CE Armory as measuring opportunities** have passed. Both are finished.

## What the finished weapons taught us

The tool must handle or report these cases. Each one came up in the 82 reviewed weapons.

| Case | Example | What the tool should do |
| --- | --- | --- |
| Optic, brake or grip already drawn | SVD, Hecate II, M82A2 | Ask the reviewer. The definition does not say it. |
| Weapon with a `Bipod_` tag | M249, Kord | Refuse mounts that add a second bipod |
| Built-in second barrel | KSG, LeMat, AK-74 GL | Never add an underbarrel launcher. Request second-barrel tests. |
| Two modes with one magazine | BAR | Detect `oneAmmoHolder`. The C# code already handles it. |
| Second tube that feeds the same barrel | KSG | Ask. `shared_barrel` cannot be told from the definition alone. |
| Weapon that is used up or stacks | M72, AT4 | Detect the one-use verb and the stack limit, then propose `single_item` |
| Picture drawn at an angle | Kord | Read `equippedAngleOffset`, and also compare the outline. VWE's charge missile launcher is drawn diagonally but sets no angle. Only muzzle and side slots can be rotated today. |
| Muzzle part would replace a special sound or block an effect | LAS-40C, flamethrower | Ask |
| Weapon covers less than half of its picture | Five-seveN, Micro Uzi | Propose scale 0.75 |
| No suitable part | Four flintlocks | Allow "no slots" as a result, with a reason |

### New problems with weapons from other mods

These did not occur in the 82 weapons. Both were found in Vanilla Weapons Expanded (VWE).

1. **CE converts these guns with its own patch type.** `PatchOperationMakeGunCECompatible` replaces stats and the firing verb, adds the ammunition and fire-mode components, and can replace the texture. CE uses it for 3,125 weapon names. `check_package.py` cannot apply it and stops with an error. Without it, the VWE battle rifle has no `comps` entry, so this fork's generated patch finds nothing to add to.
2. **Unique variants inherit from the normal weapon.** VWE has 23 of them for the Odyssey expansion, and none sets its own `drawSize`. This patch doubles the size of the normal weapon, so the variant would inherit the double size. MW2 corrects this for eight vanilla variants in its own Odyssey patch. The generator must do the same for every definition that inherits from a target. The effect was read from the XML and was not seen in the game.

## How far each step can be automated

| Step | Automatic | Needs a decision or review |
| --- | --- | --- |
| Read the definition | Yes, for known patch types | Anything reported as unresolved |
| Detect special behavior | Components, verbs, tags, stack limit, angle | What an unknown component means |
| Choose slots | Rule out impossible mounts, and list the parts that a mount would add | What is already drawn, and which mount suits the weapon |
| Place slots | Muzzle, sight height and underbarrel height as a draft | Every position along the weapon, and both directions for side devices |
| Generate XML | Yes | No |
| Preview | Drawing, loose layers, comparison with a similar weapon | Whether the part sits in a believable place |
| Package and check | Yes | No |
| Game tests | Attach, remove, fire, reload, save and load, once the harness exists | Unexpected failures, and appearance in the game |

### Placement experiment

The experiment ran without the game, in under five seconds. It used the 35 table weapons from the first two phases to predict the 42 CE Armory weapons. The Kord was left out because it is drawn at an angle, so 41 weapons remain. The slots themselves were given. Only the positions were predicted.

A position counted as close when it was within 0.03 along the weapon and 0.01 in height. These limits were set before the run. They are about the size of corrections that reviewers made by hand. Settings were chosen on the first 35 weapons only.

**Methods compared:**

- **Typical position:** the median for the weapon type.
- **Similar weapon:** copy the position from the weapon with the most similar outline.
- **Outline:** take the place along the weapon from similar weapons, then read the height from the outline. For a muzzle, start from the front end of the barrel.

| Slot | Weapons | Typical position | Similar weapon | Outline | Outline, typical error (along / height) |
| --- | --- | --- | --- | --- | --- |
| Muzzle | 20 | 11 | 14 | **19** | 0.004 / 0.002 |
| Sight | 23 | 3 | 8 | **10** | 0.038 / 0.003 |
| Underbarrel | 11 | 7 | 7 | 7 | 0.021 / 0.006 |
| Side device | 41 | 7 | **11** | 5 | 0.030 / 0.015 |
| All slots | 95 | 28 | 40 | 41 | |

What this shows:

- **Muzzles can be drafted.** One of 20 was off.
- **Sight heights can be drafted.** The height was close on 22 of 23. The place along the rail was off on 13.
- **Side devices cannot.** They sit on a flat part of the body that the outline does not show. On slim rifles such as the M1917 and M1 Garand, the drafts were visibly too high.
- **Outline analysis is no better overall than copying a similar weapon.** Its value is limited to muzzles and heights.
- **Whole weapons still need work.** Only 3 of 41 had every slot close.
- **Slot choice cannot be copied from a similar picture.** The most similar weapon had the right sight mount for 22 of 42 weapons. Always choosing the most common one gave 24.

The underbarrel result rests on 11 weapons, so it is weak evidence.

**Limits of the measurement.** Each finished position is one good answer, not the only one. A sight can sit in several places on a rail, so some "misses" would pass a review. In one quick look at the drafts, most sights seemed usable. That look was not a formal review and is not counted above.

### Finding doubtful positions

- **The loose-layer check is not enough.** The drafts gave 382 single-part pictures, and the check flagged none, although 54 of the 95 positions were not close. The first hand-placed CE Armory drafts show the same: no loose layers, yet positions on 38 of 42 weapons were changed in review.
- **Disagreement between methods helps, but misses cases.** Flagging a slot when the outline and similar-weapon results differ marked 62 of 95 slots. It caught 41 of the 54 that were off and missed 13.

So a flag may decide the order of review, but it must not let a slot skip review. Other useful flags are a drawn angle, a small or 128-pixel picture, a mount that no similar weapon uses, and a part that extends beyond the outline.

### What a person must decide

1. Which slots suit the weapon, including what the picture already shows.
2. Where the sight and side device sit. The tool can offer up to three candidates.
3. Whether the parts change the weapon's role too much, such as a sniper scope on a short-range gun.
4. What to do with unknown components.

An AI can prepare answers with a reason for each. A person should approve them before a release.

## Commands and files

One entry point, `python tools/weapon_tool.py`, with these commands. The existing scripts stay and do the work behind it.

| Command | Input | Output |
| --- | --- | --- |
| `inspect` | Mod folders, active mods in load order, weapon names | One JSON record per weapon |
| `draft` | The record, and a weapon type | One table entry marked as a draft, with candidates and flags |
| `preview` | A table | One picture sheet per weapon |
| `build` | A table and an output folder | Patch files or a small mod folder |
| `check` | The output and the same mod folders | A list of problems |

**Mod folders** come from a local settings file that Git ignores, so nobody types five paths per command. It also names the active mods, because CE's patches for other mods load only when that mod is active.

**The inspect record** contains:

- Mod name, package ID, version and a hash of the files read
- Source file, parent definitions and definitions that inherit from the weapon
- Every patch that changed it
- Texture, size, angle, verbs, components, tags, stack limit, ammunition
- Existing MW2 support
- An `unresolved` list

**The table entry** keeps the current fields and adds two: `review` (`draft` or `accepted`) and `source` (the similar weapon or method). Entries without `review` count as accepted, so the current tables do not change. `draft` never changes an accepted slot. `build` refuses drafts unless `--allow-drafts` is given, and such output must not be released.

**Exit codes:** 0 for success, 1 for problems found, 2 for wrong input, 3 for an unsupported or unresolved weapon. An unresolved weapon produces no XML.

### Reading the effective definition

Use Python with the `lxml` package, and support a fixed list of patch types. CE's patch folders contain 47,346 operations. Ten patch types cover all but 49 of them. Python's built-in XML search rejects 4,211 of the 43,071 search paths in these files, which is why `lxml` is needed. It is not installed on the development computer and was not tried.

If an unsupported patch could touch the weapon, the tool must report it and stop. It must not guess. C# code can also change definitions after loading, and no offline reader can see that. The game harness in step 6 therefore writes out the real definition once per pilot and compares it.

Exporting every definition from the game instead would be more accurate, but each change of mods would need a game start. Keep it as the fallback if step 2 fails.

## Where new weapons live

| Place | Use it for | Recommendation |
| --- | --- | --- |
| The user's own output | Any weapon that a user patches for themselves | **Default.** `build` writes a small local mod with its own package ID that loads after this patch and requires it. |
| This patch | Weapons that passed all checks and that the maintainer agrees to support | One folder per source mod, loaded only when that mod is active |
| A separate published mod | A large set for one source mod | Not now. It adds a second release to maintain. |

The local mod must require this patch, because the slots use its C# code and definitions.

### Licence limits

This is a reading of the files, not legal advice.

| Content | What was found | Rule for the tool |
| --- | --- | --- |
| CE, CE Attachments, CE Guns, CE Armory | CC BY-NC-SA 4.0, according to their READMEs | Do not copy definitions or art. Name the source. |
| VWE | No licence file in the installed copy. Its Workshop page may state terms and was not read | Do not copy anything. Ask or read the terms before publishing support. |
| This patch | [Its own licence](../../../LICENCE) allows derived works but not plain redistribution | A user's local mod must not contain this patch's files |

- **Generated patches** contain names, texture paths and numbers written for this project. They contain no pictures and no copied definitions.
- **Inspect records and previews** contain other mods' data or art. Keep them in `artifacts/`, which Git ignores, and do not attach them to releases.
- **Test data in the repository** must use invented definitions and simple drawn shapes.

## Pilot weapons

### Ordinary: VWE battle rifle

`VWE_Gun_BattleRifle` from Vanilla Weapons Expanded (Workshop 1814383360) is installed, lists RimWorld 1.7 and has a CE patch.

- It has one firing verb, a 20-round magazine, and no bipod tag or second barrel.
- Its picture has a free top rail and a lower rail, so it can use all four slots.
- It covers both new problems: CE's conversion patch and an inheriting unique variant.
- The picture is 128 pixels wide, like the Taurus Judge.

A trial draft used the experiment's method and slots chosen by hand: long sight, assault muzzle, side and long underbarrel. It drew 22 parts with no loose layers, and they looked plausible. It was not reviewed closely or loaded in the game.

### Secondary function: needs one more mod

No installed weapon fits. VWE is the only installed mod outside CE, its add-ons and MW2 that defines ordinary ranged weapons, and CE gives a second barrel only to VWE's unique variants. Those also use random pictures and traits, so they are a good test of the "unsupported" answer.

| Candidate | Install | Why | Concern |
| --- | --- | --- | --- |
| **`VWE_Gun_GaussRifle`** (recommended) | Vanilla Weapons Expanded - Coilguns, Workshop 2375692535 | Two modes that share one magazine, like the BAR. The mod family is already in use. | A third-party list shows 1.7 support. Confirm it on the Workshop page. |
| `Gun_FragcatRifle` | Rimsenal's Augmented or Enhanced Vanilla pack, probably Workshop 849231601 | A rifle with its own 40 mm launcher and separate ammunition, which tests more | Only 1.6 support was found, and the package ID must match the one CE expects, `rimsenal.EVP` |

If the user does not want to install anything, use `VWE_Gun_ChargeRocketLauncher`. It fires in an arc, has selectable charges and is drawn at an angle that its definition does not state. That tests special behavior, but not a secondary function, so the acceptance criterion would stay open.

## Work steps

Each step is one small pull request to `develop`. Sizes are relative to each other, not hours.

| # | Step | Needs | Size | Done when |
| --- | --- | --- | --- | --- |
| 1 | **Local settings and free choice of mods.** Preview and checker read the settings file, and add-ons become optional. Move the weapon lists out of the checker into the tables. | None | Small | Generated files and preview pictures are byte-identical, and all eight configurations still pass |
| 2 | **`inspect`.** Load folders, inheritance, supported patch types, `unresolved` list. | 1 | Large | It agrees with the tables on texture, size, angle and bipod tag for all 78 weapons, reads the VWE battle rifle, and reports the VWE unique variant as unsupported |
| 3 | **Pilot A by hand.** Add the battle rifle with today's tools plus `inspect`, and record the time. Fix the size of inheriting variants in the generator. | 2 | Small | Static checks pass, and times are recorded |
| | **Decision point 1** | | | See below |
| 4 | **`draft`.** Muzzle position, sight and underbarrel height, and similar weapons as candidates. Includes the experiment as a repeatable script. | 2 | Medium | It repeats the numbers above, and never changes an accepted slot |
| 5 | **`build` and `check` for other mods.** Local mod output, one-weapon preview, review marks. | 1, 2 | Medium | Building twice gives no difference, and deliberately broken output is rejected |
| 6 | **Game test harness.** A separate test mod in the repository that is never packaged. It picks tests by feature and writes the real definitions to a file. | 2 | Large | It repeats the basic checks on five finished weapons: AKM, KSG, BAR, AT4 and Kord |
| 7 | **Both pilots, complete.** Game tests and the measured comparison. | 3 to 6 | Medium | The acceptance list below is filled in |
| | **Decision point 2** | | | See below |
| 8 | **AI skill.** Instructions for driving the commands and reviewing pictures. | 7 | Small | It completes one new weapon without changing any tool |

Steps 4, 5 and 6 can run at the same time after step 2 if each stays in its own files.

### How to measure

The dated reports give a rough picture. The static work took about 4 minutes for 16 rifles, 3 for 9 handguns and 3 for 10 bipod weapons, starting from existing drafts. The five special weapons took 12 minutes of static work and 28 minutes of game tests. The time spent on the first drafts was not recorded, so these numbers cannot serve as a baseline.

For the comparison:

1. Use weapons that nobody has placed yet. Four VWE rifles are enough: battle rifle, service rifle, semi-automatic rifle and lever-action rifle.
2. Do two by hand and two with the tool. The battle rifle from step 3 is one of the two by hand. Use a fresh session for each, because doing the same weapon twice favors the second attempt.
3. Record total time, review time, number of changed positions, game starts, and tokens when visible.
4. Ask one reviewer to judge all four without knowing which method was used.

Four weapons can show a large difference, but not a small one. Report it that way.

### What to drop

| Result | Action |
| --- | --- |
| **Point 1:** `inspect` leaves most CE-patched guns unresolved | Replace the offline reader with an export from the game. Stop work on `draft` until that works. |
| **Point 1:** placing slots took only a small part of the time for pilot A | Skip step 4. Let people copy a similar weapon, and continue with steps 5 and 6. |
| **Point 2:** drafts needed as many changes as positions copied from a similar weapon | Remove the outline method, except for muzzles and sight heights |
| **Point 2:** the tool was not faster overall | Do not build the AI skill. Keep `inspect`, `check` and the harness, because they also find errors. |

Do not start a trained image model. There are 77 examples, and the hard slots are the ones where several answers are acceptable.

## Acceptance criteria

Revised from the issue.

- [ ] From a clean checkout, a contributor can follow the README to regenerate all existing patches with no difference. *(The old text asked for Phase 1 only.)*
- [ ] Deliberately floating, buried and misplaced parts appear in a test set, and the report states which ones the checks catch and which ones need a person. *(Replaces the check against the old revision.)*
- [ ] One ordinary weapon and one weapon with a secondary function from other mods work without their names in any tool code.
- [ ] An unsupported weapon gives a reason and the evidence needed for a review, and no XML.
- [ ] A variant that inherits from a patched weapon keeps its own size and components. *(New.)*
- [ ] With and without the other mod: expected weapons only, no new errors at startup, correct placement, and the tests for its features. Pending checks are listed.
- [ ] A second run changes nothing, and accepted positions are never overwritten.
- [ ] The comparison is recorded as described above, including results that do not favor the tool.
- [ ] No picture or copied definition from another mod is in the repository changes or the package. *(New.)*

The M203 follow-up in the issue is finished and can be removed.

## Decisions for the user

| # | Question | Recommendation |
| --- | --- | --- |
| 1 | Is a drafting tool with a full review acceptable, instead of full automation? | Yes. The measurements do not support more. |
| 2 | Where does output go by default? | A local mod for the user. Add weapons to this patch one source mod at a time. |
| 3 | Which pilot has the secondary function? | Install VWE - Coilguns after confirming 1.7 support, and use its gauss rifle |
| 4 | May the tools depend on `lxml`? | Yes, for `inspect` only. The preview already needs Pillow. |
| 5 | Should the test harness be in the repository? | Yes, in its own folder and never in the package. Otherwise each session writes it again. |
| 6 | Who approves positions? | An AI may prepare them. A person approves them before a release. |
| 7 | Should work stop after step 3 for a decision? | Yes. It is the first point with a real time measurement. |

## What was not checked

- **Nothing was run in the game.**
- The size problem with unique variants comes from reading the XML and MW2's own correction.
- `lxml` was not tried, and the effective definition of a pilot was not produced.
- 1.7 support of both mods that would need installing comes from search results, not from their files.
- VWE's licence terms were not found.
- The experiment had one set of accepted positions and no second reviewer.
