using DelaunatorSharp;
using Gilzoide.ManagedJobs;
using HarmonyLib;
using Ionic.Crc;
using Ionic.Zlib;
using JetBrains.Annotations;
using KTrie;
using LudeonTK;
using RimWorld;
using RimWorld.BaseGen;
using RimWorld.IO;
using RimWorld.Planet;
using RimWorld.QuestGen;
using RimWorld.SketchGen;
using RimWorld.Utility;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Jobs;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Grammar;
using Verse.Noise;
using Verse.Profile;
using Verse.Sound;
using Verse.Steam;
using static RimWorld.ResearchManager;
using static System.Net.Mime.MediaTypeNames;
using static Verse.PawnCapacityUtility;

namespace NAT
{
    [HarmonyPatch(typeof(Selector), nameof(Selector.Select))]
    public class Patch_Selector
    {
        [HarmonyPrefix]
        public static void Prefix(ref object obj)
        {
            if (obj is ISelectionOverride source && source.Override != null)
            {
                obj = source.Override;
            }
        }
    }

    [HarmonyPatch(typeof(MentalStateHandler), nameof(MentalStateHandler.TryStartMentalState))]
    public class Patch_TryStartMentalState
    {
        [HarmonyPrefix]
        public static bool Prefix(MentalStateDef stateDef, ref bool __result, Pawn ___pawn)
        {
            if (___pawn is IMentalBreakBlocker blocker && blocker.BlocksMentalBreak(stateDef))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(MemoryUtility), "ClearAllMapsAndWorld")]
	public static class MemoryUtility_ClearAllMapsAndWorld
	{
		[HarmonyPostfix]
		public static void Postfix()
		{
			CompConverterSubject.subjects.Clear();
			NewAnomalyThreatsUtility.gameComp = null;
		}
	}

	[HarmonyPatch(typeof(PsychicRitualGizmo), nameof(PsychicRitualGizmo.GetGizmos))]
	public static class Patch_PsychicRitualGizmo_GetGizmos
	{
		public static Thing savedTarget;
		public static void Prefix(Thing target)
		{
			savedTarget = target;
		}
		public static void Postfix()
		{
			savedTarget = null;
		}
	}

	[HarmonyPatch(typeof(PsychicRitualGizmo), "VisibleRituals")]
	public static class Patch_PsychicRitualGizmo_VisibleRituals
	{
		public static IEnumerable<PsychicRitualDef_InvocationCircle> Postfix(IEnumerable<PsychicRitualDef_InvocationCircle> __result)
		{
			ThingDef target = Patch_PsychicRitualGizmo_GetGizmos.savedTarget?.def;
			bool flag1 = target == null;
			bool flag2 = target?.HasModExtension<RitualExtension>() == true;
			foreach (PsychicRitualDef_InvocationCircle item in __result)
			{
				if (flag1)
				{
					yield return item;
					continue;
				}
				RitualExtension ext = item.GetModExtension<RitualExtension>();
				if (ext == null)
				{
					if (flag2)
					{
						continue;
					}
					else
					{
						yield return item;
					}
				}
				else if (ext.targetsWhitelist.Contains(target))
				{
					yield return item;
				}
			}
		}
	}

	/*[HarmonyPatch(typeof(PsychicRitualToil_GatherForInvocation), "InvokerGatherPhaseToils")]
	public static class Patch_InvokerGatherPhaseToils
	{
		[HarmonyPostfix]
		public static IEnumerable<PsychicRitualToil> Postfix(IEnumerable<PsychicRitualToil> __result, PsychicRitualDef_InvocationCircle def)
		{
			if (def is PsychicRitualDef_AdditionalOfferings ritual)
			{
				yield return new PsychicRitualToil_BringAdditionalOfferings(ritual);
			}
			foreach (PsychicRitualToil toil in __result)
			{
				yield return toil;
			}
		}
	}*/

