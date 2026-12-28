using CombatExtended;
using ModularWeapons2;
using RimWorld;
using System;
using System.Linq;
using Verse;

namespace MW2Patch_CombatExtended {
    /// <summary>
    /// CE sets the BurstShotCount stat from the verbs of the ThingDef and fires that many shots.
    /// This adds the change that the attached parts make to the burst count of those verbs.
    /// </summary>
    public class StatPart_BurstShotCount_MW2CE : StatPart {
        public override void TransformValue(StatRequest req, ref float val) {
            var offset = GetOffset(req);
            if (offset != 0) {
                val = Math.Max(1f, val + offset);
            }
        }
        public override string ExplanationPart(StatRequest req) {
            var offset = GetOffset(req);
            return offset == 0 ? null : "MW2_StatsReport_ByCustomParts".Translate() + ": " + offset.ToStringWithSign();
        }
        static int GetOffset(StatRequest req) {
            var compMW = req.Thing?.TryGetComp<CompModularWeapon>();
            if (compMW == null || req.Thing.def.Verbs.NullOrEmpty()) {
                return 0;
            }
            return compMW.VerbPropertiesForOverride.Max(t => t.burstShotCount) - req.Thing.def.Verbs.Max(t => t.burstShotCount);
        }
    }
}
