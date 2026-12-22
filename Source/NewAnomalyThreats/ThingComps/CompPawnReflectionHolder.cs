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
using System.Net.NetworkInformation;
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

namespace NAT
{
	public class CompProperties_PawnReflectionHolder : CompProperties
	{
		public PawnReflectionGenerator generatorForSpawn;

        public PawnReflectionGenerator generatorForTrader;

		public bool oneUse = true;

        public CompProperties_PawnReflectionHolder()
		{
			compClass = typeof(CompPawnReflectionHolder);
		}
	}

	public class CompPawnReflectionHolder : ThingComp
	{
		public CompProperties_PawnReflectionHolder Props => (CompProperties_PawnReflectionHolder)props;

		public PawnReflection reflection;

        public override void PostPostMake()
        {
            base.PostPostMake();
			if (Props.generatorForSpawn != null)
			{
                reflection = Props.generatorForSpawn.Generate();
            }
        }

        public override void PostPostGeneratedForTrader(TraderKindDef trader, PlanetTile forTile, Faction forFaction)
        {
            base.PostPostGeneratedForTrader(trader, forTile, forFaction);
            if (Props.generatorForTrader != null)
            {
				reflection = null;
                reflection = Props.generatorForTrader.Generate(forFaction, trader);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref reflection, "reflection");
        }
	}
}