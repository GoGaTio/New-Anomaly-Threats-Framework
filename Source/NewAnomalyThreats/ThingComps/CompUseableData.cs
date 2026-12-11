using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.AI;

namespace NAT
{
    public class CompUseableData : CompUsable
    {
        public override LocalTargetInfo GetExtraTarget(Pawn pawn)
        {
            return GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.ResearchBench), PathEndMode.InteractionCell, TraverseParms.For(pawn, Danger.Some), 9999f, (Thing thing) => pawn.CanReserve(thing));
        }

        public override AcceptanceReport CanBeUsedBy(Pawn p, bool forced = false, bool ignoreReserveAndReachable = false)
        {
            AcceptanceReport result = base.CanBeUsedBy(p, forced, ignoreReserveAndReachable);
            if (!result.Accepted)
            {
                return result;
            }
            if (!GetExtraTarget(p).HasThing)
            {
                return "NoResearchBench".Translate();
            }
            return true;
        }
    }
}
