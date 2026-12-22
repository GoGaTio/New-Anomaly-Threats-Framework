using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace NAT
{
    public class DamageWorker_Entropy : DamageWorker_AddInjury
    {
        public override DamageResult Apply(DamageInfo dinfo, Thing thing)
        {
			if(thing is Pawn pawn)
			{
				float value = pawn.GetStatValue(StatDefOf.IncomingDamageFactor);
				if(value < 1f)
				{
					if(value <= 0f)
					{
						value = 0.000001f;
                    }
                    dinfo.SetAmount(dinfo.Amount / value);
                }
			}
            return base.Apply(dinfo, thing);
        }
    }

    public class DamageWorker_Nail : DamageWorker_Stab
	{
		public override DamageResult Apply(DamageInfo dinfo, Thing thing)
		{
			DamageResult damageResult = base.Apply(dinfo, thing);
			if(!damageResult.deflected && !damageResult.diminished && damageResult.wounded && thing is Pawn pawn && pawn.RaceProps.IsFlesh && !pawn.health.hediffSet.PartIsMissing(damageResult.LastHitPart) && Rand.Chance(0.1f))
			{
				pawn.health.AddHediff(NATDefOf.NAT_Nail, damageResult.LastHitPart, dinfo);
			}
			return damageResult;
		}
	}

	public class DamageWorker_Deadlife : DamageWorker
	{
		public override void ExplosionAffectCell(Explosion explosion, IntVec3 c, List<Thing> damagedThings, List<Thing> ignoredThings, bool canThrowMotes)
		{
			if (c.DistanceTo(explosion.Position) < explosion.radius / 2f && canThrowMotes)
			{
				GasUtility.AddDeadifeGas(c, explosion.Map, explosion.instigator?.Faction ?? Faction.OfEntities, 255);
			}
			else
			{
				GasUtility.MarkDeadlifeCorpsesForFaction(c, explosion.Map, explosion.instigator?.Faction ?? Faction.OfEntities, 255);
			}
			base.ExplosionAffectCell(explosion, c, damagedThings, ignoredThings, canThrowMotes);
		}
	}
}
