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

        protected override void ApplySpecialEffectsToPart(Pawn pawn, float totalDamage, DamageInfo dinfo, DamageResult result)
        {
            base.ApplySpecialEffectsToPart(pawn, totalDamage, dinfo, result);
            IEnumerable<BodyPartRecord> enumerable = dinfo.HitPart.GetDirectChildParts();
            if (dinfo.HitPart.parent != null)
            {
                enumerable = enumerable.Concat(dinfo.HitPart.parent);
                if (dinfo.HitPart.parent.parent != null)
                {
                    enumerable = enumerable.Concat(dinfo.HitPart.parent.GetDirectChildParts());
                }
            }
            enumerable = enumerable.Where((BodyPartRecord target) => target != dinfo.HitPart && !target.def.conceptual && target.depth == BodyPartDepth.Outside && !pawn.health.hediffSet.PartIsMissing(target));
            BodyPartRecord bodyPartRecord2 = enumerable.RandomElementWithFallback();
            if (bodyPartRecord2 == null)
            {
                FinalizeAndAddInjury(pawn, ReduceDamageToPreserveOutsideParts(totalDamage, dinfo, pawn), dinfo, result);
                return;
            }
            FinalizeAndAddInjury(pawn, ReduceDamageToPreserveOutsideParts(totalDamage * def.scratchSplitPercentage, dinfo, pawn), dinfo, result);
            DamageInfo dinfo3 = dinfo;
            dinfo3.SetHitPart(bodyPartRecord2);
            FinalizeAndAddInjury(pawn, ReduceDamageToPreserveOutsideParts(totalDamage * def.scratchSplitPercentage, dinfo3, pawn), dinfo3, result);
        }
    }

    public class DamageWorker_EntropyExplosion : DamageWorker_Entropy
    {
        public override void ExplosionStart(Explosion explosion, List<IntVec3> cellsToAffect)
        {
            base.ExplosionStart(explosion, cellsToAffect);
            Effecter effecter = NATDefOf.NAT_EntropyHeatwave.Spawn();
            effecter.scale = explosion.radius / 2.9f;
            effecter.Trigger(new TargetInfo(explosion.Position, explosion.Map), TargetInfo.Invalid);
            effecter.Cleanup();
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
