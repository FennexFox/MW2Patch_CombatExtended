using CombatExtended;
using ModularWeapons2;
using RimWorld;
using System;
using Verse;

namespace MW2Patch_CombatExtended {
    /// <summary>
    /// CE sets the ReloadTime stat from the ammo settings of the ThingDef and uses it to reload both barrels.
    /// This adds the change that the attached parts make to the reload time of the main magazine.
    /// While a second barrel or mode is selected, the stat is that barrel's own reload time instead.
    /// </summary>
    public class StatPart_ReloadTime_MW2CE : StatPart {
        public override void TransformValue(StatRequest req, ref float val) {
            var compMW = req.Thing?.TryGetComp<CompModularWeapon>();
            if (compMW == null) {
                return;
            }
            var secondBarrelProps = GetSelectedSecondBarrelProps(req.Thing);
            if (secondBarrelProps != null) {
                val = secondBarrelProps.reloadTime;
                return;
            }
            var offset = GetPartsOffset(compMW);
            if (offset != 0) {
                val = Math.Max(0f, val + offset);
            }
        }
        public override string ExplanationPart(StatRequest req) {
            var compMW = req.Thing?.TryGetComp<CompModularWeapon>();
            if (compMW == null) {
                return null;
            }
            var secondBarrelProps = GetSelectedSecondBarrelProps(req.Thing);
            if (secondBarrelProps != null) {
                return "CE_ReloadTime".Translate() + ": " + secondBarrelProps.reloadTime.ToString("0.##");
            }
            var offset = GetPartsOffset(compMW);
            return offset == 0 ? null : "MW2_StatsReport_ByCustomParts".Translate() + ": " + offset.ToStringWithSign("0.##");
        }
        static CompProperties_AmmoUser GetSelectedSecondBarrelProps(Thing weapon) {
            var compUB = weapon.TryGetComp<CompUnderBarrel>();
            return compUB?.usingUnderBarrel == true ? compUB.Props?.propsUnderBarrel : null;
        }
        static float GetPartsOffset(CompModularWeapon compMW) {
            var baseProps = compMW.parent.def.GetCompProperties<CompProperties_AmmoUser>();
            return baseProps == null ? 0 : compMW.GetCompProps_AmmoUser().reloadTime - baseProps.reloadTime;
        }
    }
}
