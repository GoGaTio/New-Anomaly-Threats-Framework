using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Jobs;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace NAT
{
    public class Ability_ManglerBlast : Ability
    {
        public float SegmentScale => Mathf.Max(0, segmentScale);

        private float segmentScale;

        public Ability_ManglerBlast(Pawn pawn)
            : base(pawn)
        {
        }

        public Ability_ManglerBlast(Pawn pawn, AbilityDef def)
            : base(pawn, def)
        {
        }

        public override void AbilityTick()
        {
            base.AbilityTick();
            if (base.Casting)
            {
                if (verb.WarmingUp)
                {
                    segmentScale = 1f - ((float)verb.WarmupTicksLeft / (float)verb.WarmupTime.SecondsToTicks());
                }
            }
            else
            {
                segmentScale -= 0.01f;
            }
        }
    }

    public class JobDriver_ManglerBlast : JobDriver_CastAbility
    {
        public int burstIntervalTicks;

        public override bool PlayerInterruptable => false;

        public override void Notify_Starting()
        {
            base.Notify_Starting();
            job.playerForced = true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            foreach (Toil item in base.MakeNewToils())
            {
                yield return item;
            }
            Toil toil = ToilMaker.MakeToil("MakeNewToils");
            toil.initAction = delegate
            {
                pawn.pather.StopDead();
                burstIntervalTicks = 0;
            };
            toil.defaultCompleteMode = ToilCompleteMode.Delay;
            toil.defaultDuration = job.ability.def.verbProperties.sprayThicknessCells;
            toil.handlingFacing = true;
            //toil.PlaySustainerOrSound(SoundDefOf.ShieldMech);
            toil.tickAction = delegate
            {
                burstIntervalTicks--;
                if (burstIntervalTicks <= 0)
                {
                    VerbProperties verbProps = job.ability.def.verbProperties;
                    burstIntervalTicks = verbProps.ticksBetweenBurstShots;
                    for (int i = 0;  i < verbProps.burstShotCount; i++)
                    {
                        NewAnomalyThreatsUtility.LaunchProjectileInACircle(pawn.Position, pawn.Map, verbProps.defaultProjectile, verbProps.range, pawn, pawnHitChance: verbProps.commonality, buildingHitChance: verbProps.commonalityVsEdificeFactor, groundHitChance: verbProps.sprayArching);
                    }
                    if (verbProps.soundCast != null)
                    {
                        verbProps.soundCast.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
                    }
                    if (verbProps.soundCastTail != null)
                    {
                        verbProps.soundCastTail.PlayOneShotOnCamera(pawn.Map);
                    }
                }
            };
            yield return toil;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref burstIntervalTicks, "burstsIntervalTicks");
        }
    }

    public class PawnRenderNodeProperties_ManglerSegment : PawnRenderNodeProperties
    {
        public Vector2 offset;

        public PawnRenderNodeProperties_ManglerSegment()
        {
            nodeClass = typeof(PawnRenderNode_ManglerSegment);
            workerClass = typeof(PawnRenderNodeWorker_ManglerSegment);
            drawSize = new Vector2(2f, 2f);
            overrideMeshSize = Vector2.one;
        }
    }

    public class PawnRenderNodeProperties_ManglerSegmentOutline : PawnRenderNodeProperties
    {
        public PawnRenderNodeProperties_ManglerSegmentOutline()
        {
            debugLabel = "Outline";
            baseLayer = -4f;
            nodeClass = typeof(PawnRenderNode_ManglerSegment);
            //drawSize = new Vector2(2f, 2f);
            overrideMeshSize = Vector2.one;
        }
    }

    public class PawnRenderNode_ManglerSegment : PawnRenderNode
    {
        public PawnRenderNode_ManglerSegment(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            return GraphicDatabase.Get<Graphic_Single>(Props.texPath, ShaderDatabase.CutoutComplexBlend);
        }

        public override bool FlipGraphic(PawnDrawParms parms)
        {
            if(parms.facing == Rot4.West)
            {
                return true;
            }
            return base.FlipGraphic(parms);
        }
    }

    public class PawnRenderNodeWorker_ManglerSegment : PawnRenderNodeWorker
    {
        public override Vector3 OffsetFor(PawnRenderNode node, PawnDrawParms parms, out Vector3 pivot)
        {
            Vector3 vector = base.OffsetFor(node, parms, out pivot);
            if (!(node.Props is PawnRenderNodeProperties_ManglerSegment pawnRenderNodeProperties_ManglerSegment))
            {
                return vector;
            }
            Ability_ManglerBlast ability = parms.pawn.abilities?.abilities.FirstOrDefault(x => x is Ability_ManglerBlast) as Ability_ManglerBlast;
            if (ability == null)
            {
                return vector;
            }
            vector += pawnRenderNodeProperties_ManglerSegment.offset.ToVector3() * ability.SegmentScale;
            return new Vector3(vector.x, 0f, vector.z);
        }
    }
}
