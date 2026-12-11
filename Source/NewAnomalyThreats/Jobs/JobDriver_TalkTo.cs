using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.AI;

namespace NAT
{
    public interface ITalkToTarget
    {
        public void Notify_PawnTalkedTo(Pawn pawn);
    }

    public class JobDriver_TalkTo : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(base.TargetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Do(delegate
            {
                ITalkToTarget target = null;
                if(TargetPawnA is ITalkToTarget targ)
                {
                    target = targ;
                }
                else if(TargetPawnA.lord.LordJob is ITalkToTarget targ2)
                {
                    target = targ2;
                }
                else if (TargetPawnA.lord.CurLordToil is ITalkToTarget targ3)
                {
                    target = targ3;
                }
                else
                {
                    foreach(ThingComp comp in TargetPawnA.AllComps)
                    {
                        if (comp is ITalkToTarget targ4)
                        {
                            target = targ4;
                            break;
                        }
                    }
                }
                if(target != null)
                {
                    target.Notify_PawnTalkedTo(pawn);
                }
            });
        }
    }
}
