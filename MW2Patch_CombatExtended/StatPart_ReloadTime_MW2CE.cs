using CombatExtended;
using ModularWeapons2;
using RimWorld;
using System;
using Verse;

namespace MW2Patch_CombatExtended {
    /// <summary>
    /// CE sets the ReloadTime stat from the ammo settings of the ThingDef and uses it for reloading.
    /// This adds the change that the attached parts make to the reload time of the main magazine.
    /// </summary>
    public class StatPart_ReloadTime_MW2CE : StatPart {
        public override void TransformValue(StatRequest req, ref float val) {
            var offset = GetOffset(req);
            if (offset != 0) {
                val = Math.Max(0f, val + offset);
            }
        }
        public override string ExplanationPart(StatRequest req) {
            var offset = GetOffset(req);
            return offset == 0 ? null : "MW2_StatsReport_ByCustomParts".Translate() + ": " + offset.ToStringWithSign("0.##");
        }
        static float GetOffset(StatRequest req) {
            var compMW = req.Thing?.TryGetComp<CompModularWeapon>();
            var baseProps = compMW == null ? null : req.Thing.def.GetCompProperties<CompProperties_AmmoUser>();
            // CE reads the same stat while the underbarrel is selected.
            if (baseProps == null || req.Thing.TryGetComp<CompUnderBarrel>()?.usingUnderBarrel == true) {
                return 0;
            }
            return compMW.GetCompProps_AmmoUser().reloadTime - baseProps.reloadTime;
        }
    }
}
