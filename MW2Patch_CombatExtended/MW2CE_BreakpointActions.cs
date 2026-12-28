using CombatExtended;
using HarmonyLib;
using ModularWeapons2;
using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Verse;

namespace MW2Patch_CombatExtended {
    public static class MW2CE_BreakpointActions {
        public static void PostOpenGunsmith(Thing thing) {
            /* What to code here is:
             *   Unload magazine 
             *     then drop ammo on ground or put ammo to inventory
             *   
             *   If using underbarrel, switch to main gun
             *   
             *   DO NOT FORGET make both(B and UB) guns unloaded
             *   
             */
            var compAmmo = thing.TryGetComp<CompAmmoUser>();
            var compUB = thing.TryGetComp<CompUnderBarrel>();
            if (compAmmo != null) {
                if (compUB != null && compUB.Props?.propsUnderBarrel != null) {
                    if (!compUB.usingUnderBarrel) {
                        compUB.SwitchToUB();
                    }
                    compAmmo.TryUnload(true);
                    compUB.SwithToB();
                }
                compAmmo.TryUnload(true);
            }
        }
        public static void RefleshParts(CompModularWeapon comp) {
            /* What to code here is:
             *   Make following comp affected by CompModularWeapons;
             *     BipodComp
             *     CompFireModes
             *     CompAmmoUser
             *     CompUnderbarrel
             *     
             *   ** Done, need debug **
             */

            var thing = comp.parent;

            // While the underbarrel is selected, the ammo, fire mode and verb settings must stay those of the underbarrel.
            // CompUnderBarrel gets the main gun's settings below and applies them when the player switches back.
            var compUB = thing.TryGetComp<CompUnderBarrel>();
            var newProp_UnderBarrel = comp.GetCompProps_UnderBarrel();
            var oldProp_Launcher = compUB?.Props?.propsUnderBarrel;
            if (oldProp_Launcher != null && oldProp_Launcher != newProp_UnderBarrel?.propsUnderBarrel) {
                UnloadUnderBarrel(compUB);
            }
            var usingUB = compUB != null && compUB.usingUnderBarrel && newProp_UnderBarrel?.propsUnderBarrel != null;
            if (usingUB) {
                compUB.CompEq.PrimaryVerb.verbProps = newProp_UnderBarrel.verbPropsUnderBarrel;
            }

            var newProp_AmmoUser = comp.GetCompProps_AmmoUser();
            var newProp_FireModes = comp.GetCompProps_FireModes();
            var compAmmo = thing.TryGetComp<CompAmmoUser>();

            // Unload the main gun's rounds that no longer fit, while the comps still have the old settings.
            if (compAmmo != null && newProp_AmmoUser != null) {
                if (usingUB) {
                    compUB.mainGunMagCount = UnloadExcessRounds(compAmmo, compUB.CompPropsAmmo, newProp_AmmoUser, compUB.mainGunLoadedAmmo, compUB.mainGunMagCount);
                    if (compUB.mainGunMagCount == 0 && !CanUseAmmo(newProp_AmmoUser, compUB.mainGunLoadedAmmo)) {
                        compUB.mainGunLoadedAmmo = newProp_AmmoUser.ammoSet?.ammoTypes?.FirstOrDefault()?.ammo;
                    }
                } else {
                    compAmmo.CurMagCount = UnloadExcessRounds(compAmmo, compAmmo.Props, newProp_AmmoUser, compAmmo.CurrentAmmo, compAmmo.CurMagCount);
                }
            }

            //CompUnderBarrel
            if (compUB != null) {
                compUB._defVerbProps = null;
                compUB._compPropsAmmo = newProp_AmmoUser;
                compUB._compPropsFireModes = newProp_FireModes;
                compUB.props = newProp_UnderBarrel;
            }

            //CompAmmoUser
            if (newProp_AmmoUser != null) {
                if (compAmmo != null) {
                    var activeProp = usingUB ? newProp_UnderBarrel.propsUnderBarrel : newProp_AmmoUser;
                    compAmmo.props = activeProp;
                    // Clear only ammo that no longer fits. Initialize fills in the first type of the ammo set.
                    // Rounds that could not be unloaded keep their type.
                    if (compAmmo.CurMagCount == 0 && !CanUseAmmo(activeProp, compAmmo.CurrentAmmo)) {
                        compAmmo.CurrentAmmo = null;
                    }
                    if (!CanUseAmmo(activeProp, compAmmo.SelectedAmmo)) {
                        compAmmo.SelectedAmmo = CanUseAmmo(activeProp, compAmmo.CurrentAmmo) ? null : activeProp.ammoSet?.ammoTypes?.FirstOrDefault()?.ammo;
                    }
                    compAmmo.Initialize(activeProp);
                }
            }

            //CompFireModes
            if(newProp_FireModes != null) {
                var compFMode = thing.TryGetComp<CompFireModes>();
                if (compFMode != null) {
                    compFMode.Initialize(usingUB ? newProp_UnderBarrel.propsFireModesUnderBarrel : newProp_FireModes);
                }
            }

            //BipodComp
            var compBipod = thing.TryGetComp<BipodComp>();
            if (compBipod != null) {
                //var bipodProp = compBipod.Props;
                var bipodProp = new CompProperties_BipodComp();
                bipodProp.catDef = GetBipodCatDef(comp);
                bipodProp.swayMult = bipodProp.catDef.swayMult;
                bipodProp.swayPenalty = bipodProp.catDef.swayPenalty;
                bipodProp.additionalrange = bipodProp.catDef.ad_Range;
                bipodProp.recoilMulton = bipodProp.catDef.recoil_mult_setup;
                bipodProp.recoilMultoff = bipodProp.catDef.recoil_mult_NOT_setup;
                bipodProp.ticksToSetUp = bipodProp.catDef.setuptime;
                bipodProp.warmupMult = bipodProp.catDef.warmup_mult_setup;
                bipodProp.warmupPenalty = bipodProp.catDef.warmup_mult_NOT_setup;

                compBipod.props = bipodProp;
                RefreshVerbProps(compBipod);
            }
        }
        /// <summary>
        /// Sets the verb props from the parts, the bipod state and the selected underbarrel.
        /// It always starts from a copy of the unmodified values, so the bipod multipliers do not stack.
        /// </summary>
        public static void RefreshVerbProps(BipodComp compBipod) {
            var thing = compBipod.parent;
            var compMW = thing.TryGetComp<CompModularWeapon>();
            var verb = thing.TryGetComp<CompEquippable>()?.PrimaryVerb;
            if (compMW == null || verb == null) {
                return;
            }

            // The bipod does not affect the underbarrel.
            var compUB = thing.TryGetComp<CompUnderBarrel>();
            if (compUB != null && compUB.usingUnderBarrel && compUB.Props?.verbPropsUnderBarrel != null) {
                verb.verbProps = compUB.Props.verbPropsUnderBarrel;
                return;
            }

            var verbProps = compMW.VerbPropertiesForOverride.OfType<VerbPropertiesCE>().FirstOrFallback(null)?.MemberwiseClone() as VerbPropertiesCE;
            if (verbProps == null) {
                return;
            }
            if (Controller.settings.BipodMechanics) {
                var bipodProp = compBipod.Props;
                if (compBipod.IsSetUpRn) {
                    verbProps.range += bipodProp.additionalrange;
                    verbProps.recoilAmount *= bipodProp.recoilMulton;
                    verbProps.warmupTime *= bipodProp.warmupMult;
                } else {
                    verbProps.recoilAmount *= bipodProp.recoilMultoff;
                    verbProps.warmupTime *= bipodProp.warmupPenalty;
                }
            }
            verb.verbProps = verbProps;
        }
        /// <summary>
        /// Returns the underbarrel's rounds to the holder's inventory and switches to the main gun.
        /// Call it when the underbarrel is removed or replaced, while CompUnderBarrel still has the old settings.
        /// Without a holder CE cannot unload, so the rounds stay in the weapon.
        /// </summary>
        static void UnloadUnderBarrel(CompUnderBarrel compUB) {
            var compAmmo = compUB.CompAmmo;
            if (compUB.usingUnderBarrel || compUB.UnderBarrelMagCount > 0) {
                // The verb already has the new parts. Switching would replace its settings.
                var verb = compUB.CompEq.PrimaryVerb;
                var verbProps = verb.verbProps;
                AmmoDef selectedAmmo = null;
                if (!compUB.usingUnderBarrel) {
                    selectedAmmo = compAmmo.SelectedAmmo;
                    compUB.SwitchToUB();
                }
                if (compAmmo.TryUnload(true)) {
                    // TryUnload keeps the count while CE's ammo system is off.
                    compAmmo.CurMagCount = 0;
                }
                compUB.SwithToB();
                if (selectedAmmo != null) {
                    compAmmo.SelectedAmmo = selectedAmmo;
                }
                verb.verbProps = verbProps;
            }
            // Another underbarrel must not start with the ammo type of this one.
            if (compUB.UnderBarrelMagCount == 0) {
                compUB.UnderBarrelLoadedAmmo = null;
            }
        }
        /// <summary>
        /// Returns the main gun's rounds that do not fit the new settings to the holder's inventory.
        /// The result is the number of rounds that stay loaded. Without a holder CE cannot unload, so all of them stay.
        /// </summary>
        static int UnloadExcessRounds(CompAmmoUser compAmmo, CompProperties_AmmoUser oldProp, CompProperties_AmmoUser newProp, AmmoDef ammo, int count) {
            var fitting = CanUseAmmo(newProp, ammo) ? Math.Min(count, newProp.magazineSize) : 0;
            if (fitting == count || ammo == null) {
                return fitting;
            }

            // TryUnload empties the whole magazine, so give it only the excess rounds.
            var activeProp = compAmmo.props;
            var activeAmmo = compAmmo.CurrentAmmo;
            var activeCount = compAmmo.CurMagCount;
            compAmmo.props = oldProp;
            compAmmo.CurrentAmmo = ammo;
            compAmmo.CurMagCount = count - fitting;
            var unloaded = compAmmo.TryUnload(true);
            compAmmo.props = activeProp;
            compAmmo.CurrentAmmo = activeAmmo;
            compAmmo.CurMagCount = activeCount;
            return unloaded ? fitting : count;
        }
        // CurrentAmmo is null while CE's ammo system is off. That must not clear the stored ammo.
        static bool CanUseAmmo(CompProperties_AmmoUser prop, AmmoDef ammo) {
            return ammo == null || prop.ammoSet?.ammoTypes?.Any(t => t.ammo == ammo) == true;
        }



