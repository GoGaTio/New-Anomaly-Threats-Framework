using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using UnityEngine;
using Verse;
using Verse.Sound;
using static RimWorld.SkillUI;

namespace NAT
{
    public class PawnlessSkillRecord : IExposable
    {
        public SkillDef def;

        public int levelInt;

        public Passion passion;

        public float xpSinceLastLevel;

        public int GetLevelForUI(bool disabled = false)
        {
            if (disabled)
            {
                return 0;
            }
            return Mathf.Clamp(levelInt, 0, 20);
        }

        public string LevelDescriptor(bool disabled = false) => GetLevelForUI(disabled) switch
        {
            0 => "Skill0".Translate(),
            1 => "Skill1".Translate(),
            2 => "Skill2".Translate(),
            3 => "Skill3".Translate(),
            4 => "Skill4".Translate(),
            5 => "Skill5".Translate(),
            6 => "Skill6".Translate(),
            7 => "Skill7".Translate(),
            8 => "Skill8".Translate(),
            9 => "Skill9".Translate(),
            10 => "Skill10".Translate(),
            11 => "Skill11".Translate(),
            12 => "Skill12".Translate(),
            13 => "Skill13".Translate(),
            14 => "Skill14".Translate(),
            15 => "Skill15".Translate(),
            16 => "Skill16".Translate(),
            17 => "Skill17".Translate(),
            18 => "Skill18".Translate(),
            19 => "Skill19".Translate(),
            20 => "Skill20".Translate(),
            _ => "Unknown",
        };

