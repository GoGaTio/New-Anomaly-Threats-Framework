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
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using System.Xml.XPath;
using System.Xml.Xsl;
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
using static System.Net.Mime.MediaTypeNames;

namespace NAT
{
    public class CompProperties_UseEffectGiveKnowledge : CompProperties_UseEffect
    {
        public FloatRange? expRange = null;

        public FloatRange knowledgeAmountRange;

        public KnowledgeCategoryDef knowledgeCategory;

        public float roundingTo = 0.1f;

        public CompProperties_UseEffectGiveKnowledge()
        {
            compClass = typeof(CompUseEffect_GiveKnowledge);
        }

        public override void ResolveReferences(ThingDef parentDef)
        {
            base.ResolveReferences(parentDef);
            if (knowledgeCategory == null)
            {
                knowledgeCategory = KnowledgeCategoryDefOf.Basic;
            }
        }
    }
    public class CompUseEffect_GiveKnowledge : CompUseEffect
    {
        public CompProperties_UseEffectGiveKnowledge Props => (CompProperties_UseEffectGiveKnowledge)props;

        public override void DoEffect(Pawn user)
        {
            KnowledgeCategoryDef knowledgeCategory = Props.knowledgeCategory;
            ResearchProjectDef curProject = Find.ResearchManager.GetProject(knowledgeCategory);
            List<ResearchProjectDef> projects = DefDatabase<ResearchProjectDef>.AllDefs.Where(x => x.knowledgeCategory == knowledgeCategory && !x.IsFinished).ToList();
            if(!projects.NullOrEmpty() && projects.TryRandomElementByWeight(p => WeightGetter(p), out var project))
            {
                float progress = Mathf.Min(Mathf.RoundToMultipleOf(Props.knowledgeAmountRange.RandomInRange, Props.roundingTo), project.Cost - project.ProgressReal - 1f);
                MoteMaker.ThrowText(parent.DrawPos, parent.Map, $"{knowledgeCategory.LabelCap} +{progress:0.00}", 3f);
                Find.ResearchManager.ApplyKnowledge(project, progress, out var _);
            }
            if(user.skills != null && Props.expRange != null)
            {
                user.skills.Learn(SkillDefOf.Intellectual, Props.expRange.Value.RandomInRange, direct: true, ignoreLearnRate: false);
            }
            float WeightGetter(ResearchProjectDef proj)
            {
                float num = 100 / proj.knowledgeCost;
                if (curProject == proj)
                {
                    num *= 1.25f;
                }
                else if (proj.IsHidden)
                {
                    num *= 0.75f;
                }
                return num;
            }
        }
    }
}