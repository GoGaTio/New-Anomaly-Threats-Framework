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
	public class CompProperties_DamageField : CompProperties
	{
        public Color? fieldEdgesColor = null;

        public int ticksInterval = 30;

        public DamageDef damageDef;

        public FloatRange damageRange;

        public FloatRange penetrationRange;

        public CompProperties_DamageField()
		{
			compClass = typeof(CompDamageField);
		}
	}

	public class CompDamageField : ThingComp
	{
		public CompProperties_DamageField Props => (CompProperties_DamageField)props;

        public int ticksIntervalLeft = -1;

        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
			if(Props.fieldEdgesColor  != null)
			{
                GenDraw.DrawFieldEdges(parent.OccupiedRect().Cells.ToList(), Props.fieldEdgesColor.Value);
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            ticksIntervalLeft--;
            if (ticksIntervalLeft > 0)
            {
                return;
            }
            ticksIntervalLeft = Props.ticksInterval;
            Map map = parent.Map;
            CellRect rect = parent.OccupiedRect();
            foreach(Pawn p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (rect.Contains(p.Position))
                {
                    Affect(p);
                }
            }
        }

        public virtual void Affect(Pawn pawn)
        {
            if (pawn.Faction.HostileTo(parent.Faction))
            {
                pawn.TakeDamage(new DamageInfo(Props.damageDef, Props.damageRange.RandomInRange, Props.penetrationRange.RandomInRange, instigator: parent, intendedTarget: pawn));
            }
        }

        public override void PostExposeData()
        {
            Scribe_Values.Look(ref ticksIntervalLeft, "ticksIntervalLeft", 0);
        }
    }
}