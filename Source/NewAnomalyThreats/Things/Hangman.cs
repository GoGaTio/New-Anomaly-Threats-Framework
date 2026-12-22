using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using UnityEngine;

namespace NAT
{
    public class Hangman : Building, IThingHolder, IObservedThoughtGiver, IThingHolderWithDrawnPawn, ISelectionOverride
    {
        public float HeldPawnDrawPos_Y => DrawPos.y - 0.03658537f;

        public float HeldPawnBodyAngle => Offset.AngleToFlat(new Vector3(0, 0, 2f)) + 90;

        public PawnPosture HeldPawnPosture => PawnPosture.Standing;

        protected ThingOwner<Thing> innerContainer;

        private float extraSinParam;

        public Vector3 Offset
        {
            get
            {
                float a = Mathf.Sin((Mathf.PI * 2f * (float)GenTicks.TicksGame / 300f) + extraSinParam);
                return new Vector3(a * 0.1f, 0, 0);
            }
        }

        public Thing InnerThing
        {
            get
            {
                if (innerContainer.Count <= 0)
                {
                    return null;
                }
                return innerContainer[0];
            }
        }

        public Pawn InnerPawn
        {
            get
            {
                if (innerContainer.Count <= 0)
                {
                    return null;
                }
                if (innerContainer[0] is Corpse corpse)
                {
                    return corpse.InnerPawn;
                }
                if (innerContainer[0] is Pawn pawn)
                {
                    return pawn;
                }
                return null;
            }
            set
            {
                if (value == null)
                {
                    innerContainer.Clear();
                    return;
                }
                if (innerContainer.Count > 0)
                {
                    innerContainer.Clear();
                }
                Hediff h = value.health?.GetOrAddHediff(NATDefOf.NAT_Rope);
                if (h != null)
                {
                    innerContainer.TryAdd((Thing)value.Corpse ?? value);
                }
            }
        }

        public object Override => InnerThing;

        public override string Label => InnerThing?.Label ?? base.Label;

        public Hangman()
        {
            innerContainer = new ThingOwner<Thing>(this, oneStackOnly: true);
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return innerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public Thought_Memory GiveObservedThought(Pawn observer)
        {
            /*if (observer.RaceProps.Humanlike && !ThoughtUtility.ThoughtNullified(observer, ))
            {

            }*/
            return null;
        }

        public HistoryEventDef GiveObservedHistoryEvent(Pawn observer)
        {
            return null;
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (mode != DestroyMode.WillReplace && Map != null)
            {
                EjectContents();
            }
            base.DeSpawn(mode);
        }

        public void EjectContents()
        {
            Pawn pawn = InnerPawn;
            if (pawn != null)
            {
                Hediff h = pawn.health?.hediffSet?.GetFirstHediffOfDef(NATDefOf.NAT_Rope);
                if (h != null)
                {
                    pawn.health.RemoveHediff(h);
                }
            }
            innerContainer.TryDropAll(Position, Map, ThingPlaceMode.Near, delegate (Thing t, int c)
            {
                t.Rotation = Rotation;
            }, null, playDropSound: true);
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, UnityEngine.Vector3 drawLoc, bool flip = false)
        {
            drawLoc += Offset;
            drawLoc.z += 0.35f;
            InnerPawn?.Drawer.renderer.DynamicDrawPhaseAt(phase, drawLoc.WithYOffset(InnerPawn.Drawer.SeededYOffset), neverAimWeapon: true);
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            extraSinParam = Rand.ValueAsync(thingIDNumber) * 2 * Mathf.PI;
        }

        public override void PostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostApplyDamage(dinfo, totalDamageDealt);
            if(dinfo.Amount > 1 && dinfo.Def.harmsHealth && Rand.Chance(dinfo.Amount / 30f))
            {
                EjectContents();
                Destroy();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
            Scribe_Values.Look(ref extraSinParam, "extraSinParam");
            if (Scribe.mode == LoadSaveMode.PostLoadInit && innerContainer.removeContentsIfDestroyed)
            {
                innerContainer.removeContentsIfDestroyed = false;
            }
        }
    }
}
