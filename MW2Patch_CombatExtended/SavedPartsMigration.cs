using HarmonyLib;
using ModularWeapons2;
using System;
using System.Collections.Generic;
using Verse;

namespace MW2Patch_CombatExtended {
    /// <summary>
    /// MW2 saves the mount of each fitted part and drops the part if the weapon no longer has that mount.
    /// Some weapons got other mounts after fork-0.4.1. This moves the parts from older saves to them.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class SavedPartsMigration {
        // No definition uses this mount any more. Its parts now belong to MountMuzzle_Assault itself.
        const string RemovedMount = "MW2CE_MountMuzzle_AssaultNoBayonet";

        static readonly string[] BoltActionSight = { "MountSight_Long", "MountSight_BoltAction" };
        static readonly string[] LowerDevice = { "MountTacDevice_Side", "MountTacDevice_Under" };
        static readonly string[] PistolRail = { "MountTacDevice_Side", "MountUnderbarrel_Pistol" };
        // The old and the new mount for each weapon.
        static readonly Dictionary<string, string[][]> MovedMounts = new Dictionary<string, string[][]> {
            { "CE_Gun_SKS", new[] { BoltActionSight } },
            { "CE_Gun_M1917Enfield", new[] { BoltActionSight } },
            { "CE_Gun_M1Garand", new[] { BoltActionSight } },
            { "CE_Gun_MosinNagant", new[] { BoltActionSight } },
            { "CE_Gun_MosqueFAL", new[] { BoltActionSight } },
            { "CE_Gun_SWGovernor", new[] { LowerDevice } },
            { "CE_Gun_TaurusJudge", new[] { LowerDevice } },
            { "CE_Gun_FNFiveSeven", new[] { PistolRail } },
            { "CE_Gun_Jericho", new[] { PistolRail } },
            { "CE_Gun_Deagke", new[] { PistolRail, new[] { "MountSight_Micro", "MountSight_Short" } } },
            { "CE_Gun_AKTwelve", new[] { new[] { "MountUnderbarrel_AK", "MountUnderbarrel_AKRail" } } }
        };
        // The mounts below the barrel take their own versions of the side devices.
        static readonly Dictionary<string, string> MovedParts = new Dictionary<string, string> {
            { "TacDevice_Side_Flashlight", "TacDevice_Under_Flashlight" },
            { "TacDevice_Side_LaserRed", "TacDevice_Under_LaserRed" },
            { "TacDevice_Side_LaserGreen", "TacDevice_Under_LaserGreen" }
        };

        static SavedPartsMigration() {
            var harmony = new Harmony("FennexFox.MW2Patch_CombatExtended.SavedParts");
            harmony.Patch(
                AccessTools.Method(typeof(BackCompatibility), nameof(BackCompatibility.BackCompatibleDefName)),
                postfix: new HarmonyMethod(typeof(SavedPartsMigration), nameof(Postfix_BackCompatibleDefName)));
            harmony.Patch(
                AccessTools.Method(typeof(CompModularWeapon), "SolveAttachHelpers"),
                prefix: new HarmonyMethod(typeof(SavedPartsMigration), nameof(Prefix_SolveAttachHelpers)));
        }

        static void Postfix_BackCompatibleDefName(Type defType, ref string __result) {
            if (__result == RemovedMount && defType == typeof(ModularPartsMountDef)) {
                __result = "MountMuzzle_Assault";
            }
        }

        // MW2 looks up the fitted parts here after loading and for the player's saved presets.
        static void Prefix_SolveAttachHelpers(CompModularWeapon __instance, List<PartsAttachHelper> attachHelpers) {
            if (attachHelpers == null || !MovedMounts.TryGetValue(__instance.parent.def.defName, out var moves)) {
                return;
            }
            for (int i = 0; i < attachHelpers.Count; i++) {
                var helper = attachHelpers[i];
                foreach (var move in moves) {
                    if (helper.attachMountDef?.defName != move[0]) {
                        continue;
                    }
                    var part = helper.partsDef;
                    if (part != null && MovedParts.TryGetValue(part.defName, out var moved)) {
                        part = DefDatabase<ModularPartsDef>.GetNamed(moved);
                    }
                    attachHelpers[i] = new PartsAttachHelper(part, DefDatabase<ModularPartsMountDef>.GetNamed(move[1]));
                    break;
                }
            }
        }
    }
}
