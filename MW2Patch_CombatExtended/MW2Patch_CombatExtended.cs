using CombatExtended;
using HarmonyLib;
using LudeonTK;
using ModularWeapons2;
using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using Verse;
using Verse.AI;
using static HarmonyLib.Code;
using static System.Net.Mime.MediaTypeNames;

namespace MW2Patch_CombatExtended {
    [StaticConstructorOnStartup]
    public class MW2Patch_CombatExtended {
        static MW2Patch_CombatExtended() {
            Log.Message("[MW2Patch_CE] Author of MW2 hates CE, so why I'm here???");
            var harmony = new Harmony("kaitorisenkou.ModularWeapons2.Patch_CE");

            harmony.Patch(
                AccessTools.PropertyGetter(typeof(BipodComp), nameof(BipodComp.ShouldSetUp)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_BipodShouldSetUp), null));
            harmony.Patch(
                AccessTools.Method(typeof(BipodComp), nameof(BipodComp.CompGetGizmosExtra)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_BipodCompGetGizmosExtra), null));
            MethodInfo[] Methods_BipodVerbProps = {
                AccessTools.Method(typeof(BipodComp), nameof(BipodComp.SetUpInvert)),
                AccessTools.Method(typeof(BipodComp), nameof(BipodComp.SetUpEnd)),
                AccessTools.Method(typeof(BipodComp), nameof(BipodComp.Notify_Unequipped))
            };
            foreach (var i in Methods_BipodVerbProps) {
                harmony.Patch(i, postfix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Postfix_BipodVerbProps), null));
            }
            harmony.Patch(
                AccessTools.Method(typeof(StatWorker_BipodDisplay), nameof(StatWorker_BipodDisplay.ShouldShowFor)),
                postfix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Postfix_BipodStatShouldShowFor), null));
            harmony.Patch(
                AccessTools.PropertyGetter(typeof(CompUnderBarrel), nameof(CompUnderBarrel.DefVerbProps)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_CompUB_DefVerbProps), null));
            harmony.Patch(
                AccessTools.Method(typeof(CompUnderBarrel), nameof(CompUnderBarrel.PostExposeData)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_CompUB_PostExposeData), null));
            harmony.Patch(
                AccessTools.Method(typeof(ThingWithComps), nameof(ThingWithComps.GetCompByDefType)),
                transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_GetCompByDefType), null));
            harmony.Patch(
                AccessTools.Method(typeof(CompAmmoUser), nameof(CompAmmoUser.TryStartReload)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_TryStartReload), null));
            harmony.Patch(
                AccessTools.Method(typeof(CompAmmoUser), nameof(CompAmmoUser.CompGetGizmosExtra)),
                postfix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Postfix_AmmoUserGizmos), null));
            harmony.Patch(
                AccessTools.Method(typeof(CompFireModes), nameof(CompFireModes.Initialize)),
                postfix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Postfix_CompFireModeInit), null));
            harmony.Patch(
                AccessTools.Method(typeof(CompFireModes), nameof(CompFireModes.InitAvailableFireModes)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_InitAvailableFireModes), null));
            harmony.Patch(
                AccessTools.Method(typeof(PawnCapacityUtility), nameof(PawnCapacityUtility.CalculateNaturalPartsAverageEfficiency)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_CalculateNaturalPartsAverageEfficiency), null));
            harmony.Patch(
                AccessTools.Method(typeof(StatWorker_Magazine), nameof(StatWorker_Magazine.GetValueUnfinalized)),
                prefix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Prefix_MagazineStatValueUnfinalized), null));
            harmony.Patch(
                AccessTools.Method(typeof(StatWorker_Magazine), nameof(StatWorker_Magazine.GetStatDrawEntryLabel)),
                transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_MagazineStatLabel), null));
            harmony.Patch(
                AccessTools.Method(typeof(StatWorker_Magazine), nameof(StatWorker_Magazine.GetExplanationUnfinalized)),
                transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_MagazinetExplanation), null));

            foreach (var name in CaliberStatMethods) {
                /*    from line 437-441
                 * 
                 *  static readonly string[] CaliberStatMethods = {
                 *      nameof(StatWorker_Caliber.ShouldShowFor),
                 *      nameof(StatWorker_Caliber.GetExplanationUnfinalized),
                 *      nameof(StatWorker_Caliber.GetStatDrawEntryLabel)
                 *  };
                 */
                harmony.Patch(
                    AccessTools.Method(typeof(StatWorker_Caliber), name),
                    transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_CaliberStat), null));
            }
            harmony.Patch(
                AccessTools.Method(typeof(StatWorker_Caliber), nameof(StatWorker_Caliber.GetInfoCardHyperlinks)),
                postfix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Postfix_CaliberHyperlinks), null));
            harmony.Patch(
                AccessTools.Method(typeof(Verb_LaunchProjectileCE), nameof(Verb_LaunchProjectileCE.TryCastShot)),
                transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_LaunchProjectileCE), null));
            harmony.Patch(
                AccessTools.Method(
                    typeof(Verb_LaunchProjectileCE), nameof(Verb_LaunchProjectileCE.ShiftVecReportFor),
                    new Type[] {typeof(LocalTargetInfo),typeof(IntVec3)}
                    ),
                transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_LaunchProjectileCE), null));
            harmony.Patch(
                AccessTools.Method(
                    typeof(Verb_LaunchProjectileCE), nameof(Verb_LaunchProjectileCE.ShiftVecReportFor),
                    new Type[] { typeof(GlobalTargetInfo)}
                    ),
                transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_LaunchProjectileCE), null));
            MethodInfo[] Methods_StatWorkerMelee1 = {
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeArmorPenetration),
                    nameof(CombatExtended.StatWorker_MeleeArmorPenetration.ShouldShowFor)),
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeArmorPenetration), 
                    nameof(CombatExtended.StatWorker_MeleeArmorPenetration.GetExplanationUnfinalized)),
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeArmorPenetration),
                    "GetFinalDisplayValue"),
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeDamageAverage),
                    nameof(CombatExtended.StatWorker_MeleeDamageAverage.ShouldShowFor)),
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeDamageAverage),
                    nameof(CombatExtended.StatWorker_MeleeDamageAverage.GetExplanationUnfinalized)),
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeDamageAverage),
                    nameof(CombatExtended.StatWorker_MeleeDamageAverage.GetValueUnfinalized))
            };
            foreach (var i in Methods_StatWorkerMelee1) {
                DebugLogMessage("[MW2CE]patching "+i.Name);
                harmony.Patch(i, transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_StatWorkerMelee), null));
            }
            MethodInfo[] Methods_StatWorkerMelee2 = {
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeDamage),
                    nameof(CombatExtended.StatWorker_MeleeDamage.GetExplanationUnfinalized)),
                AccessTools.Method(
                    typeof(CombatExtended.StatWorker_MeleeDamage),
                    "GetFinalDisplayValue")
            };
            foreach (var i in Methods_StatWorkerMelee2) {
                DebugLogMessage("[MW2CE]patching " + i.Name);
                harmony.Patch(i, transpiler: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(Transpiler_StatWorkerMeleeDmg), null));
            }

            /*
#if DEBUG
            harmony.Patch(
                AccessTools.Method(typeof(Verb), "IsStillUsableBy"),
                postfix: new HarmonyMethod(typeof(MW2Patch_CombatExtended), nameof(DebugPostfix_IsStillUsableBy), null));
#endif
            */

            Log.Message("[MW2Patch_CE] Harmony patch complete.");

            MW2Mod.CEBreakPoint_PostOpenGunsmith += MW2CE_BreakpointActions.PostOpenGunsmith;
            MW2Mod.CEBreakPoint_RefleshParts += MW2CE_BreakpointActions.RefleshParts;
            Log.Message("[MW2Patch_CE] Breakpoints initalized.");
            MW2Mod.statDefsForceNonImmutable.AddRange(new StatDef[]
            {
                CE_StatDefOf.MagazineCapacity,
                CE_StatDefOf.BurstShotCount,
                CE_StatDefOf.ReloadTime,
                CE_StatDefOf.ReloadSpeed
            });
            if (CE_StatDefOf.BurstShotCount.parts == null) {
                CE_StatDefOf.BurstShotCount.parts = new List<StatPart>();
            }
            CE_StatDefOf.BurstShotCount.parts.Add(new StatPart_BurstShotCount_MW2CE { parentStat = CE_StatDefOf.BurstShotCount });
            if (CE_StatDefOf.ReloadTime.parts == null) {
                CE_StatDefOf.ReloadTime.parts = new List<StatPart>();
            }
            CE_StatDefOf.ReloadTime.parts.Add(new StatPart_ReloadTime_MW2CE { parentStat = CE_StatDefOf.ReloadTime });
            MW2Mod.lessIsBetter.AddRange(new string[] {
                CE_StatDefOf.Bulk.label.CapitalizeFirst(),
                CE_StatDefOf.Recoil.label.CapitalizeFirst(),
                CE_StatDefOf.ShotSpread.label.CapitalizeFirst(),
                CE_StatDefOf.SwayFactor.label.CapitalizeFirst(),
                CE_StatDefOf.CE_RangedWeapon_RecoilMultiplier.label.CapitalizeFirst()
            });
            MW2Mod.verbTypes_ActivateTacDevice.AddRange(new Type[] {
                typeof(Verb_LaunchProjectileCE)
            });
            CombatExtended.Compatibility.Patches.UsedAmmoCallbacks.Add(UsedAmmoInParts);
            Log.Message("[MW2Patch_CE] Misc initializations complete.");
        }
        public static IEnumerable<ThingDef> UsedAmmoInParts() {
            foreach (var i in DefDatabase<ModularPartsDef>.AllDefsListForReading) {
                var ammoset = i?.GetModExtension<MW2PartsExtension_CEAmmoUser>()?.ammoSetOverride;
                if (ammoset != null){
                    foreach(var j in ammoset.ammoTypes) {
                        yield return j.ammo;
                    }
                }
                // Without this, CE leaves launcher ammo that no weapon definition uses uncraftable.
                var launcherAmmoSet = i?.GetModExtension<MW2PartsExtension_CEUnderbarrel>()?.underBarrelProps?.propsUnderBarrel?.ammoSet;
                if (launcherAmmoSet != null) {
                    foreach (var j in launcherAmmoSet.ammoTypes) {
                        yield return j.ammo;
                    }
                }
            }
        }

        [Conditional("DEBUG")]
        public static void DebugLogMessage(object obj) {
            Log.Message(obj);
        }

        [Conditional("DEBUG")]
        public static void DebugLogWarning(object obj) {
            Log.Warning(obj.ToString());
        }

        [Conditional("DEBUG")]
        public static void DebugLogError(object obj) {
            Log.Error(obj.ToString());
        }
