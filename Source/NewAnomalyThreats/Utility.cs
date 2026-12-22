using LudeonTK;
using RimWorld;
using RimWorld.QuestGen;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using static Unity.IO.LowLevel.Unsafe.AsyncReadManagerMetrics;
using static UnityEngine.GraphicsBuffer;

namespace NAT
{
	public static class NewAnomalyThreatsUtility
	{
		public static GameComponent_NewAnomalyThreats Comp => gameComp ?? Current.Game.GetComponent<GameComponent_NewAnomalyThreats>();

		public static GameComponent_NewAnomalyThreats gameComp;

		public static NewAnomalyThreatsSettings Settings
		{
			get
			{
				if (settings == null)
				{
					settings = LoadedModManager.GetMod<NewAnomalyThreatsMod>().GetSettings<NewAnomalyThreatsSettings>();
				}
				return settings;
			}
		}

		private static NewAnomalyThreatsSettings settings;

		public static string NeedGameRestart => "NAT_NeedGameRestart".Translate().Colorize(ColorLibrary.RedReadable);

		/*public static void Log(string message)
		{
			if (Prefs.DevMode)
			{
				Verse.Log.Message(message);
				
			}
		}*/

		public static int StackCount(this List<Thing> list, ThingDef def)
		{
			if (list.NullOrEmpty())
			{
				return 0;
			}
			int count = 0;
			foreach (Thing thing in list)
			{
				if(thing.def == def)
				{
					count += thing.stackCount;
				}
			}
			return count;
		}

		public static bool AnyAdjacentCellsWalkable(this IntVec3 cell, Map map)
		{
			
			if (new IntVec3(Mathf.Max(cell.x - 1, 0), 0, cell.z).Walkable(map))
			{
				return true;
			}
			if (new IntVec3(cell.x, 0, Mathf.Max(cell.z - 1, 0)).Walkable(map))
			{
				return true;
			}
			if (new IntVec3(Mathf.Min(cell.x + 1, map.Size.x), 0, cell.z).Walkable(map))
			{
				return true;
			}
			if (new IntVec3(cell.x, 0, Mathf.Min(cell.z + 1, map.Size.z)).Walkable(map))
			{
				return true;
			}
			return false;
		}

		public static IEnumerable<PawnKindDef> GeneratePawnsFromOptions(List<PawnGenOption> options, float points, bool breakOnlyOnZero = true)
		{
			float num = points;
			while (num > 0)
			{
				if(options.TryRandomElementByWeight(WeightGetter, out var result))
				{
					num -= result.kind.combatPower;
					yield return result.kind;
				}
				else
				{
					break;
				}
			}
			float WeightGetter(PawnGenOption option)
			{
				if(!breakOnlyOnZero && option.kind.combatPower > num)
				{
					return 0f;
				}
				return option.selectionWeight;
			}
		}

		public static void SetFactionNoError(this Pawn pawn, Faction faction)
		{
			PreventErrorFactionChange.prevent = true;
			pawn.SetFaction(faction);
			PreventErrorFactionChange.prevent = false;
		}

		public static void RemoveHediffs(this Pawn pawn, Predicate<Hediff> validator)
		{
			if(validator == null || pawn == null || pawn.health == null)
			{
				return;
			}
			foreach(Hediff hediff in pawn.health.hediffSet.hediffs.ToList())
			{
				if (validator(hediff))
				{
					pawn.health.RemoveHediff(hediff);
				}
			}
		}

		public static void LaunchProjectileInACircle(IntVec3 origin, Map map, ThingDef projectileDef, float maxRange, Thing caster, List<Thing> ignoredThings = null, float lineInterval = 0.3f, ProjectileHitFlags projectileHitFlags = ProjectileHitFlags.All, float pawnHitChance = 0.8f, float buildingHitChance = 0.8f, float groundHitChance = 0.05f)
		{
			IntVec3 targetCell = origin;
			Vector3 targetPos = Vector3.zero;
			Vector3 baseVector = Vector3.right.RotatedBy(Rand.Range(0, 360));
			bool metSolidWall = false;
            IntVec3 firstSolidWallCell = IntVec3.Invalid;
			LocalTargetInfo target = LocalTargetInfo.Invalid;
			float num = 0;
            while (num <= maxRange)
			{
				targetPos += baseVector;
				num = (float)Math.Sqrt(targetPos.x * targetPos.x + targetPos.z * targetPos.z);
                IntVec3 cell = origin + targetPos.ToIntVec3();
				if(cell == targetCell)
				{
					continue;
				}
				if (!cell.InBounds(map))
				{
					break;
				}
				targetCell = cell;
                if (!metSolidWall && cell.FilledNotDoor(map))
				{
					metSolidWall = true;
					firstSolidWallCell = cell;
                }
				else
				{
					Thing t = GetHitThing(cell);
					if(t != null)
					{
						target = t;
						break;
					}
                }
				if (!metSolidWall && num > 2 && Rand.Chance(groundHitChance))
				{
                    break;
                }
            }
			if (metSolidWall)
			{
				target = firstSolidWallCell.GetEdifice(map);
            }
			else
			{
				target = targetCell;
            }
            ((Projectile)GenSpawn.Spawn(projectileDef, origin, map)).Launch(caster, origin.ToVector3Shifted(), target, target, projectileHitFlags, true);
			//map.debugDrawer.FlashLine(origin, targetCell, 120);
			Thing GetHitThing(IntVec3 c)
			{
                List<Thing> thingList = c.GetThingList(map);
                for (int i = 0; i < thingList.Count; i++)
                {
                    Thing thing = thingList[i];
                    if (thing == caster)
                    {
                        continue;
                    }
                    if (thing is Pawn pawn)
                    {
                        float num = pawnHitChance * Mathf.Clamp(pawn.BodySize, 0.5f, 2f);
                        if (pawn.GetPosture() != PawnPosture.Standing)
                        {
                            num *= 0.1f;
                        }
                        if (caster != null && pawn.Faction != null && caster.Faction != null && !pawn.Faction.HostileTo(caster.Faction))
                        {
                            continue;
                        }
                        if (Rand.Chance(num) && (!metSolidWall || ShootLeanUtility.CellCanSeeCell(origin, pawn.Position, map)))
                        {
                            metSolidWall = false;
							return pawn;
                        }
                    }
					else if (metSolidWall)
					{
						continue;
					}
                    else if (CoverUtility.ThingCovered(thing, map))
                    {
                        continue;
                    }
                    else if (thing.def.fillPercent > 0 && Rand.Chance(thing.def.fillPercent * buildingHitChance))
                    {
                        return thing;
                    }
                }
				return null;
            }
        }

