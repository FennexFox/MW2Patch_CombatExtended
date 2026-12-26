# Working on MW2Patch_CombatExtended

These instructions apply throughout the repository unless a closer AGENTS.md supplies more specific guidance. English is the default for repository documentation, issues, milestones, pull requests, and code comments.

## Project and sources

This mod connects the ModularWeapons 2 (MW2) gunsmith workbench and parts system to Combat Extended (CE). Follow the load order in README.md: ModularWeapons 2, Combat Extended, then this patch. The [compatibility roadmap](https://github.com/FennexFox/MW2Patch_CombatExtended/issues/4) records the target weapons and phase dependencies. Support RimWorld 1.7 only.

- Inspect the matching RimWorld version and add-on definitions before editing. Use exact defName values, including upstream spelling. Read inherited definitions and conditional patches when determining the effective configuration.
- The C# solution contains the integration code. Start with MW2Patch_CombatExtended.cs and the relevant MW2PartsExtension_CE* file for changes to ammunition, fire modes, bipods, or underbarrel behavior. For weapon-specific slots and graphics, inspect the XML shipped with the matching MW2 and [patch release](https://github.com/kaitorisenkou/MW2Patch_CombatExtended/releases). Release archives can contain assets absent from the source checkout.
- Make changes in the repository. Treat installed Workshop copies as reference inputs. Keep optional add-on definitions conditional so each supported add-on can load independently. Preserve weapon identifiers and saved configurations from published versions. During pre-release development, test save/load with the current definitions and omit migrations for superseded development builds.
- Keep edits scoped to the issue. Preserve unrelated worktree changes and keep local binaries, workshop dependencies, build output, and player logs out of commits.

## Verification

- For C# changes, build MW2Patch_CombatExtended.sln using the build procedure in README.md. Check the project reference paths for Harmony, RimWorld, CE, and MW2 before diagnosing a build failure.
- For XML changes, check that each target and part resolves with the intended mods loaded. Inspect startup logs for patch failures. Test the base configuration, the affected add-on, and any add-on combination whose behavior the change touches.
- At the gunsmith workbench, fit and remove the affected parts, inspect sprite alignment, and save and reload a modified weapon. Exercise the CE features that the weapon uses. For the KSG, this includes switching and reloading both magazines after customization.
- Record the game and mod versions, configurations tested, and observed results. Identify checks still pending, especially when only source inspection or a build was possible.

## Delegation

These rules apply to every coding agent. Delegate when a bounded investigation or implementation can proceed independently. Handle small tasks directly when delegation would add more overhead than it saves.

- The main session plans the change, divides the work, resolves conflicting evidence and runs the final checks. It checks consequential claims against the source or a reproducible game observation.
- Give each worker a fresh, narrow context, a concrete question and an expected deliverable. Assign separate write scopes to concurrent workers.
- Ask for inspected paths or symbols, observed results, checks run and unresolved assumptions.
- Start with the least expensive worker that can do the task reliably. Raise the reasoning effort when a result needed more checking. Use a more capable model when it missed interactions between MW2 parts, CE components, XML inheritance or save state.

Keep model choices, agent roles and other tool settings in your own local configuration. Git ignores `.claude/`, `.codex/`, `.serena/`, `.vscode/`, `CLAUDE.local.md`, `.graphifyignore` and `graphify-out/`.