#if DEBUG
        [DebugAction("ModularWeapons2", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void EnsureBayonetTool() {
            var def = DefDatabase<ModularPartsDef>.GetNamed("Muzzle_ARBayonet");
            if (def?.effects.tools != null) {
                foreach (var i in def.effects.tools) {
                    DebugLogMessage("[MW2] tool: " + i.label + "(" + i.GetType().ToString() + ")");
                }
            } else {
                DebugLogMessage("[MW2] bayonet def" + def != null ? "found, no tools" : "not found");
            }
        }
#endif

        static bool Prefix_BipodShouldSetUp(ref bool __result, BipodComp __instance) {
            if(__instance!=null && __instance.Props.catDef == MW2CE_DefOf.MW2CE_noBipod) {
                __result = false;
                return false;
            }
            return true;
        }
        static bool Prefix_BipodCompGetGizmosExtra(ref IEnumerable<Gizmo> __result, BipodComp __instance) {
            if (__instance != null && __instance.Props.catDef == MW2CE_DefOf.MW2CE_noBipod) {
                __result = Enumerable.Empty<Gizmo>();
                return false;
            }
            return true;
        }

        // CE resets the verb props to those of the ThingDef in these methods, without the parts and the underbarrel.
        static void Postfix_BipodVerbProps(BipodComp __instance) {
            MW2CE_BreakpointActions.RefreshVerbProps(__instance);
        }

        static void Postfix_BipodStatShouldShowFor(StatRequest req, ref bool __result) {
            if (!__result)
                return;
            Thing thing = req.Thing;
            if (thing == null) {
                __result =
                    !(req.Def is ThingDef) ||
                    !((ThingDef)req.Def).comps.Any(
                        t => t is CompProperties_BipodComp cpbc &&
                        cpbc.catDef == MW2CE_DefOf.MW2CE_noBipod
                        );
            } else {
                var comp = thing.TryGetComp<BipodComp>();
                __result = comp == null || comp.Props.catDef != MW2CE_DefOf.MW2CE_noBipod;
            }
        }

        static bool Prefix_CompUB_DefVerbProps(ref VerbProperties __result, CompUnderBarrel __instance) {
            if (__instance._defVerbProps != null) {
                return true;
            }
            var compMW = __instance.parent.TryGetComp<CompModularWeapon>();
            if (compMW != null) {
                __instance._defVerbProps = compMW.VerbPropertiesForOverride.FirstOrFallback(null);
            }
            return true;
        }
        static void Prefix_CompUB_PostExposeData(CompUnderBarrel __instance) {
            if (Scribe.mode == LoadSaveMode.PostLoadInit && __instance.usingUnderBarrel) {
                RestoreUnderBarrel(__instance);
            }
        }
        /// <summary>
        /// While a save loads, CE applies the selected underbarrel's settings before MW2 refreshes the parts.
        /// The weapon still has the props from its def then, so set the attached part's props first.
        /// </summary>
        static void RestoreUnderBarrel(CompUnderBarrel compUB) {
            var compMW = compUB.parent.TryGetComp<CompModularWeapon>();
            if (compMW == null) {
                return;
            }
            // The mounts still describe the default parts here, so GetFirstModExtensionsFromParts can not be used.
            var partProp = compMW.AttachedParts?
                .Select(t => t?.GetModExtension<MW2PartsExtension_CEUnderbarrel>()?.underBarrelProps)
                .FirstOrFallback(t => t != null, null);
            if (partProp != null) {
                compUB.props = partProp;
            }
            if (compUB.Props?.propsUnderBarrel != null) {
                return;
            }

            // The part no longer exists. Go back to the main gun and its magazine.
            compUB.usingUnderBarrel = false;
            var compAmmo = compUB.CompAmmo;
            if (compAmmo != null && compUB.mainGunLoadedAmmo != null) {
                compAmmo.CurrentAmmo = compUB.mainGunLoadedAmmo;
                compAmmo.SelectedAmmo = compUB.mainGunLoadedAmmo;
                compAmmo.CurMagCount = compUB.mainGunMagCount;
            }
        }
        // A reload interrupts the gunsmith job. If the materials are already at the station, the job can not be resumed.
        static bool Prefix_TryStartReload(CompAmmoUser __instance) {
            return !IsCustomizingWeapon(__instance.Wielder);
        }
        static IEnumerable<Gizmo> Postfix_AmmoUserGizmos(IEnumerable<Gizmo> __result, CompAmmoUser __instance) {
            var customizing = IsCustomizingWeapon(__instance.Wielder);
            foreach (var gizmo in __result) {
                if (customizing && gizmo is Command_Reload) {
                    gizmo.Disable(__instance.Wielder.jobs.curDriver.GetReport().CapitalizeFirst());
                }
                yield return gizmo;
            }
        }
        static bool IsCustomizingWeapon(Pawn pawn) {
            return pawn?.jobs?.curDriver is JobDriver_ConsumeIngredientsForGunsmith;
        }
        static void Postfix_CompFireModeInit(/*CompFireModes __instance, */ref Verb ___verbInt) {
            ___verbInt = null;
        }
        static void Prefix_InitAvailableFireModes(CompFireModes __instance) {
            // CE clears the fire modes here but not the aim modes, so they would be added again on every rebuild.
            if (__instance.parent.TryGetComp<CompModularWeapon>() != null) {
                __instance.AvailableAimModes.Clear();
            }
        }

        /// <summary>
        /// Rimworld本体のバグ修正
        /// 
        /// if (this.comps[i].props.compClass == def.compClass)
        ///         |
        ///         V
        /// if (this.comps[i].props!=null && this.comps[i].props.compClass == def.compClass)
        /// </summary>
        static IEnumerable<CodeInstruction> Transpiler_GetCompByDefType(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            int patchCount = 0;
            var instructionList = instructions.ToList();
            var targetInfo = AccessTools.Field(typeof(ThingComp), nameof(ThingComp.props));
            for (int i = 0; i < instructionList.Count; i++) {
                if (instructionList[i].opcode == OpCodes.Ldfld && (FieldInfo)instructionList[i].operand == targetInfo) {
                    patchCount++; 
                    DebugLogMessage("[MW2_CE] Transpiler_GetCompByDefType: 1");
                    for (int j = i; j < instructionList.Count; j++) {
                        if (instructionList[j].opcode == OpCodes.Brfalse_S) {
                            var brCode = new CodeInstruction(OpCodes.Brfalse, instructionList[j].operand);
                            patchCount++;
                            DebugLogMessage("[MW2_CE] Transpiler_GetCompByDefType: 2");
                            instructionList.InsertRange(i+1, new CodeInstruction[] {
                                brCode,
                                new CodeInstruction(instructionList[i-4]),
                                new CodeInstruction(instructionList[i-3]),
                                new CodeInstruction(instructionList[i-2]),
                                new CodeInstruction(instructionList[i-1]),
                                new CodeInstruction(instructionList[i])
                                });
                            break;
                        }
                    }
                    break;
                }
            }
            if (patchCount < 2) {
                Log.Error("[MW2_CE]patch failed : Transpiler_GetCompByDefType (patchCount:" + patchCount + ")");
            }
            DebugLogMessage("[MW2_CE] Transpiler_GetCompByDefType done");
            return instructionList;
        }

        static bool Prefix_CalculateNaturalPartsAverageEfficiency(ref float __result, HediffSet diffSet, BodyPartGroupDef bodyPartGroup) {
            CompModularWeapon compMW = diffSet?.pawn?.equipment?.Primary?.TryGetComp<CompModularWeapon>();
            bool flag = compMW?.Tools.Any(t => t.linkedBodyPartsGroup == bodyPartGroup) ?? false;
            bool result;
            if (flag) {
                __result = 1f;
                result = false;
            } else {
                result = true;
            }
            return result;
        }

        static bool Prefix_MagazineStatValueUnfinalized(StatRequest req, ref float __result) {
            var compMW = req.Thing?.TryGetComp<CompModularWeapon>();
            if (compMW == null) {
                return true;
            }
            var ammoUser = req.Thing.TryGetComp<CompAmmoUser>();
            if (ammoUser == null) {
                return true;
            }
            __result = ammoUser.Props.magazineSize;
            return false;
        }
        /// <summary>
        /// result = GetMagSize(optionalReq).ToString() + " / " + compProperties_AmmoUser2.reloadTime...
        ///         |
        ///         V
        /// result = GetMagSize(optionalReq).ToString() + " / " + GetReloadTimeForStatLabel(...
        /// </summary>
        static IEnumerable<CodeInstruction> Transpiler_MagazineStatLabel(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            int patchCount = 0;
            var instructionList = instructions.ToList();
            var targetInfo = AccessTools.Field(typeof(CompProperties_AmmoUser), nameof(CompProperties_AmmoUser.reloadTime));
            for (int i = 0; i < instructionList.Count; i++) {
                if (instructionList[i].opcode == OpCodes.Ldfld && (FieldInfo)instructionList[i].operand == targetInfo) {
                    instructionList.InsertRange(i + 1, new CodeInstruction[] {
                        new CodeInstruction(OpCodes.Ldarg_S,4),
                        new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetReloadTimeForStatLabel)))
                    });
                    patchCount++;
                }
                if (patchCount > 100) {
                    Log.Error("[MW2_CE]patch failed : Transpiler_MagazineStatLabel (infinity loop detected)");
                    return instructions;
                }
            }
            if (patchCount < 2) {
                Log.Error("[MW2_CE]patch failed : Transpiler_MagazineStatLabel (patchCount:" + patchCount + ")");
            }
            DebugLogMessage("[MW2_CE] Transpiler_MagazineStatLabel done");
            return instructionList;
        }
        static IEnumerable<CodeInstruction> Transpiler_MagazinetExplanation(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            int patchCount = 0;
            var instructionList = instructions.ToList();
            var targetInfo1 = AccessTools.Field(typeof(CompProperties_AmmoUser), nameof(CompProperties_AmmoUser.magazineSize));
            var targetInfo2 = AccessTools.Field(typeof(CompProperties_AmmoUser), nameof(CompProperties_AmmoUser.reloadTime));
            for (int i = 0; i < instructionList.Count; i++) {
                if (instructionList[i].opcode == OpCodes.Ldfld && (FieldInfo)instructionList[i].operand == targetInfo1) {
                    instructionList.InsertRange(i + 1, new CodeInstruction[] {
                        new CodeInstruction(OpCodes.Ldarg_1),
                        new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetMagSizeForStatLabel)))
                    });
                    patchCount++;
                }
                if (instructionList[i].opcode == OpCodes.Ldfld && (FieldInfo)instructionList[i].operand == targetInfo2) {
                    instructionList.InsertRange(i + 1, new CodeInstruction[] {
                        new CodeInstruction(OpCodes.Ldarg_1),
                        new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetReloadTimeForStatLabel)))
                    });
                    patchCount++;
                }
                if (patchCount > 100) {
                    Log.Error("[MW2_CE]patch failed : Transpiler_MagazineStatLabel (infinity loop detected)");
                    return instructions;
                }
            }
            if (patchCount < 2) {
                Log.Error("[MW2_CE]patch failed : Transpiler_MagazineStatLabel (patchCount:" + patchCount + ")");
            }
            DebugLogMessage("[MW2_CE] Transpiler_MagazineStatLabel done");
            return instructionList;
        }
        static readonly string[] CaliberStatMethods = {
            nameof(StatWorker_Caliber.ShouldShowFor),
            nameof(StatWorker_Caliber.GetExplanationUnfinalized),
            nameof(StatWorker_Caliber.GetStatDrawEntryLabel)
        };
        /// <summary>
        /// GunDef(req)?.GetCompProperties&lt;CompProperties_AmmoUser&gt;()?.ammoSet
        ///         |
        ///         V
        /// GetAmmoSetForCaliberStat(GunDef(req)?.GetCompProperties&lt;CompProperties_AmmoUser&gt;()?.ammoSet, req)
        /// </summary>
        static IEnumerable<CodeInstruction> Transpiler_CaliberStat(IEnumerable<CodeInstruction> instructions, MethodBase original) {
            int patchCount = 0;
            var targetInfo = AccessTools.Field(typeof(CompProperties_AmmoUser), nameof(CompProperties_AmmoUser.ammoSet));
            // Argument 0 is the instance.
            var requestIndex = 1 + Array.FindIndex(original.GetParameters(), t => t.ParameterType == typeof(StatRequest));
            foreach (var instruction in instructions) {
                yield return instruction;
                if (instruction.LoadsField(targetInfo)) {
                    yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)requestIndex);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetAmmoSetForCaliberStat)));
                    patchCount++;
                }
            }
            if (patchCount != 1) {
                Log.Error("[MW2_CE]patch failed : Transpiler_CaliberStat (" + original.Name + ", patchCount:" + patchCount + ")");
            }
        }
        static IEnumerable<Dialog_InfoCard.Hyperlink> Postfix_CaliberHyperlinks(IEnumerable<Dialog_InfoCard.Hyperlink> __result, StatRequest statRequest) {
            var defaultSet = (statRequest.Def as ThingDef)?.GetCompProperties<CompProperties_AmmoUser>()?.ammoSet;
            var ammoSet = GetAmmoSetForCaliberStat(defaultSet, statRequest);
            if (ammoSet == defaultSet) {
                return __result;
            }
            return AmmoUtility.IsAmmoSystemActive(ammoSet)
                ? ammoSet.ammoTypes.Select(t => new Dialog_InfoCard.Hyperlink(t.ammo))
                : Enumerable.Empty<Dialog_InfoCard.Hyperlink>();
        }
        /// <summary>
        /// The ammo set of the main gun with its parts, whichever barrel is selected.
        /// </summary>
        public static AmmoSetDef GetAmmoSetForCaliberStat(AmmoSetDef defaultValue, StatRequest req) {
            return req.Thing?.TryGetComp<CompModularWeapon>()?.GetCompProps_AmmoUser()?.ammoSet ?? defaultValue;
        }
        public static float GetMagSizeForStatLabel(int defaultValue, StatRequest req) {
            if (req.HasThing) {
                var ammouser = req.Thing.TryGetComp<CompAmmoUser>();
                if (ammouser != null) {
                    return ammouser.Props.magazineSize;
                }
            }
            return defaultValue;
        }
        public static float GetReloadTimeForStatLabel(float defaultValue, StatRequest req) {
            if (req.HasThing) {
                var ammouser = req.Thing.TryGetComp<CompAmmoUser>();
                if (ammouser != null) {
                    return ammouser.Props.reloadTime;
                }
            }
            return defaultValue;
        }


        static IEnumerable<CodeInstruction> Transpiler_LaunchProjectileCE(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            int patchCount = 0;
            var instructionList = instructions.ToList();
            var targetInfo1 = AccessTools.Method(typeof(StatExtension), nameof(StatExtension.GetStatValue));
            var targetInfo2 = AccessTools.Field(typeof(CE_StatDefOf), nameof(CE_StatDefOf.ShotSpread));
            for (int i = 0; i < instructionList.Count; i++) {
                if (instructionList[i].opcode == OpCodes.Call && (MethodInfo)instructionList[i].operand == targetInfo1 &&
                    instructionList[i-3].opcode == OpCodes.Ldsfld && (FieldInfo)instructionList[i-3].operand == targetInfo2
                    ) {
                    instructionList.InsertRange(i + 1, new CodeInstruction[] {
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetOverriddenShotSpread)))
                    });
                    patchCount++;
                }
            }
            if (patchCount < 1) {
                Log.Error("[MW2_CE]patch failed : Transpiler_TryCastShotLPCE (patchCount:" + patchCount + ")");
            }
            DebugLogMessage("[MW2_CE] Transpiler_TryCastShotLPCE done");
            return instructionList;
        }
        public static float GetOverriddenShotSpread(float defaultValue, Verb_LaunchProjectileCE verb) {
            DebugLogMessage("[MW2CE] GetOverriddenShotSpread: defaultValue " + defaultValue);
            var eq = verb?.EquipmentSource;
            if (eq == null) {
                return defaultValue;
            }
            var compUB = eq.TryGetComp<CompUnderBarrel>();
            if (compUB == null || !compUB.usingUnderBarrel) {
                return defaultValue;
            }
            var ext =
                verb?.EquipmentSource?.TryGetComp<CompModularWeapon>()?
                .GetAllModExtensionsFromParts<MW2PartsExtension_CEUnderbarrel>();
            if (ext == null) {
                return defaultValue;
            }
            foreach(var i in ext) {
                if (i.ShotSpreadOverride >= 0) {
                    DebugLogMessage("[MW2CE] override in GetOverriddenShotSpread -> " + i.ShotSpreadOverride);
                    return i.ShotSpreadOverride;
                }
            }
            return defaultValue;
        }


        static IEnumerable<CodeInstruction> Transpiler_StatWorkerMelee(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            int patchCount = 0;
            var instructionList = instructions.ToList();
            var targetInfo = AccessTools.Method(typeof(CE_Utility), "GetThingDefTools");
            for (int i = 0; i < instructionList.Count; i++) {
                if (instructionList[i].opcode == OpCodes.Call && (MethodInfo)instructionList[i].operand == targetInfo
                    ) {
                    instructionList.InsertRange(i + 1, new CodeInstruction[] {
                        new CodeInstruction(OpCodes.Ldarg_1),
                        new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetToolsForMeleeStat)))
                    });
                    patchCount++;
                }
            }
            if (patchCount < 1) {
                Log.Error("[MW2_CE]patch failed : Transpiler_StatWorkerMelee (patchCount:" + patchCount + ")");
            }
            DebugLogMessage("[MW2_CE] Transpiler_StatWorkerMelee done");
            return instructionList;
        }
        static IEnumerable<CodeInstruction> Transpiler_StatWorkerMeleeDmg(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            int patchCount = 0;
            var instructionList = instructions.ToList();
            var targetInfo = AccessTools.Field(typeof(ThingDef), nameof(ThingDef.tools));
            for (int i = 0; i < instructionList.Count; i++) {
                if (instructionList[i].opcode == OpCodes.Ldfld && (FieldInfo)instructionList[i].operand == targetInfo
                    ) {
                    instructionList.InsertRange(i + 1, new CodeInstruction[] {
                        new CodeInstruction(OpCodes.Ldarg_1),
                        new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MW2Patch_CombatExtended), nameof(GetToolsForMeleeStat)))
                    });
                    patchCount++;
                }
            }
            if (patchCount < 1) {
                Log.Error("[MW2_CE]patch failed : Transpiler_StatWorkerMeleeDmg (patchCount:" + patchCount + ")");
            }
            DebugLogMessage("[MW2_CE] Transpiler_StatWorkerMeleeDmg done");
            return instructionList;
        }
        public static List<Tool> GetToolsForMeleeStat(List<Tool> original, StatRequest req) {
            if (!req.HasThing) return original;
            var comp=req.Thing.TryGetComp<CompModularWeapon>();
            if (comp == null) return original;
            return original.Concat(comp.Tools).ToList();
        }

        static void DebugPostfix_IsStillUsableBy(Pawn pawn, Verb __instance, bool __result) {
            if (!__instance.Available()) {
                DebugLogMessage("[MW2CE]not Available()");
            }
            if (!__instance.DirectOwner.VerbsStillUsableBy(pawn)) {
                DebugLogMessage("[MW2CE]not VerbsStillUsableBy(pawn)");
            }
            var dmg = __instance.verbProps.GetDamageFactorFor(__instance, pawn);
            if (dmg == 0f) {
                
            }
            DebugLogMessage("[MW2CE]GetDamageFactorFor(__instance, pawn): " + dmg);
            DebugLogMessage("[MW2CE]HediffCompSource: " + __instance.HediffCompSource?.ToString());
            DebugLogMessage("[MW2CE]AdjustedLinkedBodyPartsGroup: " + __instance.verbProps?.AdjustedLinkedBodyPartsGroup(__instance.tool)?.ToString());
            if (__instance.verbProps.category == VerbCategory.Ignite) {
                DebugLogMessage("[MW2CE]VerbCategory.Ignite");
            }
            if ((__instance.tool as ToolCE)?.restrictedGender != Gender.None) {
                DebugLogMessage("[MW2CE]!= Gender.None");
            }
            if (!__result) {
                DebugLogMessage("[MW2CE]" + __instance.ToString() + " is NOT usable by " + pawn.Label);
            } else {
                DebugLogMessage("[MW2CE]" + __instance.ToString() + " is usable by " + pawn.Label);
            }
        }
    }
}
