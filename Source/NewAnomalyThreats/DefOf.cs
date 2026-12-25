using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimWorld;
using RimWorld.BaseGen;
using RimWorld.IO;
using RimWorld.Planet;
using RimWorld.QuestGen;
using RimWorld.SketchGen;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Grammar;
using Verse.Noise;
using Verse.Profile;
using Verse.Sound;
using Verse.Steam;
using UnityEngine;
using System.Diagnostics;

namespace NAT
{
	[DefOf]
	public static class NATColorDefOf
	{
		public static ColorDef Structure_Red;

		public static ColorDef Structure_Blue;

		public static ColorDef Structure_Green;
	}

	[DefOf]
	public static class VanillaDefOf
	{
		public static DamageDef NociosphereVaporize;

		public static TerrainDef SterileTile;

		public static BackstoryDef UnknownChildhood;

        public static BackstoryDef UnknownAdulthood;
    }

	[DefOf]
	public static class NATDefOf
	{
        public static EffecterDef NAT_EntropyHeatwave;

        public static ThingDef NAT_SignalAction_Sightstealers;

		public static ThingDef NAT_ContainmentDoor;

		public static ThingDef NAT_AncientHoldingPlatform;

		public static ThingDef NAT_AncientElectricInhibitor;

		public static ThingDef NAT_HoraxMachine_Crashed;

        public static ThingDef NAT_HoraxMachine_Decimator;

        public static ThingDef NAT_HoraxStabilizer;

		public static ThingDef NAT_HoraxMachineIncoming;

		public static ThingDef NAT_SealedCargo_AnomalyDevice;

		public static ThingDef NAT_Converter;

		public static ThingDef NAT_AncientSecurityTerminal;

        public static ThingDef NAT_Turret_AncientIncineratorTurret;

		public static ThingDef NAT_Bullet_Nail;

		public static ThingDef NAT_Hangman;

        public static PawnKindDef NAT_Researcher;

		public static JobDef NAT_Seal;

		public static JobDef NAT_InteractWithVault;

		public static JobDef NAT_BringAdditionalOfferings;

		public static JobDef NAT_MoveEntity;

		public static JobDef NAT_Delivery;

		public static JobDef NAT_TalkTo;

		public static HediffDef NAT_InducedPain;

		public static HediffDef NAT_Subdued;

		public static HediffDef NAT_SlowedByBile;

		public static HediffDef NAT_EmotionSuppression;

        public static HediffDef NAT_Rope;

        public static DutyDef NAT_BringAdditionalOfferingsForPsychicRitual;

        public static DamageDef NAT_EntropyExplosion;

        public static ThoughtDef NAT_ObeliskSuppression;

		public static MentalBreakDef TerrifyingHallucinations;

        public static SoundDef GestatorGlassShattered;

		public static GenStepDef NAT_UndergroundLayout;

		public static HediffDef NAT_Nail;

		public static StatCategoryDef NAT_ConvertionProducts;

		public static RulePackDef NAT_Event_BossStageChanged;

    }
}
