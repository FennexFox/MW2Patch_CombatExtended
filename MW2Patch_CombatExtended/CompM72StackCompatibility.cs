using Verse;

namespace MW2Patch_CombatExtended {
    /// <summary>
    /// The M72 has a stack limit of 1, because each launcher stores its own parts.
    /// Older saves can contain larger stacks, which the game would cut to one launcher. This separates them instead.
    /// </summary>
    public class CompM72StackCompatibility : ThingComp {
        public override bool AllowStackWith(Thing other) => false;

        public override void PostExposeData() {
            if (Scribe.mode == LoadSaveMode.PostLoadInit && parent.stackCount > parent.def.stackLimit) {
                // Spawning on the map cuts oversized stacks, so take the surplus out before that.
                Thing surplus = parent.SplitOff(parent.stackCount - parent.def.stackLimit);
                LongEventHandler.ExecuteWhenFinished(() => DistributeLaunchers(surplus));
            }
        }

        private void DistributeLaunchers(Thing surplus) {
            Map map = parent.MapHeld;
            IntVec3 position = parent.PositionHeld;
            int count = surplus.stackCount;
            for (int i = 0; i < count; i++) {
                Thing launcher = surplus.SplitOff(1);
                if (TryStoreLauncher(launcher)) {
                    continue;
                }
                if (map != null && position.InBounds(map)) {
                    if (!GenPlace.TryPlaceThing(launcher, position, map, ThingPlaceMode.Near)) {
                        // The nearby cells are full. The source cell already held the stack, so keep the launcher there.
                        launcher.Position = position;
                        launcher.SpawnSetup(map, respawningAfterLoad: false);
                    }
                    continue;
                }

                parent.stackCount += count - i;
                Log.Warning("[MW2_CE] Could not separate all launchers in a loaded stack at " + parent.ParentHolder);
                return;
            }
        }

        private bool TryStoreLauncher(Thing launcher) {
            for (IThingHolder holder = parent.ParentHolder; holder != null && !(holder is Map); holder = holder.ParentHolder) {
                ThingOwner destination;
                if (holder is Pawn_EquipmentTracker equipment) {
                    destination = equipment.pawn.inventory?.innerContainer;
                } else if (holder is Pawn_CarryTracker carry) {
                    destination = carry.pawn.inventory?.innerContainer;
                } else {
                    destination = holder.GetDirectlyHeldThings();
                }
                if (destination?.TryAdd(launcher, canMergeWithExistingStacks: false) == true) {
                    return true;
                }
            }
            // RimWorld loads a settlement's trade stock without its owner, so the loop finds no holder.
            return parent.ParentHolder == null && parent.holdingOwner?.TryAdd(launcher, canMergeWithExistingStacks: false) == true;
        }
    }
}