        public PawnlessSkillRecord()
        {
        }

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref levelInt, "level", 0);
            Scribe_Values.Look(ref xpSinceLastLevel, "xpSinceLastLevel", 0f);
            Scribe_Values.Look(ref passion, "passion", Passion.None);
        }
    }

    public class PawnlessTrait : IExposable
    {
        public TraitDef def;

        public int degree;

        public string tipString;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref degree, "degree", 0);
            Scribe_Values.Look(ref tipString, "tipString");
            if (Scribe.mode == LoadSaveMode.ResolvingCrossRefs && def == null)
            {
                def = DefDatabase<TraitDef>.GetRandom();
                degree = PawnGenerator.RandomTraitDegree(def);
            }
        }
    }

    public class PawnReflection : IExposable
    {
        public Name name;

        public Gender gender;

        public long birthAbsTicksInt = -1L;

        public List<PawnlessSkillRecord> skills = new List<PawnlessSkillRecord>();

        public Ideo ideo;

        public string incapableOfTitle;

        public BackstoryDef childhood;

        public string childhoodTitle;

        public BackstoryDef adulthood;

        public string adulthoodTitle;

        public string birthLastName;

        public ColorDef favoriteColor;

        public List<PawnlessTrait> traits = new List<PawnlessTrait>();

        public List<AbilityDef> abilities = new List<AbilityDef>();

        public bool TryCopyFromPawn(Pawn pawn, bool copyIdeo = true)
        {
            string stage = "NotStarted";
            try
            {
                stage = "Gender";
                gender = pawn.gender;
                stage = "Name";
                if(pawn.Name is NameTriple triple)
                {
                    name = new NameTriple(triple.First, triple.Nick, triple.Last);
                }
                else
                {
                    name = new NameSingle(pawn.Name.ToStringFull);
                }
                stage = "Age";
                birthAbsTicksInt = pawn.ageTracker.BirthAbsTicks;
                stage = "Skills";
                skills = new List<PawnlessSkillRecord>();
                foreach(SkillRecord s in pawn.skills.skills)
                {
                    if(s.def == null)
                    {
                        continue;
                    }
                    skills.Add(new PawnlessSkillRecord() { def = s.def, levelInt = s.levelInt, passion = s.passion, xpSinceLastLevel = s.xpSinceLastLevel });
                }
                if (copyIdeo && ModsConfig.IdeologyActive)
                {
                    stage = "Ideo";
                    ideo = pawn.Ideo;
                }
                stage = "Story";
                adulthood = pawn.story.Adulthood;
                if (adulthood == null)
                {
                    adulthood = VanillaDefOf.UnknownAdulthood;
                }
                adulthoodTitle = adulthood.FullDescriptionFor(pawn).Resolve();
                childhood = pawn.story.Childhood;
                if (childhood == null)
                {
                    childhood = VanillaDefOf.UnknownChildhood;
                }
                childhoodTitle = childhood.FullDescriptionFor(pawn).Resolve();
                incapableOfTitle = "IncapableOf".Translate(pawn).AsTipTitle();
                birthLastName = pawn.story.birthLastName;
                favoriteColor = pawn.story.favoriteColor;
                stage = "Traits";
                foreach (Trait t in pawn.story.traits.allTraits)
                {
                    if (t.def == null || t.sourceGene != null)
                    {
                        continue;
                    }
                    traits.Add(new PawnlessTrait() { def = t.def, degree = t.Degree, tipString = t.TipString(pawn) });
                }
            }
            catch (Exception ex)
            {
                Log.Error("Error trying to copy reflection from " + pawn.ToString() + " on stage \"" + stage + "\": " + ex);
                return false;
            }
            return true;
        }

        public bool TryCopyToPawn(Pawn pawn)
        {
            string stage = "NotStarted";
            try
            {
                stage = "Gender";
                pawn.gender = gender;
                stage = "Name";
                if (name is NameTriple triple)
                {
                    pawn.Name = new NameTriple(triple.First, triple.Nick, triple.Last);
                }
                else
                {
                    pawn.Name = new NameSingle(name.ToStringFull);
                }
                stage = "Age";
                pawn.ageTracker.BirthAbsTicks = birthAbsTicksInt;
                stage = "Story";
                pawn.story.Adulthood = adulthood;
                pawn.story.Childhood = childhood;
                pawn.story.birthLastName = birthLastName;
                pawn.story.favoriteColor = favoriteColor;
                if (!abilities.NullOrEmpty())
                {
                    stage = "Abilities";
                    if(pawn.abilities == null)
                    {
                        pawn.abilities = new Pawn_AbilityTracker(pawn);
                    }
                    else
                    {
                        pawn.abilities.abilities = new List<Ability>();
                        pawn.abilities.Notify_TemporaryAbilitiesChanged();
                    }
                    for (int num2 = 0; num2 < abilities.Count; num2++)
                    {
                        pawn.abilities.GainAbility(abilities[num2]);
                    }
                }
                stage = "Traits";
                pawn.story.traits.allTraits = new List<Trait>();
                foreach (PawnlessTrait t in traits)
                {
                    if (t.def == null)
                    {
                        continue;
                    }
                    pawn.story.traits.GainTrait(new Trait(t.def, t.degree));
                }
                stage = "Skills";
                pawn.skills.skills = new List<SkillRecord>();
                foreach (PawnlessSkillRecord s in skills)
                {
                    if (s.def == null)
                    {
                        continue;
                    }
                    pawn.skills.skills.Add(new SkillRecord(pawn, s.def) { levelInt = s.levelInt, passion = s.passion, xpSinceLastLevel = s.xpSinceLastLevel });
                }
                stage = "Set values dirty";
                pawn.Notify_DisabledWorkTypesChanged();
                pawn.Drawer.renderer.SetAllGraphicsDirty();
                pawn.skills.Notify_SkillDisablesChanged();
                pawn.skills.DirtyAptitudes();
                pawn.needs.mood.thoughts.situational.Notify_SituationalThoughtsDirty();
                if (ModsConfig.IdeologyActive && ideo != null && !Find.IdeoManager.classicMode)
                {
                    stage = "Ideo";
                    pawn.ideo?.SetIdeo(ideo);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Error trying to copy reflection to " + pawn.ToString() + " on stage \"" + stage + "\": " + ex);
                return false;
            }
            return true;
        }

        public void CheckIssues()
        {
            skills.RemoveAll((PawnlessSkillRecord x) => x?.def == null);
            abilities.RemoveAll((AbilityDef x) => x == null);
            if (childhood == null)
            {
                childhood = DefDatabase<BackstoryDef>.AllDefs.Where((BackstoryDef bs) => bs.slot == BackstorySlot.Childhood).RandomElement();
            }
            if (adulthood == null)
            {
                adulthood = DefDatabase<BackstoryDef>.AllDefs.Where((BackstoryDef bs) => bs.slot == BackstorySlot.Adulthood).RandomElement();
            }
            List<SkillDef> allDefsListForReading = DefDatabase<SkillDef>.AllDefsListForReading;
            for (int num = 0; num < allDefsListForReading.Count; num++)
            {
                bool flag = false;
                for (int num2 = 0; num2 < skills.Count; num2++)
                {
                    if (skills[num2].def == allDefsListForReading[num])
                    {
                        flag = true;
                        break;
                    }
                }
                if (!flag)
                {
                    skills.Add(new PawnlessSkillRecord() { def = allDefsListForReading[num] });
                }
            }
        }

        public void ExposeData()
        {
            Scribe_Deep.Look(ref name, "name");
            Scribe_Values.Look(ref gender, "gender", Gender.Male);
            Scribe_Values.Look(ref birthAbsTicksInt, "birthAbsTicks", 0L);
            Scribe_Collections.Look(ref skills, "skills", LookMode.Deep);
            Scribe_References.Look(ref ideo, "ideo");
            Scribe_Collections.Look(ref traits, "traits", LookMode.Deep);
            Scribe_Values.Look(ref adulthoodTitle, "adulthoodTitle");
            Scribe_Values.Look(ref childhoodTitle, "childhoodTitle");
            Scribe_Values.Look(ref incapableOfTitle, "incapableOfTitle");
            Scribe_Values.Look(ref birthLastName, "birthLastName");
            Scribe_Defs.Look(ref favoriteColor, "favoriteColorDef");
            Scribe_Collections.Look(ref abilities, "abilities", LookMode.Def);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                skills.RemoveAll((PawnlessSkillRecord x) => x?.def == null);
                abilities.RemoveAll((AbilityDef x) => x == null);
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                string childDefName = null;
                Scribe_Values.Look(ref childDefName, "childhood");
                if (!childDefName.NullOrEmpty())
                {
                    childhood = DefDatabase<BackstoryDef>.AllDefs.FirstOrDefault((BackstoryDef b) => b.defName == childDefName);
                    if (childhood == null)
                    {
                        childhood = DefDatabase<BackstoryDef>.AllDefs.Where((BackstoryDef bs) => bs.slot == BackstorySlot.Childhood).RandomElement();
                    }
                }
                string adultDefName = null;
                Scribe_Values.Look(ref adultDefName, "adulthood");
                if (adultDefName.NullOrEmpty())
                {
                    return;
                }
                adulthood = DefDatabase<BackstoryDef>.AllDefs.FirstOrDefault((BackstoryDef b) => b.defName == adultDefName);
                if (adulthood == null)
                {
                    adulthood = DefDatabase<BackstoryDef>.AllDefs.Where((BackstoryDef bs) => bs.slot == BackstorySlot.Adulthood).RandomElement();
                }
            }
            else if (Scribe.mode == LoadSaveMode.Saving)
            {
                Scribe_Defs.Look(ref childhood, "childhood");
                Scribe_Defs.Look(ref adulthood, "adulthood");
            }
        }

        public WorkTags DisabledWorkTags
        {
            get
            {
                WorkTags workTags = WorkTags.None;
                if (childhood != null)
                {
                    workTags |= childhood.workDisables;
                }
                if (adulthood != null)
                {
                    workTags |= adulthood.workDisables;
                }
                for (int i = 0; i < traits.Count; i++)
                {
                    workTags |= traits[i].def.disabledWorkTags;
                }
                return workTags;
            }
        }

        private List<WorkTypeDef> cachedDisabledWorkTypes;

        public List<WorkTypeDef> DisabledWorkTypes
        {
            get
            {
                if (cachedDisabledWorkTypes == null)
                {
                    cachedDisabledWorkTypes = new List<WorkTypeDef>();
                    List<WorkTypeDef> allDefsListForReading = DefDatabase<WorkTypeDef>.AllDefsListForReading;
                    for (int i = 0; i < allDefsListForReading.Count; i++)
                    {
                        if (!AllowsWorkType(allDefsListForReading[i]))
                        {
                            cachedDisabledWorkTypes.Add(allDefsListForReading[i]);
                        }
                    }
                }
                return cachedDisabledWorkTypes;
            }
        }

        private bool AllowsWorkType(WorkTypeDef workType)
        {
            return (DisabledWorkTags & workType.workTags) == 0;
        }
    }

    public abstract class PawnReflectionGenerator
    {
        public abstract PawnReflection Generate(Faction forFaction = null, TraderKindDef trader = null);
    }

    public class PawnReflectionGenerator_FixedKind : PawnReflectionGenerator
    {
        public PawnKindDef kindDef;
        public override PawnReflection Generate(Faction forFaction = null, TraderKindDef trader = null)
        {
            if(kindDef == null)
            {
                return null;
            }
            PawnReflection reflection = new PawnReflection();
            Pawn pawn = PawnGenerator.GeneratePawn(kindDef, forFaction);
            if(pawn != null && reflection.TryCopyFromPawn(pawn))
            {
                pawn.Destroy();
                return reflection;
            }
            return null;
        }
    }

    public class PawnReflectionGenerator_Ancient : PawnReflectionGenerator
    {
        public PawnKindDef kindDef;

        public FloatRange yearsFromZeroOffsetRange;

        public override PawnReflection Generate(Faction forFaction = null, TraderKindDef trader = null)
        {
            if (kindDef == null)
            {
                return null;
            }
            PawnReflection reflection = new PawnReflection();
            Pawn pawn = PawnGenerator.GeneratePawn(kindDef, forFaction);
            pawn.story.Childhood = VanillaDefOf.UnknownChildhood;
            pawn.story.Adulthood = VanillaDefOf.UnknownAdulthood;
            pawn.ageTracker.BirthAbsTicks = (-GenDate.Year(0, 0) + (long)yearsFromZeroOffsetRange.RandomInRange) * 3600000L;
            if (pawn != null && reflection.TryCopyFromPawn(pawn))
            {
                pawn.Destroy();
                return reflection;
            }
            return null;
        }
    }
}