	[HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.FinishProject))]
	public class Patch_ResearchManager_FinishProject
	{
		public static bool notifyAfterComplete;

		public static bool shouldReSet;

		public static KnowledgeCategoryProject anomalyCategory;

		private static readonly AccessTools.FieldRef<ResearchManager, Dictionary<ResearchProjectDef, float>> progress = AccessTools.FieldRefAccess<ResearchManager, Dictionary<ResearchProjectDef, float>>(typeof(ResearchManager).DeclaredField("progress"));

		private static readonly AccessTools.FieldRef<ResearchManager, Dictionary<ResearchProjectDef, float>> anomalyKnowledge = AccessTools.FieldRefAccess<ResearchManager, Dictionary<ResearchProjectDef, float>>(typeof(ResearchManager).DeclaredField("anomalyKnowledge"));

		private static readonly FieldInfo currentProj = AccessTools.Field(typeof(ResearchManager), "currentProj");

		[HarmonyPrefix]
		public static void Prefix(ResearchProjectDef proj, ref bool doCompletionDialog, Pawn researcher, ref bool doCompletionLetter)
		{
			if(proj is RepeatedResearchProjectDef def)
			{
				notifyAfterComplete = doCompletionDialog || doCompletionLetter;
				doCompletionDialog = false;
				doCompletionLetter = false;
				ResearchProjectDef curProj = (ResearchProjectDef)currentProj.GetValue(Find.ResearchManager);
				if (curProj == proj)
				{
					shouldReSet = true;
				}
				else
				{
					if (!ModsConfig.AnomalyActive || proj.knowledgeCategory == null)
					{
						return;
					}
					foreach (KnowledgeCategoryProject currentAnomalyKnowledgeProject in Find.ResearchManager.CurrentAnomalyKnowledgeProjects)
					{
						if (currentAnomalyKnowledgeProject.category == proj.knowledgeCategory)
						{
							anomalyCategory = currentAnomalyKnowledgeProject;
							break;
						}
					}
				}
			}
		}

		[HarmonyPostfix]
		public static void Postfix(ResearchProjectDef proj, Pawn researcher)
		{
			if (proj is RepeatedResearchProjectDef def)
			{
				ResearchManager manager = Find.ResearchManager;
				if (proj.knowledgeCategory == null && progress(manager).ContainsKey(proj))
				{
					progress(manager).SetOrAdd(proj, 0);
				}
				else if(anomalyKnowledge(manager).ContainsKey(proj))
				{
					anomalyKnowledge(manager).SetOrAdd(proj, 0);
				}
				if (shouldReSet)
				{
					shouldReSet = false;
					currentProj.SetValue(Find.ResearchManager, proj);
				}
				else if (anomalyCategory != null && proj.knowledgeCategory != null)
				{
					anomalyCategory.project = proj;
				}
				if (notifyAfterComplete)
				{
					notifyAfterComplete = false;
					Messages.Message(def.label + " was advanced", MessageTypeDefOf.PositiveEvent);
				}
				Current.Game.GetComponent<GameComponent_NewAnomalyThreats>().AdvanceResearch(def, researcher);
			}
		}
	}

	[HarmonyPatch(typeof(CompHoldingPlatformTarget), nameof(CompHoldingPlatformTarget.CanBeCaptured), MethodType.Getter)]
	public class Patch_CompHoldingPlatformTarget_CanBeCaptured
	{
		[HarmonyPostfix]
		public static void Postfix(ref bool __result, CompHoldingPlatformTarget __instance)
		{
			if(__instance is CompHoldingPlatformTargetPlus comp)
			{
				__result = comp.CanCapture;
			}
		}
	}

	[HarmonyPatch(typeof(CompHoldingPlatformTarget), nameof(CompHoldingPlatformTarget.Notify_HeldOnPlatform))]
	public class Patch_CompHoldingPlatformTarget_Notify_HeldOnPlatform
	{
		[HarmonyPostfix]
		public static bool Prefix(ThingOwner newOwner, CompHoldingPlatformTarget __instance)
		{
			if (__instance is CompHoldingPlatformTargetPlus comp)
			{
				comp.CapturePawn(newOwner);
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(CompDisruptorFlare), nameof(CompDisruptorFlare.PostSpawnSetup))]
	public class Patch_CompDisruptorFlare
	{
		[HarmonyPostfix]
		public static void Postfix(bool respawningAfterLoad, CompDisruptorFlare __instance)
		{
			if (respawningAfterLoad)
			{
				return;
			}
			IntVec3 pos = __instance.parent.Position;
			float num = __instance.Props.radius;
			Map map = __instance.parent.Map;
			List<Thing> list = new List<Thing>();
			foreach (IntVec3 cell in CellRect.FromCell(pos).ExpandedBy(Mathf.CeilToInt(num)).ClipInsideMap(map))
			{
				foreach(Thing t in cell.GetThingList(map).ToList())
				{
					if (t is ThingWithComps twc && !list.Contains(t) && cell.DistanceTo(pos) <= num)
					{
						twc.BroadcastCompSignal("AffectedByFlare");
						list.Add(t);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(TargetingParameters))]
	[HarmonyPatch(nameof(TargetingParameters.CanTarget))]
	public class Patch_Targeting
	{
		[HarmonyPrefix]
		public static bool Prefix(TargetInfo targ, ITargetingSource source, ref bool __result, TargetingParameters __instance)
		{
			if (targ.Thing is IAlwaysTargetable && __instance.canTargetEntities == true && __instance.canTargetBuildings == true)
			{
				__result = __instance.validator == null ? true : __instance.validator(targ);
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ThingDef), nameof(ThingDef.CanHaveFaction), MethodType.Getter)]
	public class Patch_CanHaveFaction
	{
		[HarmonyPostfix]
		public static void Postfix(ref bool __result, ThingDef __instance)
		{
			if (__result)
			{
				return;
			}
			if (__instance.HasModExtension<CanHaveFactionExtension>())
			{
				__result = true;
			}
		}
	}

	[HarmonyPatch(typeof(TaleRecorder))]
	[HarmonyPatch(nameof(TaleRecorder.RecordTale))]
	public class Patch_Tales
	{
		[HarmonyPrefix]
		public static bool Prefix(TaleDef def, params object[] args)
		{
			if (!typeof(Tale_SinglePawn).IsAssignableFrom(def.taleClass))
			{
				return true;
			}
			for (int i = 0; i < args.Length; i++)
			{
				if (args[i] is Pawn pawn)
				{
					return true;
				}
			}
			return false;
		}
	}

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.IsDuplicate), MethodType.Getter)]
	public class PreventErrorFactionChange
	{
		public static bool prevent = false;
		[HarmonyPostfix]
		public static void Postfix(ref bool __result, Pawn __instance)
		{
			if (__result) return;
            if (prevent)
            {
				__result = true;
			}
		}
	}

	/*[HarmonyPatch(typeof(Verb), nameof(Verb.ApparelPreventsShooting))]
	public class Patch_ApparelPreventsShooting
	{
		[HarmonyPostfix]
		public static void Postfix(ref bool __result, Verb __instance)
		{
			if (__result) return;
			if (__instance.CasterPawn?.health?.hediffSet.HasHediff<Hediff_Subdued>() == true)
			{
				__result = true;
			}
		}
	}*/

	[HarmonyPatch(typeof(PawnCapacityUtility), nameof(PawnCapacityUtility.CalculateCapacityLevel))]
	public static class PawnCapacityUtility_CalculateCapacityLevel
	{
		[HarmonyPostfix]
		public static void Postfix(ref float __result, HediffSet diffSet, PawnCapacityDef capacity, ref List<CapacityImpactor> impactors)
		{
			if(diffSet.pawn is ICapacityAffect aff)
			{
				__result = aff.AffectCapacity(__result, diffSet, capacity, ref impactors);
			}
		}
	}

	[HarmonyPatch(typeof(QuestPart_EntityArrival), "Notify_QuestSignalReceived")]
	public class Patch_EntityArrivalOverride
	{
		private static readonly SimpleCurve ChanceOfOverrideByDefsCount = new SimpleCurve
		{
			new CurvePoint(0f, 0f),
			new CurvePoint(1f, 0.2f),
			new CurvePoint(5f, 0.55f),
			new CurvePoint(10f, 0.75f)
		};

		[HarmonyPrefix]
		public static bool Prefix(Map ___map, Signal signal, string ___inSignal)
		{
			if (!signal.tag.StartsWith(___inSignal) || NewAnomalyThreatsUtility.Settings.endingExtensionsChance < 0.01f)
			{
				return true;
			}
			VoidAwakeningUtility.DecodeWaveType(signal.tag, out var waveType, out var pointsFactor);
			if (waveType != VoidAwakeningUtility.WaveType.Twisted)
			{
				return true;
			}
			List<EndGameRaidDef> defs = DefDatabase<EndGameRaidDef>.AllDefsListForReading;
			if (defs.NullOrEmpty())
			{
				return true;
			}
			defs.RemoveWhere((x) => !x.isWave);
			if (!Rand.Chance(NewAnomalyThreatsUtility.Settings.endingExtensionsChance * ChanceOfOverrideByDefsCount.Evaluate(defs.Sum((x)=>x.commonality))))
			{
				return true;
			}
			bool flag = false;
			try
			{
				EndGameRaidDef def = defs.RandomElementByWeight((x) => x.commonality);
				flag = def.TryFireWave(___map, StorytellerUtility.DefaultThreatPointsNow(___map));
			}
			catch (Exception ex)
			{
				Log.Error("New Anomaly Threats - Could not create entity wave:" + ex);
				return true;
			}
			return !flag;
		}
	}

	[HarmonyPatch(typeof(BackCompatibility), nameof(BackCompatibility.BackCompatibleDefName))]
	public class Patch_BackCompatibility
	{
		[HarmonyPrefix]
		public static bool Prefix(Type defType, string defName, ref string __result)
		{
			string newDefName = BackCompatibleDefName(defType, defName);
			if (newDefName != null)
			{
				__result = newDefName;
				return false;
			}
			return true;
		}

		public static string BackCompatibleDefName(Type defType, string defName)
		{
			if (defType == typeof(ThingDef))
			{
				switch (defName)
				{
					case "NAT_EliteRustedSoldier":
						return "NAT_RustedSoldier";
					case "NAT_RustedFieldMarshal":
						return "NAT_RustedOfficer";
					case "NAT_RustedSphere":
						return "NAT_RustedMass";
					case "NAT_Collector_Reworked":
						return "NAT_Collector";
					case "NAT_RustedSculpture_Rifleman":
					case "NAT_RustedSculpture_Gunner":
					case "NAT_RustedSculpture_Grenadier":
					case "NAT_RustedSculpture_Hussar":
						return "NAT_RustedSculpture_Soldier";
					case "NAT_Gun_RustedHeatspiker":
						return "NAT_Gun_HeatspikeRifle";
					case "NAT_Gun_RustedFleshmelter":
						return "NAT_Gun_Fleshmelter";
				}
			}
			if (defType == typeof(PawnKindDef))
			{
				switch (defName)
				{
					case "NAT_EliteRustedSoldier":
						return "NAT_RustedSoldier";
					case "NAT_RustedFieldMarshal":
						return "NAT_RustedOfficer";
					case "NAT_RustedSphere":
						return "NAT_RustedMass";
					case "NAT_Collector_Reworked":
						return "NAT_Collector";
				}
			}
			if (defType == typeof(JobDef))
			{
				switch (defName)
				{
					case "NAT_CollectorWait_Reworked":
						return "NAT_CollectorWait";
					case "NAT_CollectorSteal_Reworked":
						return "NAT_CollectorSteal";
					case "NAT_RustedSphere":
						return "NAT_RustedMass";
					case "NAT_Collector_Reworked":
						return "NAT_Collector";
				}
			}
			return null;
		}
	}
}