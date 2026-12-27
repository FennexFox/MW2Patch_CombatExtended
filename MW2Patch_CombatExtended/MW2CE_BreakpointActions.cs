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
        private static readonly AccessTools.FieldRef<CompFireModes, Verb> CachedFireModeVerb =
            AccessTools.FieldRefAccess<CompFireModes, Verb>("verbInt");
        private static readonly AccessTools.FieldRef<CompAmmoUser, AmmoDef> StoredCurrentAmmo =
            AccessTools.FieldRefAccess<CompAmmoUser, AmmoDef>("currentAmmoInt");
        private static readonly MethodInfo ShallowCopy = AccessTools.Method(typeof(object), "MemberwiseClone");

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
            if (comp?.parent == null) {
                return;
            }

            var thing = comp.parent;
            var compAmmo = thing.TryGetComp<CompAmmoUser>();
            var compFireModes = thing.TryGetComp<CompFireModes>();
            var compBipod = thing.TryGetComp<BipodComp>();
            var compUnderBarrel = thing.TryGetComp<CompUnderBarrel>();

            // MW2 has rebuilt the weapon's verbs, even when only an optic changed.
            if (compFireModes != null) {
                CachedFireModeVerb(compFireModes) = null;
            }

            var baseUnderBarrelProps = thing.def.comps?.FirstOrDefault(x => x is CompProperties_UnderBarrel) as CompProperties_UnderBarrel;
            var underBarrelExtension = comp.GetFirstModExtensionsFromParts<MW2PartsExtension_CEUnderbarrel>();
            var desiredUnderBarrelProps = underBarrelExtension?.underBarrelProps
                ?? ApplyPartsToSharedBarrel(comp, baseUnderBarrelProps);
            var secondaryAmmoProps = desiredUnderBarrelProps?.propsUnderBarrel;
            // The launcher was removed or replaced. Unload it while CE still has its settings.
            // A built-in second barrel keeps its ammo settings, so it stays loaded and selected.
            if (compAmmo != null
                && compUnderBarrel?.Props?.propsUnderBarrel != null
                && !ReferenceEquals(compUnderBarrel.Props.propsUnderBarrel, secondaryAmmoProps)) {
                compUnderBarrel._defVerbProps = null;
                compUnderBarrel._compPropsFireModes = comp.GetCompProps_FireModes();
                UnloadLauncher(compUnderBarrel, compAmmo);
            }
            var usingSecondary = compUnderBarrel?.usingUnderBarrel == true;
            // An empty launcher must not pass its ammo type on to one of another caliber.
            if (!usingSecondary && secondaryAmmoProps != null && compUnderBarrel?.UnderBarrelMagCount == 0
                && !AmmoSetContains(secondaryAmmoProps, compUnderBarrel.UnderBarrelLoadedAmmo)) {
                compUnderBarrel.UnderBarrelLoadedAmmo = null;
            }

            var baseAmmoProps = thing.def.comps?.FirstOrDefault(x => x is CompProperties_AmmoUser) as CompProperties_AmmoUser;
            var desiredAmmoProps = comp.GetCompProps_AmmoUser();
            var hasAmmoExtensions = desiredAmmoProps != null && !ReferenceEquals(desiredAmmoProps, baseAmmoProps);
            var currentPrimaryAmmoProps = compUnderBarrel?._compPropsAmmo
                ?? (usingSecondary ? baseAmmoProps : compAmmo?.props as CompProperties_AmmoUser);
            var shouldRefreshAmmo = desiredAmmoProps != null
                && (hasAmmoExtensions || !ReferenceEquals(currentPrimaryAmmoProps, baseAmmoProps));

            if (shouldRefreshAmmo) {
                if (compUnderBarrel != null) {
                    compUnderBarrel._compPropsAmmo = desiredAmmoProps;
                }

                if (compAmmo != null) {
                    if (usingSecondary) {
                        compUnderBarrel.mainGunMagCount = UnloadExcessRounds(compAmmo, currentPrimaryAmmoProps,
                            desiredAmmoProps, compUnderBarrel.mainGunLoadedAmmo, compUnderBarrel.mainGunMagCount);
                        if (compUnderBarrel.mainGunLoadedAmmo != null && compUnderBarrel.mainGunMagCount == 0
                            && !AmmoSetContains(desiredAmmoProps, compUnderBarrel.mainGunLoadedAmmo)) {
                            compUnderBarrel.mainGunLoadedAmmo = FirstAmmo(desiredAmmoProps);
                        }
                    }
                    else {
                        // CE hides CurrentAmmo while its ammo system is disabled.
                        var currentAmmo = StoredCurrentAmmo(compAmmo);
                        var selectedAmmo = compAmmo.SelectedAmmo;
                        compAmmo.CurMagCount = UnloadExcessRounds(compAmmo, currentPrimaryAmmoProps,
                            desiredAmmoProps, currentAmmo, compAmmo.CurMagCount);
                        compAmmo.Initialize(desiredAmmoProps);

                        if (currentAmmo != null && compAmmo.CurMagCount == 0
                            && !AmmoSetContains(desiredAmmoProps, currentAmmo)) {
                            compAmmo.CurrentAmmo = FirstAmmo(desiredAmmoProps);
                        }

                        if (selectedAmmo != null && AmmoSetContains(desiredAmmoProps, selectedAmmo)) {
                            compAmmo.SelectedAmmo = selectedAmmo;
                        }
                        else {
                            compAmmo.SelectedAmmo = AmmoSetContains(desiredAmmoProps, StoredCurrentAmmo(compAmmo))
                                ? StoredCurrentAmmo(compAmmo)
                                : FirstAmmo(desiredAmmoProps);
                        }
                    }
                }
            }

            var desiredFireModeProps = comp.GetCompProps_FireModes();
            // A part can change the primary verb's burst count without changing the CE props.
            if (desiredFireModeProps != null) {
                if (compUnderBarrel != null) {
                    compUnderBarrel._compPropsFireModes = desiredFireModeProps;
                }
                if (compFireModes != null && !usingSecondary) {
                    compFireModes.Initialize(desiredFireModeProps);
                }
            }

            var baseBipodProps = thing.def.comps?.FirstOrDefault(x => x is CompProperties_BipodComp) as CompProperties_BipodComp;
            var bipodExtension = comp.GetFirstModExtensionsFromParts<MW2PartsExtension_CEBipod>();
            if (compBipod != null
                && (bipodExtension != null || !ReferenceEquals(compBipod.props, baseBipodProps))) {
                if (bipodExtension == null) {
                    compBipod.props = baseBipodProps;
                }
                else {
                    var category = bipodExtension.categoryDef ?? baseBipodProps?.catDef ?? MW2CE_DefOf.MW2CE_noBipod;
                    if (category != null) {
                        compBipod.props = new CompProperties_BipodComp {
                            catDef = category,
                            swayMult = category.swayMult,
                            swayPenalty = category.swayPenalty,
                            additionalrange = category.ad_Range,
                            recoilMulton = category.recoil_mult_setup,
                            recoilMultoff = category.recoil_mult_NOT_setup,
                            ticksToSetUp = category.setuptime,
                            warmupMult = category.warmup_mult_setup,
                            warmupPenalty = category.warmup_mult_NOT_setup
                        };
                    }
                }
            }

            var shouldRefreshUnderBarrel = compUnderBarrel != null
                && (underBarrelExtension != null
                    || !ReferenceEquals(desiredUnderBarrelProps, baseUnderBarrelProps)
                    || !ReferenceEquals(compUnderBarrel.props, baseUnderBarrelProps));
            if (shouldRefreshUnderBarrel) {
                compUnderBarrel.props = desiredUnderBarrelProps;
            }

            // MW2's new verbs include neither the bipod state nor the selected underbarrel weapon.
            RefreshPrimaryVerbProps(thing);

            if (compUnderBarrel != null) {
                // The DefVerbProps prefix repopulates this from MW2's latest verb override.
                // Do not switch barrels here: an active KSG secondary magazine must stay active.
                compUnderBarrel._defVerbProps = null;

                if (usingSecondary) {
                    var secondaryProps = compUnderBarrel.Props;
                    if (compAmmo != null && secondaryProps?.propsUnderBarrel != null) {
                        compAmmo.props = secondaryProps.propsUnderBarrel;
                    }
                    if (compFireModes != null && secondaryProps?.propsFireModesUnderBarrel != null) {
                        compFireModes.props = secondaryProps.propsFireModesUnderBarrel;
                    }

                    var primaryVerb = compUnderBarrel.CompEq?.PrimaryVerb;
                    if (primaryVerb != null && secondaryProps?.verbPropsUnderBarrel != null) {
                        AccessTools.Field(typeof(Verb), "cachedTicksBetweenBurstShots")?.SetValue(primaryVerb, null);
                    }

                    if (compFireModes != null) {
                        compFireModes.InitAvailableFireModes();
                    }
                }
            }
        }

        /// <summary>
        /// Returns the launcher's rounds to the inventory of the weapon's holder and selects the main gun,
        /// as PostOpenGunsmith does. The main gun keeps its rounds. Without a holder, CE cannot unload and
        /// the launcher's rounds stay in the weapon.
        /// </summary>
        private static void UnloadLauncher(CompUnderBarrel compUnderBarrel, CompAmmoUser compAmmo) {
            AmmoDef mainGunSelectedAmmo = null;
            if (!compUnderBarrel.usingUnderBarrel) {
                if (compUnderBarrel.UnderBarrelMagCount == 0) {
                    return;
                }
                mainGunSelectedAmmo = compAmmo.SelectedAmmo;
                compUnderBarrel.SwitchToUB();
            }
            if (compAmmo.TryUnload(true)) {
                // CE keeps the count while its ammo system is disabled.
                compAmmo.CurMagCount = 0;
            }
            compUnderBarrel.SwithToB();
            if (mainGunSelectedAmmo != null) {
                compAmmo.SelectedAmmo = mainGunSelectedAmmo;
            }
        }

        /// <summary>
        /// CE applies the selected underbarrel weapon's settings while a save finishes loading. MW2
        /// refreshes the parts later, so supply the attached part's settings before CE reads them.
        /// </summary>
        public static void RestoreUnderBarrelProps(CompUnderBarrel compUnderBarrel) {
            var compMW = compUnderBarrel.parent.TryGetComp<CompModularWeapon>();
            if (compMW == null || !compUnderBarrel.usingUnderBarrel) {
                return;
            }
            // MW2's part lookup uses the mount list, which still describes the default parts here.
            var props = compMW.AttachedParts?
                .Select(part => part?.GetModExtension<MW2PartsExtension_CEUnderbarrel>()?.underBarrelProps)
                .FirstOrDefault(x => x != null) ?? compUnderBarrel.Props;
            if (props?.propsUnderBarrel != null) {
                compUnderBarrel.props = props;
                return;
            }

            // The part no longer exists, so return to the main weapon and its magazine.
            compUnderBarrel.usingUnderBarrel = false;
            var compAmmo = compUnderBarrel.CompAmmo;
            if (compAmmo != null && compUnderBarrel.mainGunLoadedAmmo != null) {
                compAmmo.CurrentAmmo = compUnderBarrel.mainGunLoadedAmmo;
                compAmmo.SelectedAmmo = compUnderBarrel.mainGunLoadedAmmo;
                compAmmo.CurMagCount = compUnderBarrel.mainGunMagCount;
            }
        }

        /// <summary>
        /// Rebuilds the primary verb's properties from MW2's current values, the bipod state and the
        /// selected barrel. Every call starts from unmodified values and assigns a copy, so repeated
        /// calls cannot stack multipliers or change shared properties.
        /// </summary>
        public static void RefreshPrimaryVerbProps(ThingWithComps weapon) {
            var compMW = weapon?.TryGetComp<CompModularWeapon>();
            var compBipod = weapon?.TryGetComp<BipodComp>();
            var compUnderBarrel = weapon?.TryGetComp<CompUnderBarrel>();
            if (compMW == null || (compBipod == null && compUnderBarrel == null)) {
                return;
            }
            var verb = weapon.TryGetComp<CompEquippable>()?.PrimaryVerb;
            if (verb == null) {
                return;
            }

            var underBarrelVerbProps = compUnderBarrel?.usingUnderBarrel == true
                ? compUnderBarrel.Props?.verbPropsUnderBarrel
                : null;
            if (underBarrelVerbProps != null) {
                verb.verbProps = underBarrelVerbProps.MemberwiseClone();
                return;
            }

            var baseProps = compMW.VerbPropertiesForOverride.OfType<VerbPropertiesCE>().FirstOrDefault();
            if (baseProps == null) {
                return;
            }
            var result = (VerbPropertiesCE)baseProps.MemberwiseClone();
            if (compBipod != null && Controller.settings.BipodMechanics) {
                var bipodProps = compBipod.Props;
                if (compBipod.IsSetUpRn) {
                    result.range += bipodProps.additionalrange;
                    result.recoilAmount *= bipodProps.recoilMulton;
                    result.warmupTime *= bipodProps.warmupMult;
                }
                else {
                    result.recoilAmount *= bipodProps.recoilMultoff;
                    result.warmupTime *= bipodProps.warmupPenalty;
                }
            }
            verb.verbProps = result;
        }

        /// <summary>
        /// CE's second "barrel" can fire through the main one: with oneAmmoHolder it is another fire
        /// mode, and with SharedBarrelExtension it is a second magazine. The fitted parts must affect
        /// it too. CE reads these settings again whenever the player switches, so give the weapon its
        /// own copy with the parts applied. The copy always starts from the definition, which stays
        /// unchanged. Other second barrels keep CE's settings.
        /// </summary>
        private static CompProperties_UnderBarrel ApplyPartsToSharedBarrel(
            CompModularWeapon compMW, CompProperties_UnderBarrel baseProps) {
            if (baseProps?.verbPropsUnderBarrel == null
                || (!baseProps.oneAmmoHolder && !compMW.parent.def.HasModExtension<SharedBarrelExtension>())) {
                return baseProps;
            }
            // The same effects, in the same order, as MW2's CalcVerbPropertiesForOverride.
            var mounts = compMW.MountAdapters;
            var offsets = compMW.AttachedParts
                .Take(mounts.Count)
                .Select((part, i) => (part != null ? part.effects : mounts[i].effectsWhenEmpty).verbPropsOffset)
                .Where(offset => offset != null)
                .OrderBy(offset => offset.priority)
                .ToList();
            if (offsets.Count == 0) {
                return baseProps;
            }

            var verbProps = (VerbPropertiesCE)baseProps.verbPropsUnderBarrel.MemberwiseClone();
            foreach (var offset in offsets) {
                offset.AffectVerbProps(verbProps);
            }
            var result = (CompProperties_UnderBarrel)ShallowCopy.Invoke(baseProps, null);
            result.verbPropsUnderBarrel = verbProps;
            return result;
        }

        /// <summary>
        /// Returns the main gun's rounds that its new settings cannot hold to the inventory of the weapon's
        /// holder, and gives the number that stays loaded. Without a holder, CE cannot unload and all stay.
        /// </summary>
        private static int UnloadExcessRounds(CompAmmoUser compAmmo, CompProperties_AmmoUser oldProps,
            CompProperties_AmmoUser newProps, AmmoDef ammo, int count) {
            var fitting = ammo == null || AmmoSetContains(newProps, ammo)
                ? Math.Min(count, Math.Max(0, newProps.magazineSize))
                : 0;
            if (ammo == null || fitting == count) {
                return fitting;
            }

            // CE unloads the whole magazine of the selected side, so show it only the rounds to return.
            var activeProps = compAmmo.props;
            var activeAmmo = StoredCurrentAmmo(compAmmo);
            var activeCount = compAmmo.CurMagCount;
            compAmmo.props = oldProps;
            compAmmo.CurrentAmmo = ammo;
            compAmmo.CurMagCount = count - fitting;
            var unloaded = compAmmo.TryUnload(true);
            compAmmo.props = activeProps;
            compAmmo.CurrentAmmo = activeAmmo;
            compAmmo.CurMagCount = activeCount;
            return unloaded ? fitting : count;
        }

        private static bool AmmoSetContains(CompProperties_AmmoUser props, AmmoDef ammo) {
            return ammo != null
                && props?.ammoSet?.ammoTypes?.Any(link => link.ammo == ammo) == true;
        }

        private static AmmoDef FirstAmmo(CompProperties_AmmoUser props) {
            return props?.ammoSet?.ammoTypes?.FirstOrDefault()?.ammo;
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
            var result =
                compMW.GetFirstModExtensionsFromParts<MW2PartsExtension_CEUnderbarrel>()?.underBarrelProps ??
                compMW.parent?.def?.comps?.FirstOrFallback(t => t.GetType() == typeof(CompProperties_UnderBarrel), null);
            return result as CompProperties_UnderBarrel;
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