        public static bool FilledNotDoor(this IntVec3 c, Map map)
        {
            Building edifice = c.GetEdifice(map);
            if (edifice != null && edifice.def.Fillage == FillCategory.Full )
            {
				if(edifice is Building_Door door && !door.Open)
				{
					return false;
				}
                return true;
            }
            return false;
        }

		private static PawnReflection buffer = new PawnReflection();

        [DebugAction("NAT", null, false, false, false, false, false, 0, false, actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void GetReflectionFrom()
        {
            foreach(Thing item in UI.MouseCell().GetThingList(Find.CurrentMap)
                        .ToList())
                    {
                if (item is Pawn pawn && pawn.RaceProps.Humanlike)
                {
                    buffer = new PawnReflection();
                    buffer.TryCopyFromPawn(pawn);
                    DebugActionsUtility.DustPuffFrom(item);
                    break;
                }
                else if (item.TryGetComp(out CompPawnReflectionHolder comp))
                {
                    buffer = comp.reflection;
                    DebugActionsUtility.DustPuffFrom(item);
                    break;
                }
            }
        }

        [DebugAction("NAT", null, false, false, false, false, false, 0, false, actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SetReflectionTo()
        {
            foreach (Thing item in UI.MouseCell().GetThingList(Find.CurrentMap)
                        .ToList())
            {
                if (item is Pawn pawn && pawn.RaceProps.Humanlike)
                {
                    buffer.TryCopyToPawn(pawn);
                    DebugActionsUtility.DustPuffFrom(item);
                    break;
                }
				else if (item.TryGetComp(out CompPawnReflectionHolder comp))
				{
                    comp.reflection = buffer;
                    DebugActionsUtility.DustPuffFrom(item);
                    break;
                }
            }
        }

        [DebugOutput("NAT", true)]
		private static void NewAnomalyThreatsComponent()
		{
			Log.Message(Scribe.saver.DebugOutputFor(Current.Game.GetComponent<GameComponent_NewAnomalyThreats>()));
		}

		[DebugAction("NAT", null, false, false, false, false, false, 0, false, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static List<DebugActionNode> CallAnomalyBoss()
		{
			List<DebugActionNode> list = new List<DebugActionNode>();
			Map map = Find.CurrentMap;
			IntVec3 cell = RCellFinder.RandomAnimalSpawnCell_MapGen(map);
			foreach (AnomalyBoss boss in Comp.bossManager.bosses)
			{
				AnomalyBoss localBoss = boss;
				string text = localBoss.def.defName;
				bool canCall = localBoss.ticksIncomingLeft < 0 && localBoss.CanCall(cell, map);
				if (!canCall)
				{
					text += " [NO]";
				}
				DebugActionNode debugActionNode = new DebugActionNode(text);
				if (canCall)
				{
					debugActionNode.childGetter = delegate
					{
						List<DebugActionNode> list2 = new List<DebugActionNode>();
						GameComponent_Bossgroup component = Current.Game.GetComponent<GameComponent_Bossgroup>();
						list2.Add(new DebugActionNode("*Current (" + StorytellerUtility.DefaultThreatPointsNow(map) + ")", DebugActionType.Action, delegate
						{
							localBoss.ResetPoints();
							localBoss.Call(cell, map);
						}));
						foreach (float item in DebugActionsUtility.PointsOptions(extended: true))
						{
							float localP = item;
							list2.Add(new DebugActionNode(localP + " points", DebugActionType.Action, delegate
							{
								localBoss.ResetPoints();
								localBoss.lastPoints = localP;
								localBoss.Call(cell, map);
							}));
						}
						return list2;
					};
				}
				
				list.Add(debugActionNode);
			}
			return list;
		}
	}
}
