# Are the weapon tools useful?

Evaluation of steps 1 to 3 of the [weapon tool plan](03-weapon-tool-plan.md) for [issue #6](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/6). The questions and measures below were written on 2026-12-27, before any export code existed. Results are added after steps 2 and 3. A later change to a question or measure must be listed under "Changes to the method".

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

None.

## Results

To be added after steps 2 and 3.
