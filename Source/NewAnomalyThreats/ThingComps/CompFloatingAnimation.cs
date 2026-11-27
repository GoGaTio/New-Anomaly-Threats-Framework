using RimWorld;
using UnityEngine;
using Verse;
using Verse.Noise;

namespace NAT
{
	public class CompProperties_FloatingAnimation : CompProperties
	{
		public FleckDef fleck;

        public AnimationDef activeAnimation;

        public int? fleckLifeTimeOverride;

        public Vector2 burstOffsetRange = Vector2.zero;

        public Vector2 speedRange = Vector2.one;

        public Vector2 sizeRange = Vector2.one;

        public int throwFleckCount = 1;

        public int throwInterval = 5;

        public CompProperties_FloatingAnimation()
		{
			this.compClass = typeof(CompFloatingAnimation);
		}
	}
	
	public class CompFloatingAnimation : ThingComp
    {
        public CompProperties_FloatingAnimation Props => (CompProperties_FloatingAnimation)this.props;

        private int intervalTicks;

        public override void CompTick()
        {
            base.CompTick();
            if (intervalTicks>0)
            {
                intervalTicks--;
                return;
            }
            intervalTicks = Props.throwInterval;
            bool flag = parent.Spawned;
            if(parent is Pawn pawn)
            {
                flag &= !pawn.DeadOrDowned;
                bool flag2 = pawn.Drawer.renderer.HasAnimation;
                if (flag && !flag2)
                {
                    pawn.Drawer.renderer.SetAnimation(Props.activeAnimation);
                }
                else if(flag2 && !flag)
                {
                    pawn.Drawer.renderer.SetAnimation(null);
                }
            }
            if (flag && parent.DrawPos.ShouldSpawnMotesAt(parent.Map, false))
            {
                for (int i = 0; i < Props.throwFleckCount; i++)
                {
                    float angle = Rand.Range(0, 360);
                    Vector3 pos = DrawPos(angle);

                    FleckCreationData dataStatic = FleckMaker.GetDataStatic(pos, base.parent.Map, Props.fleck, Rand.Range(Props.sizeRange.x, Props.sizeRange.y));
                    dataStatic.rotationRate = Rand.Range(-30f, 30f);
                    dataStatic.velocityAngle = angle;
                    dataStatic.velocitySpeed = Rand.Range(Props.speedRange.x, Props.speedRange.y);
                    dataStatic.rotationRate = Rand.Range(0, 360);
                    dataStatic.solidTimeOverride = Props.fleckLifeTimeOverride;
                    base.parent.Map.flecks.CreateFleck(dataStatic);
                }
            }
        }

        private Vector3 DrawPos(float angle)
        {
            Vector3 offset = Vector3.zero;
            if (Props.burstOffsetRange != Vector2.zero)
            {
                float range = Verse.Rand.Range(Props.burstOffsetRange.x, Props.burstOffsetRange.y);
                offset = range * Vector3Utility.FromAngleFlat(angle);
            }
            return parent.DrawPos + offset;
        }
    }
}