        public static CompProperties_AmmoUser GetCompProps_AmmoUser(this CompModularWeapon compMW) {
            var thing = compMW.parent;
            var baseProp = thing?.def.comps?.FirstOrFallback(t => t.GetType() == typeof(CompProperties_AmmoUser), null) as CompProperties_AmmoUser;
            if (baseProp == null) return null;
            var modExs = compMW.GetAllModExtensionsFromParts<MW2PartsExtension_CEAmmoUser>();
            if (modExs.EnumerableNullOrEmpty()) {
                return baseProp;
            }
            var result = new CompProperties_AmmoUser();
            //変更する奴
            result.magazineSize = (int)Math.Floor((baseProp.magazineSize + modExs.Select(t => t.magazineSizeOffset).Sum())
                * (1f + modExs.Select(t => t.magazineSizeMultiplier).Sum()));
            result.reloadTime =
                (baseProp.reloadTime + modExs.Select(t => t.reloadTimeOffset).Sum())
                * (1f + modExs.Select(t => t.reloadTimeFactor).Sum());
            result.ammoSet =
                modExs.FirstOrFallback(t => t.ammoSetOverride != null)?.ammoSetOverride
                ?? baseProp.ammoSet;
            result.reloadOneAtATime = modExs.FirstOrFallback(t => t.reloadOneAtATimeOverride != null)?.reloadOneAtATimeOverride
                ?? baseProp.reloadOneAtATime;
            //元のままのやつ
            result.AmmoGenPerMagOverride = baseProp.AmmoGenPerMagOverride;
            result.throwMote = baseProp.throwMote;
            result.loadedAmmoBulkFactor = baseProp.loadedAmmoBulkFactor;

            return result;
        }
        public static CompProperties_FireModes GetCompProps_FireModes(this CompModularWeapon compMW) {
            var thing = compMW.parent;
            var baseProp = thing?.def.comps?.FirstOrFallback(t => t.GetType() == typeof(CompProperties_FireModes), null) as CompProperties_FireModes;
            if (baseProp == null) return null;
            var modExs = compMW.GetAllModExtensionsFromParts<MW2PartsExtension_CEFireModes>();
            if (modExs.EnumerableNullOrEmpty()) {
                return baseProp;
            }
            var result = new CompProperties_FireModes();

            result.aimedBurstShotCount = baseProp.aimedBurstShotCount + modExs.Sum(t => t.aimedBurstShotCountOffset);

            var ext_aiUsesBurstModeOffset = modExs.Sum(t => t.aiUsesBurstModeOffset);
            result.aiUseBurstMode =
                ext_aiUsesBurstModeOffset > 0 ? true :
                ext_aiUsesBurstModeOffset < 0 ? false :
                baseProp.aiUseBurstMode;

            var ext_useSingleShotOffset = modExs.Sum(t => t.useSingleShotOffset);
            result.noSingleShot =
                ext_useSingleShotOffset > 0 ? false :
                ext_useSingleShotOffset < 0 ? true :
                baseProp.noSingleShot;

            var ext_useSnapshotOffset = modExs.Sum(t => t.useSnapshotOffset);
            result.noSnapshot =
                ext_useSnapshotOffset > 0 ? false :
                ext_useSnapshotOffset < 0 ? true :
                baseProp.noSnapshot;

            result.aiAimMode = baseProp.aiAimMode;

            return result;
        }
        public static CompProperties_UnderBarrel GetCompProps_UnderBarrel(this CompModularWeapon compMW) {
            var partProp = compMW.GetFirstModExtensionsFromParts<MW2PartsExtension_CEUnderbarrel>()?.underBarrelProps;
            if (partProp != null) {
                return partProp;
            }
            var baseProp = compMW.parent?.def?.comps?.FirstOrFallback(t => t.GetType() == typeof(CompProperties_UnderBarrel), null) as CompProperties_UnderBarrel;
            return ApplyPartsToSharedBarrel(compMW, baseProp);
        }
        static readonly MethodInfo shallowCopy = AccessTools.Method(typeof(object), "MemberwiseClone");
        /// <summary>
        /// CE's underbarrel can fire through the main barrel: with oneAmmoHolder it is another fire mode,
        /// and with SharedBarrelExtension it is a second magazine. The parts must affect it too.
        /// The result is a copy, so the ThingDef stays unchanged. Other underbarrels keep their own settings.
        /// </summary>
        static CompProperties_UnderBarrel ApplyPartsToSharedBarrel(CompModularWeapon compMW, CompProperties_UnderBarrel baseProp) {
            if (baseProp?.verbPropsUnderBarrel == null ||
                !(baseProp.oneAmmoHolder || compMW.parent.def.HasModExtension<SharedBarrelExtension>())) {
                return baseProp;
            }
            // The same effects in the same order as CompModularWeapon.CalcVerbPropertiesForOverride.
            var mounts = compMW.MountAdapters;
            var offsets = compMW.AttachedParts
                .Take(mounts.Count)
                .Select((part, i) => (part != null ? part.effects : mounts[i].effectsWhenEmpty).verbPropsOffset)
                .Where(t => t != null)
                .OrderBy(t => t.priority)
                .ToList();
            if (offsets.Count == 0) {
                return baseProp;
            }
            var verbProps = (VerbPropertiesCE)baseProp.verbPropsUnderBarrel.MemberwiseClone();
            foreach (var i in offsets) {
                i.AffectVerbProps(verbProps);
            }
            var result = (CompProperties_UnderBarrel)shallowCopy.Invoke(baseProp, null);
            result.verbPropsUnderBarrel = verbProps;
            return result;
        }
        public static BipodCategoryDef GetBipodCatDef(this CompModularWeapon compMW) {
            var thing = compMW.parent;
            var baseProp = thing?.def.comps?.FirstOrFallback(t => t.GetType() == typeof(CompProperties_BipodComp), null) as CompProperties_BipodComp;
            if (baseProp == null) return MW2CE_DefOf.MW2CE_noBipod;
            var modExt = compMW.GetFirstModExtensionsFromParts<MW2PartsExtension_CEBipod>();
            return modExt?.categoryDef ?? baseProp.catDef;
        }
    }
}
