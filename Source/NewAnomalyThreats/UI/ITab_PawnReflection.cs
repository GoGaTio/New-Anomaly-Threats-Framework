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
    [StaticConstructorOnStartup]
    public class ITab_PawnReflection : ITab
    {
        private static readonly Color FavColorBoxColor = new Color(0.25f, 0.25f, 0.25f);

        private PawnReflection Reflection
        {
            get
            {
                return SelThing.TryGetComp<CompPawnReflectionHolder>()?.reflection;
            }
        }

        public override bool IsVisible => Reflection != null;

        public ITab_PawnReflection()
        {
            labelKey = "TabCharacter";
            tutorTag = "Character";
        }

        protected override void UpdateSize()
        {
            base.UpdateSize();
            size = CharacterCardUtility.BasePawnCardSize + new UnityEngine.Vector2(17f, 17f) * 2f;
        }

        protected override void FillTab()
        {
            UpdateSize();
            UnityEngine.Vector2 vector = CharacterCardUtility.BasePawnCardSize;
            DrawCharacterCard(new Rect(17f, 17f, vector.x, vector.y), Reflection);
        }

        public override void OnOpen()
        {
            base.OnOpen();
            ResetSkills();
        }

        public static void DrawCharacterCard(Rect rect, PawnReflection reflection)
        {
            Widgets.BeginGroup(rect);
            Rect rect3 = new Rect(0f, 0f, 300f, 30);
            rect3.width = 999f;
            Text.Font = GameFont.Medium;
            string text = reflection.name.ToStringFull.CapitalizeFirst();
            Widgets.Label(rect3, text);
            Text.Font = GameFont.Small;
            float num2 = rect3.height + 10f;
            float num3 = num2;
            num2 = DoTopStack(reflection, rect, num2);
            if (num2 - num3 < 78f)
            {
                num2 += 15f;
            }
            Rect leftRect = new Rect(0f, num2, 250f, rect.height - num2);
            DoLeftSection(rect, leftRect, reflection);
            Rect rect13 = new Rect(leftRect.xMax, num2, 258f, rect.height - num2);
            Widgets.BeginGroup(rect13);
            DrawSkillsOf(mode: (Current.ProgramState != ProgramState.Playing) ? SkillUI.SkillDrawMode.Menu : SkillUI.SkillDrawMode.Gameplay, reflection: reflection, offset: UnityEngine.Vector2.zero, container: rect13);
            Widgets.EndGroup();
            Widgets.EndGroup();
        }

        private static float DoTopStack(PawnReflection reflection, Rect rect, float curY)
        {
            List<GenUI.AnonymousStackElement> tmpStackElements = new List<GenUI.AnonymousStackElement>();
            float num = rect.width - 10f;
            float width = num;
            Text.Font = GameFont.Small;
            string mainDesc = (reflection.gender == Gender.None) ? string.Empty : reflection.gender.GetLabel(false).CapitalizeFirst();
            if (mainDesc.Length > 0)
            {
                mainDesc += ", ";
            }
            mainDesc += "AgeIndicator".Translate((int)((GenTicks.TicksAbs - reflection.birthAbsTicksInt) / 3600000));
            mainDesc.CapitalizeFirst();
            tmpStackElements.Add(new GenUI.AnonymousStackElement
            {
                drawer = delegate (Rect r)
                {
                    Widgets.Label(r, mainDesc);
                    if (Mouse.IsOver(r))
                    {
                        (GenTicks.TicksAbs - reflection.birthAbsTicksInt).TicksToPeriod(out var years, out var quadrums, out var days, out var _);
                        string text = "FullDate".Translate(Find.ActiveLanguageWorker.OrdinalNumber(GenDate.DayOfSeason(reflection.birthAbsTicksInt, 0f) + 1), GenDate.Quadrum(reflection.birthAbsTicksInt, 0f).Label(), GenDate.Year(reflection.birthAbsTicksInt, 0f));
                        TooltipHandler.TipRegion(r, () => "Born".Translate(text) + "\n" + "AgeChronological".Translate(years, quadrums, days), 6873641);
                    }
                },
                width = Text.CalcSize(mainDesc).x + 5f
            });
            if (!Find.IdeoManager.classicMode && reflection.ideo != null && ModsConfig.IdeologyActive)
            {
                float width2 = Text.CalcSize(reflection.ideo.name).x + 22f + 15f;
                tmpStackElements.Add(new GenUI.AnonymousStackElement
                {
                    drawer = delegate (Rect r)
                    {
                        GUI.color = CharacterCardUtility.StackElementBackground;
                        GUI.DrawTexture(r, BaseContent.WhiteTex);
                        GUI.color = Color.white;
                        IdeoUIUtility.DrawIdeoPlate(r, reflection.ideo);
                    },
                    width = width2
                });
            }
            if (ModsConfig.IdeologyActive && reflection.favoriteColor != null)
            {
                tmpStackElements.Add(new GenUI.AnonymousStackElement
                {
                    drawer = delegate (Rect r)
                    {
                        /*string orIdeoColor = string.Empty;
                        if (reflection.ideo != null && !reflection.ideo.classicMode)
                        {
                            orIdeoColor = "OrIdeoColor".Translate(pawn.Named("PAWN"));
                        }*/
                        Widgets.DrawRectFast(r, reflection.favoriteColor.color);
                        GUI.color = FavColorBoxColor;
                        Widgets.DrawBox(r);
                        GUI.color = Color.white;
                        //TooltipHandler.TipRegion(r, () => "FavoriteColorTooltip".Translate(pawn.Named("PAWN"), pawn.story.favoriteColor.label.Named("COLOR"), 0.6f.ToStringPercent().Named("PERCENTAGE"), orIdeoColor.Named("ORIDEO")).Resolve(), 837472764);
                    },
                    width = 22f
                });
            }
            float height = GenUI.DrawElementStack(new Rect(0f, curY, width, 50f), 22f, tmpStackElements, delegate (Rect r, GenUI.AnonymousStackElement obj)
            {
                obj.drawer(r);
            }, (GenUI.AnonymousStackElement obj) => obj.width, 4f, 5f, allowOrderOptimization: false).height;
            curY += height;
            if (tmpStackElements.Any())
            {
                curY += 10f;
            }
            return curY;
        }

        private static void DoLeftSection(Rect rect, Rect leftRect, PawnReflection reflection)
        {
            Widgets.BeginGroup(leftRect);
            float num = 0f;
            int numSections = (reflection.abilities.Any() ? 5 : 4);
            float num2 = (float)Enum.GetValues(typeof(BackstorySlot)).Length * 22f;
            Rect rect2 = new Rect(0f, num, leftRect.width, num2);
            Text.Font = GameFont.Small;
            foreach (BackstorySlot value6 in Enum.GetValues(typeof(BackstorySlot)))
            {
                BackstoryDef backstory = (value6 == BackstorySlot.Adulthood) ? reflection.adulthood : reflection.childhood;
                if (backstory != null)
                {
                    Rect rect5 = new Rect(rect2.x, num, leftRect.width, 22f);
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(rect5, (value6 == BackstorySlot.Adulthood) ? "Adulthood".Translate() : "Childhood".Translate());
                    Text.Anchor = TextAnchor.UpperLeft;
                    string text = backstory.TitleCapFor(reflection.gender);
                    Rect rect6 = new Rect(rect5);
                    rect6.x += 90f;
                    rect6.width = Text.CalcSize(text).x + 10f;
                    Color color = GUI.color;
                    GUI.color = CharacterCardUtility.StackElementBackground;
                    GUI.DrawTexture(rect6, BaseContent.WhiteTex);
                    GUI.color = color;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(rect6, text.Truncate(rect6.width));
                    Text.Anchor = TextAnchor.UpperLeft;
                    if (Mouse.IsOver(rect6))
                    {
                        Widgets.DrawHighlight(rect6);
                    }
                    if (Mouse.IsOver(rect6))
                    {
                        TooltipHandler.TipRegion(rect6, (value6 == BackstorySlot.Adulthood) ? reflection.adulthoodTitle : reflection.childhoodTitle);
                    }
                    num += rect5.height + 4f;
                }
            }
            num = rect2.yMax;
            float stackHeight = 0f;
            num2 = 30f;
            if (reflection.traits == null || reflection.traits.Count == 0)
            {
                num2 += 22f;
                stackHeight = 22f;
            }
            else
            {
                Rect rect3 = GenUI.DrawElementStack(new Rect(0f, 0f, leftRect.width - 5f, leftRect.height), 22f, reflection.traits, delegate
                {
                }, (PawnlessTrait trait) => Text.CalcSize(trait.def.DataAtDegree(trait.degree).GetLabelCapFor(reflection.gender)).x + 10f, 4f, 5f, allowOrderOptimization: false);
                num2 += rect3.height;
                stackHeight = rect3.height;
            }

            Rect rect4 = new Rect(0f, num, leftRect.width, num2);
            Widgets.Label(new Rect(rect4.x, num, 200f, 30f), "Traits".Translate().AsTipTitle());
            num += 24f;
            if (reflection.traits == null || reflection.traits.Count == 0)
            {
                Color color = GUI.color;
                GUI.color = Color.gray;
                Rect rect5 = new Rect(rect4.x, num, leftRect.width, 24f);
                if (Mouse.IsOver(rect5))
                {
                    Widgets.DrawHighlight(rect5);
                }
                Widgets.Label(rect5, "None".Translate());
                num += rect5.height + 2f;
                TooltipHandler.TipRegionByKey(rect5, "None");
                GUI.color = color;
            }
            else
            {
                GenUI.DrawElementStack(new Rect(rect4.x, num, leftRect.width - 5f, stackHeight), 22f, reflection.traits, delegate (Rect r, PawnlessTrait trait)
                {
                    Color color2 = GUI.color;
                    GUI.color = CharacterCardUtility.StackElementBackground;
                    GUI.DrawTexture(r, BaseContent.WhiteTex);
                    GUI.color = color2;
                    if (Mouse.IsOver(r))
                    {
                        Widgets.DrawHighlight(r);
                    }
                    Widgets.Label(new Rect(r.x + 5f, r.y, r.width - 10f, r.height), trait.def.DataAtDegree(trait.degree).GetLabelCapFor(reflection.gender));
                    GUI.color = Color.white;
                    if (Mouse.IsOver(r))
                    {
                        PawnlessTrait trLocal = trait;
                        TooltipHandler.TipRegion(tip: new TipSignal(() => trLocal.tipString, (int)num * 37), rect: r);
                    }
                }, (PawnlessTrait trait) => Text.CalcSize(trait.def.DataAtDegree(trait.degree).GetLabelCapFor(reflection.gender)).x + 10f, 4f, 5f, allowOrderOptimization: false);
            }
            num = rect4.yMax;
            num2 = 30f;
            WorkTags disabledTags = reflection.DisabledWorkTags;
            List<WorkTags> disabledTagsList = WorkTagsFrom(disabledTags).ToList();
            bool allowWorkTagVerticalLayout = false;
            GenUI.StackElementWidthGetter<WorkTags> workTagWidthGetter = (WorkTags tag) => Text.CalcSize(tag.LabelTranslated().CapitalizeFirst()).x + 10f;
            if (disabledTags == WorkTags.None)
            {
                num2 += 22f;
            }
            else
            {
                Rect rect3 = GenUI.DrawElementStack(new Rect(0f, 0f, leftRect.width - 5f, leftRect.height), 22f, disabledTagsList, delegate
                {
                }, workTagWidthGetter, 4f, 5f, allowOrderOptimization: false);
                num2 += rect3.height;
                stackHeight = rect3.height;
                num2 += 12f;
                allowWorkTagVerticalLayout = GenUI.DrawElementStackVertical(new Rect(0f, 0f, rect.width, stackHeight), 22f, disabledTagsList, delegate
                {
                }, workTagWidthGetter).width <= leftRect.width;
            }
            Rect rect7 = new Rect(0f, num, leftRect.width, num2);
            Widgets.Label(new Rect(rect7.x, num, 200f, 24f), reflection.incapableOfTitle);
            num += 24f;
            if (disabledTags == WorkTags.None)
            {
                GUI.color = Color.gray;
                Rect rect5 = new Rect(rect7.x, num, leftRect.width, 24f);
                if (Mouse.IsOver(rect5))
                {
                    Widgets.DrawHighlight(rect5);
                }
                Widgets.Label(rect5, "None".Translate());
                TooltipHandler.TipRegionByKey(rect5, "None");
            }
            else
            {
                GenUI.StackElementDrawer<WorkTags> drawer = delegate (Rect r, WorkTags tag)
                {
                    Color color = GUI.color;
                    GUI.color = CharacterCardUtility.StackElementBackground;
                    GUI.DrawTexture(r, BaseContent.WhiteTex);
                    GUI.color = color;
                    GUI.color = Color.white;
                    if (Mouse.IsOver(r))
                    {
                        Widgets.DrawHighlight(r);
                    }
                    Widgets.Label(new Rect(r.x + 5f, r.y, r.width - 10f, r.height), tag.LabelTranslated().CapitalizeFirst());
                    if (Mouse.IsOver(r))
                    {
                        WorkTags tagLocal = tag;
                        TooltipHandler.TipRegion(tip: new TipSignal(() => GetWorkTypeDisabledCausedBy(reflection, tagLocal) + "\n" + GetWorkTypesDisabledByWorkTag(tagLocal), (int)num * 32), rect: r);
                    }
                };
                if (allowWorkTagVerticalLayout)
                {
                    GenUI.DrawElementStackVertical(new Rect(rect7.x, num, leftRect.width - 5f, leftRect.height / (float)numSections), 22f, disabledTagsList, drawer, workTagWidthGetter);
                }
                else
                {
                    GenUI.DrawElementStack(new Rect(rect7.x, num, leftRect.width - 5f, leftRect.height / (float)numSections), 22f, disabledTagsList, drawer, workTagWidthGetter, 5f);
                }
            }
            num = rect7.yMax;
            GUI.color = Color.white;
            /*if (abilities.Any())
            {
                num2 = 30f;
                Rect rect4 = GenUI.DrawElementStack(new Rect(0f, 0f, leftRect.width - 5f, leftRect.height), 32f, abilities, delegate
                {
                }, (Ability abil) => 32f);
                num2 += rect4.height;
                stackHeight = rect4.height;
                list.Add(new LeftRectSection
                {
                    rect = new Rect(0f, 0f, leftRect.width, num2),
                    drawer = delegate (Rect sectionRect)
                    {
                        float currentY = sectionRect.y;
                        Widgets.Label(new Rect(sectionRect.x, currentY, 200f, 24f), "Abilities".Translate(pawn).AsTipTitle());
                        currentY += 24f;
                        GenUI.DrawElementStack(new Rect(sectionRect.x, currentY, leftRect.width - 5f, stackHeight), 32f, abilities, delegate (Rect r, Ability abil)
                        {
                            GUI.DrawTexture(r, BaseContent.ClearTex);
                            if (Mouse.IsOver(r))
                            {
                                Widgets.DrawHighlight(r);
                            }
                            if (Widgets.ButtonImage(r, abil.def.uiIcon, doMouseoverSound: false))
                            {
                                Find.WindowStack.Add(new Dialog_InfoCard(abil.def));
                            }
                            if (Mouse.IsOver(r))
                            {
                                Ability abilCapture = abil;
                                TipSignal tip = new TipSignal(() => abilCapture.Tooltip + "\n\n" + "ClickToLearnMore".Translate().Colorize(ColoredText.SubtleGrayColor), (int)currentY * 37);
                                TooltipHandler.TipRegion(r, tip);
                            }
                        }, (Ability abil) => 32f);
                        GUI.color = Color.white;
                    }
                });
            }
            else
            {
                num2 += 12f;
            }
            if (flag)
            {
                Widgets.BeginScrollView(new Rect(0f, 0f, leftRect.width, leftRect.height), ref leftRectScrollPos, new Rect(0f, 0f, leftRect.width - 16f, num6));
            }
            num = 0f;
            for (int num10 = 0; num10 < list.Count; num10++)
            {
                LeftRectSection leftRectSection = list[num10];
                leftRectSection.drawer(new Rect(0f, num, leftRect.width - 5f, leftRectSection.rect.height));
                num += leftRectSection.calculatedSize;
            }
            if (flag)
            {
                Widgets.EndScrollView();
            }*/
            Widgets.EndGroup();
        }
        private static string GetWorkTypeDisabledCausedBy(PawnReflection reflection, WorkTags workTag)
        {
            List<object> workTypeDisableCauses = GetWorkTypeDisableCauses(reflection, workTag);
            StringBuilder stringBuilder = new StringBuilder();
            foreach (object item in workTypeDisableCauses)
            {
                if (item is BackstoryDef backstoryDef)
                {
                    stringBuilder.AppendLine("IncapableOfTooltipBackstory".Translate() + ": " + backstoryDef.TitleFor(reflection.gender).CapitalizeFirst());
                }
                else if (item is Trait trait)
                {
                    stringBuilder.AppendLine("IncapableOfTooltipTrait".Translate() + ": " + trait.LabelCap);
                }
            }
            return stringBuilder.ToString();
        }

        private static string GetWorkTypesDisabledByWorkTag(WorkTags workTag)
        {
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.AppendLine("IncapableOfTooltipWorkTypes".Translate().Colorize(ColoredText.TipSectionTitleColor));
            foreach (WorkTypeDef allDef in DefDatabase<WorkTypeDef>.AllDefs)
            {
                if ((allDef.workTags & workTag) > WorkTags.None)
                {
                    stringBuilder.Append("- ");
                    stringBuilder.AppendLine(allDef.pawnLabel);
                }
            }
            return stringBuilder.ToString();
        }

        private static List<object> GetWorkTypeDisableCauses(PawnReflection reflection, WorkTags workTag)
        {
            List<object> list = new List<object>();
            if (reflection.childhood != null && (reflection.childhood.workDisables & workTag) != WorkTags.None)
            {
                list.Add(reflection.childhood);
            }
            if (reflection.adulthood != null && (reflection.adulthood.workDisables & workTag) != WorkTags.None)
            {
                list.Add(reflection.adulthood);
            }
            if (reflection.traits != null)
            {
                for (int i = 0; i < reflection.traits.Count; i++)
                {
                    PawnlessTrait trait = reflection.traits[i];
                    if ((trait.def.disabledWorkTags & workTag) != WorkTags.None)
                    {
                        list.Add(trait);
                    }
                }
            }
            return list;
        }
        private static IEnumerable<WorkTags> WorkTagsFrom(WorkTags tags)
        {
            foreach (WorkTags allSelectedItem in tags.GetAllSelectedItems<WorkTags>())
            {
                if (allSelectedItem != WorkTags.None)
                {
                    yield return allSelectedItem;
                }
            }
        }
        private static float levelLabelWidth = 0;

        private static List<SkillDef> skillDefsInListOrderCached;

        public static void ResetSkills()
        {
            skillDefsInListOrderCached = DefDatabase<SkillDef>.AllDefs.OrderByDescending((SkillDef sd) => sd.listOrder).ToList();
        }

        public static void DrawSkillsOf(PawnReflection reflection, UnityEngine.Vector2 offset, SkillDrawMode mode, Rect container)
        {
            Text.Font = GameFont.Small;
            List<SkillDef> allDefsListForReading = DefDatabase<SkillDef>.AllDefsListForReading;
            for (int i = 0; i < allDefsListForReading.Count; i++)
            {
                float x = Text.CalcSize(allDefsListForReading[i].skillLabel.CapitalizeFirst()).x;
                if (x > levelLabelWidth)
                {
                    levelLabelWidth = x;
                }
            }
            for (int j = 0; j < skillDefsInListOrderCached.Count; j++)
            {
                SkillDef skillDef = skillDefsInListOrderCached[j];
                float y = (float)j * 27f + offset.y;
                DrawSkill(reflection.skills.FirstOrDefault(x => x.def == skillDef), new Rect(offset.x, y, 230f, 24f), reflection);
            }
        }

        private static UnityEngine.Texture2D SkillBarFillTex = SolidColorMaterials.NewSolidColorTexture(new Color(1f, 1f, 1f, 0.1f));

        private static readonly Color DisabledSkillColor = new Color(1f, 1f, 1f, 0.5f);

        public static void DrawSkill(PawnlessSkillRecord skill, Rect holdingRect, PawnReflection reflection, string tooltipPrefix = "")
        {
            if (Mouse.IsOver(holdingRect))
            {
                GUI.DrawTexture(holdingRect, TexUI.HighlightTex);
            }
            Widgets.BeginGroup(holdingRect);
            Text.Anchor = TextAnchor.MiddleLeft;
            Rect rect = new Rect(6f, 0f, levelLabelWidth + 6f, holdingRect.height);
            Widgets.Label(rect, skill.def.skillLabel.CapitalizeFirst());
            int level = skill.levelInt;
            Rect position = new Rect(rect.xMax, 0f, 24f, 24f);
            bool disabled = skill.def.IsDisabled(reflection.DisabledWorkTags, reflection.DisabledWorkTypes);
            if (!disabled)
            {
                if ((int)skill.passion > 0)
                {
                    UnityEngine.Texture2D image = ((skill.passion == Passion.Major) ? PassionMajorIcon : PassionMinorIcon);
                    GUI.DrawTexture(position, image);
                }
                Rect rect2 = new Rect(position.xMax, 0f, holdingRect.width - position.xMax, holdingRect.height);
                float fillPercent = Mathf.Max(0.01f, (float)level / 20f);
                UnityEngine.Texture2D fillTex = SkillBarFillTex;
                Widgets.FillableBar(rect2, fillPercent, fillTex, null, doBorder: false);
            }
            Rect rect3 = new Rect(position.xMax + 4f, 0f, 999f, holdingRect.height);
            rect3.yMin += 3f;
            string label;
            if (disabled)
            {
                GUI.color = DisabledSkillColor;
                label = "-";
            }
            else
            {
                label = level.ToStringCached();
            }
            GenUI.SetLabelAlign(TextAnchor.MiddleLeft);
            Widgets.Label(rect3, label);
            GenUI.ResetLabelAlign();
            GUI.color = Color.white;
            Widgets.EndGroup();
            if (Mouse.IsOver(holdingRect))
            {
                string text = GetSkillDescription(skill, disabled);
                if (tooltipPrefix != "")
                {
                    text = tooltipPrefix + "\n\n" + text;
                }
                TooltipHandler.TipRegion(holdingRect, new TipSignal(text, skill.def.GetHashCode() * 397945));
            }
        }

        private static string GetSkillDescription(PawnlessSkillRecord sk, bool disabled)
        {
            StringBuilder stringBuilder = new StringBuilder();
            TaggedString taggedString = sk.def.LabelCap.AsTipTitle();
            if (disabled)
            {
                taggedString += " (" + "DisabledLower".Translate() + ")";
            }
            stringBuilder.AppendLineTagged(taggedString);
            stringBuilder.AppendLineTagged(sk.def.description.Colorize(ColoredText.SubtleGrayColor)).AppendLine();
            stringBuilder.AppendLineTagged(("SkillLevel".Translate().CapitalizeFirst() + ": ").AsTipTitle() + sk.GetLevelForUI(disabled) + " - " + sk.LevelDescriptor(disabled));
            if (Current.ProgramState == ProgramState.Playing)
            {
                stringBuilder.AppendLine();
                string text = ((sk.levelInt == 20) ? "Experience".Translate() : "ProgressToNextLevel".Translate());
                if (disabled)
                {
                    stringBuilder.AppendLineTagged((text + ": ").AsTipTitle() + "0 / " + SkillRecord.XpRequiredToLevelUpFrom(0));
                }
                else
                {
                    stringBuilder.AppendLineTagged((text + ": ").AsTipTitle() + sk.xpSinceLastLevel.ToString("F0") + " / " + SkillRecord.XpRequiredToLevelUpFrom(sk.levelInt));
                }
            }
            return stringBuilder.ToString().TrimEndNewlines();
        }
    }
}
