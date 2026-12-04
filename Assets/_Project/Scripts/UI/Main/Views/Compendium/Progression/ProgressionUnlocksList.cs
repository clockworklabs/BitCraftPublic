using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionUnlocksList : RishElement<ProgressionUnlocksListProps, ProgressionUnlocksListState>, IManualState, IPropsListener<ProgressionUnlocksListProps>
        {
            private Dictionary<int, float> Heights { get; } = new();

            void IManualState.Restart()
            {
                Heights.Clear();
            }

            void IPropsListener<ProgressionUnlocksListProps>.PropsDidChange(ProgressionUnlocksListProps? prev)
            {
                var reset = !prev.HasValue || prev.Value.id != Props.id;

                if (reset)
                {
                    SetScrollPosition(0);
                    SetupChildren();
                }

                SetupUnlockedHeight(prev?.level ?? 0, Props.level);

                SetAnimateOverlay(prev.HasValue);
            }

            void IPropsListener<ProgressionUnlocksListProps>.PropsWillChange() { }

            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "overflow-hidden"
                },
                children: new Children
                {
                    ProgressionUnlocksDisabled.Create(
                        offset: -State.scrollPosition,
                        totalHeight: State.totalHeight,
                        unlockedHeight: State.unlockedHeight,
                        animate: State.animateOverlay),
                    VScrollView.Create(
                        className: "flex-grow-1",
                        onPosition: SappyState.SetScrollPosition,
                        position: State.scrollPosition,
                        scrollBarOverlapsContent: true,
                        children: State.children),
                    ProgressionUnlocksBar.Create(
                        offset: -State.scrollPosition,
                        height: State.unlockedHeight,
                        animate: State.animateOverlay),
                });

            private void SetupChildren()
            {
                var allEquipments = SpacetimeService.conn.Db.EquipmentDesc.ShowInProgression.Filter(true).Where(desc =>
                {
                    var levelRequirement = desc.LevelRequirement;
                    return levelRequirement != null && levelRequirement.SkillId == Props.id && ItemDesc.TryGet(desc.ItemId, out var itemDesc) && itemDesc.CompendiumEntry;
                }).ToList();
                allEquipments.Sort((a, b) =>
                {
                    var aLevelRequirement = a.LevelRequirement.Level;
                    var bLevelRequirement = b.LevelRequirement.Level;
                    if (aLevelRequirement == bLevelRequirement)
                    {
                        var aName = I18N.Get(ItemDesc.Get(a.ItemId).Name);
                        var bName = I18N.Get(ItemDesc.Get(b.ItemId).Name);
                        return string.Compare(aName, bName, StringComparison.InvariantCultureIgnoreCase);
                    }

                    return aLevelRequirement.CompareTo(bLevelRequirement);
                });
                var allCraftingRecipes = SpacetimeService.conn.Db.CraftingRecipeDesc.ShowInProgression.Filter(true).Where(desc =>
                {
                    var craftedStack = desc.CraftedItemStacks.FirstOrDefault();
                    if (craftedStack == null) return false;
                    var levelRequirement = desc.LevelRequirements.FirstOrDefault();
                    if (levelRequirement == null || levelRequirement.SkillId != Props.id) return false;
                    return craftedStack.ItemType switch
                    {
                        ItemType.Item => ItemDesc.TryGet(craftedStack.ItemId, out var itemDesc) && itemDesc.CompendiumEntry,
                        ItemType.Cargo => true
                    };
                }).ToList();
                allCraftingRecipes.Sort((a, b) =>
                {
                    var aLevelRequirement = a.LevelRequirements[0].Level;
                    var bLevelRequirement = b.LevelRequirements[0].Level;
                    if (aLevelRequirement == bLevelRequirement)
                    {
                        var aStack = a.CraftedItemStacks[0];
                        var aName = I18N.Get(aStack.ItemType switch
                        {
                            ItemType.Item => ItemDesc.Get(aStack.ItemId).Name,
                            ItemType.Cargo => CargoDesc.Get(aStack.ItemId).Name,
                        });
                        var bStack = b.CraftedItemStacks[0];
                        var bName = I18N.Get(bStack.ItemType switch
                        {
                            ItemType.Item => ItemDesc.Get(bStack.ItemId).Name,
                            ItemType.Cargo => CargoDesc.Get(bStack.ItemId).Name,
                        });
                        return string.Compare(aName, bName, StringComparison.InvariantCultureIgnoreCase);
                    }

                    return aLevelRequirement.CompareTo(bLevelRequirement);
                });
                var allExtractionRecipes = SpacetimeService.conn.Db.ExtractionRecipeDesc.ShowInProgression.Filter(true).Where(desc =>
                {
                    var levelRequirement = desc.LevelRequirements.FirstOrDefault();
                    return levelRequirement != null && levelRequirement.SkillId == Props.id && ResourceDesc.TryGet(desc.ResourceId, out var resourceDesc) && resourceDesc.CompendiumEntry;
                }).ToList();
                allExtractionRecipes.Sort((a, b) =>
                {
                    var aLevelRequirement = a.LevelRequirements[0].Level;
                    var bLevelRequirement = b.LevelRequirements[0].Level;
                    if (aLevelRequirement == bLevelRequirement)
                    {
                        var aName = I18N.Get(ResourceDesc.Get(a.ResourceId).Name);
                        var bName = I18N.Get(ResourceDesc.Get(b.ResourceId).Name);
                        return string.Compare(aName, bName, StringComparison.InvariantCultureIgnoreCase);
                    }

                    return aLevelRequirement.CompareTo(bLevelRequirement);
                });
                var allAbilityUnlocks = SpacetimeService.conn.Db.AbilityUnlockDesc.ShowInProgression.Filter(true).Where(ShouldShow).ToList();
                allAbilityUnlocks.Sort((a, b) =>
                {
                    var aLevelRequirement = a.LevelRequirements[0].Level;
                    var bLevelRequirement = b.LevelRequirements[0].Level;
                    if (aLevelRequirement == bLevelRequirement)
                    {
                        return string.Compare(GetTargetName(a), GetTargetName(b), StringComparison.InvariantCultureIgnoreCase);
                    }

                    return aLevelRequirement.CompareTo(bLevelRequirement);
                });
                var allKnowledgeUnlocks = SpacetimeService.conn.Db.SkillLevelKnowledgeDesc.SkillId.Filter(Props.id).ToList();
                allKnowledgeUnlocks.Sort((a, b) =>
                {
                    if (a.Level == b.Level)
                    {
                        var aName = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(a.SecondaryKnowledgeId)?.Name ?? string.Empty;
                        var bName = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(b.SecondaryKnowledgeId)?.Name ?? string.Empty;
                        return string.Compare(aName, bName, StringComparison.InvariantCultureIgnoreCase);
                    }

                    return a.Level.CompareTo(b.Level);
                });

                using (ManagedContext.New())
                {
                    var skillDesc = SkillDesc.Get(Props.id);
                    var children = new Children();
                    for (int i = 1, n = skillDesc.MaxLevel; i <= n; i++)
                    {
                        var equipmentUnlocks = new RishList<int>();
                        foreach (var desc in allEquipments)
                        {
                            var levelRequirement = desc.LevelRequirement.Level;
                            if (levelRequirement < i) continue;
                            if (levelRequirement > i) break;
                            equipmentUnlocks.Add(desc.ItemId);
                        }

                        var craftingUnlocks = new RishList<int>();
                        foreach (var desc in allCraftingRecipes)
                        {
                            var levelRequirement = desc.LevelRequirements[0].Level;
                            if (levelRequirement < i) continue;
                            if (levelRequirement > i) break;
                            craftingUnlocks.Add(desc.Id);
                        }

                        var extractionUnlocks = new RishList<int>();
                        foreach (var desc in allExtractionRecipes)
                        {
                            var levelRequirement = desc.LevelRequirements[0].Level;
                            if (levelRequirement < i) continue;
                            if (levelRequirement > i) break;
                            extractionUnlocks.Add(desc.Id);
                        }

                        var abilityUnlocks = new RishList<int>();
                        foreach (var desc in allAbilityUnlocks)
                        {
                            var levelRequirement = desc.LevelRequirements[0].Level;
                            if (levelRequirement < i) continue;
                            if (levelRequirement > i) break;
                            abilityUnlocks.Add(desc.Id);
                        }

                        var knowledgeUnlocks = new RishList<int>();
                        foreach (var desc in allKnowledgeUnlocks)
                        {
                            if (desc.Level < i) continue;
                            if (desc.Level > i) break;
                            knowledgeUnlocks.Add(desc.SecondaryKnowledgeId);
                        }

                        if (equipmentUnlocks.Count > 0 || craftingUnlocks.Count > 0 || extractionUnlocks.Count > 0 || abilityUnlocks.Count > 0 || knowledgeUnlocks.Count > 0)
                        {
                            children.Add(ProgressionLevelItem.Create(
                                key: (ulong)i,
                                level: i,
                                equipmentUnlocks: equipmentUnlocks,
                                craftingUnlocks: craftingUnlocks,
                                extractionUnlocks: extractionUnlocks,
                                abilityUnlocks: abilityUnlocks,
                                knowledgeUnlocks: knowledgeUnlocks,
                                hasBackground: (children.Count + 1) % 2 == 0));
                        }
                    }
                    SetChildren(children);
                }
            }

            private void SetupUnlockedHeight(int prevLevel, int newLevel)
            {
                if (prevLevel == newLevel) return;

                float value;
                if (newLevel < prevLevel - newLevel)
                {
                    prevLevel = 0;
                    value = 0;
                }
                else
                {
                    value = State.unlockedHeight;
                }

                if (newLevel > prevLevel)
                {
                    for (var i = prevLevel + 1; i <= newLevel; i++)
                    {
                        value += GetHeight(i);
                    }
                }
                else
                {
                    for (var i = prevLevel; i > newLevel; i--)
                    {
                        value -= GetHeight(i);
                    }
                }

                SetUnlockedHeight(value);
            }

            internal void SetSize(int level, float size)
            {
                var delta = size - GetHeight(level);

                if (Mathf.Approximately(delta, 0)) return;

                Heights[level] = size;
                SetTotalHeight(State.totalHeight + delta);
                if (level <= Props.level)
                {
                    SetUnlockedHeight(State.unlockedHeight + delta);
                }

                SetAnimateOverlay(false);
            }

            private float GetHeight(int level) => Heights.GetValueOrDefault(level, 0);

            private bool ShouldShow(AbilityUnlockDesc abilityUnlockDesc)
            {
                var levelRequirement = abilityUnlockDesc.LevelRequirements.FirstOrDefault();
                if (levelRequirement == null || levelRequirement.SkillId != Props.id)
                {
                    return false;
                }

                if (abilityUnlockDesc.AbilityData is AbilityType.Prospecting ability && ProspectingDesc.TryGet(ability.Prospecting_, out var prospectingDesc))
                {
                    if (ResourceClumpDesc.TryGet(prospectingDesc.ResourceClumpId, out var resourceClumpDesc))
                    {
                        if (ResourceDesc.TryGet(resourceClumpDesc.ResourceId.FirstOrDefault(), out var resourceDesc))
                        {
                            return resourceDesc.CompendiumEntry;
                        }
                    }
                    else if (EnemyAiParamsDesc.TryGet(prospectingDesc.EnemyAiDescId, out _))
                    {
                        return true;
                    }
                }
                else if (abilityUnlockDesc.AbilityData is AbilityType.Custom custom && AbilityCustomDesc.TryGet(custom.Custom_, out var abilityCustomDesc))
                {
                    return true;
                }

                return false;
            }

            private static string GetTargetName(AbilityUnlockDesc abilityUnlockDesc)
            {
                if (abilityUnlockDesc.AbilityData is AbilityType.Prospecting ability && ProspectingDesc.TryGet(ability.Prospecting_, out var prospectingDesc))
                {
                    if (ResourceClumpDesc.TryGet(prospectingDesc.ResourceClumpId, out var resourceClumpDesc))
                    {
                        if (ResourceDesc.TryGet(resourceClumpDesc.ResourceId.FirstOrDefault(), out var resourceDesc))
                        {
                            return resourceDesc.Name;
                        }
                    }
                    else if (EnemyAiParamsDesc.TryGet(prospectingDesc.EnemyAiDescId, out var enemyAiParamsDesc))
                    {
                        if (EnemyDesc.TryGet(enemyAiParamsDesc.EnemyType, out var enemyDesc))
                        {
                            return enemyDesc.Name;
                        }
                    }
                }
                else if (abilityUnlockDesc.AbilityData is AbilityType.Custom custom && AbilityCustomDesc.TryGet(custom.Custom_, out var abilityCustomDesc))
                {
                    return abilityCustomDesc.AbilityName;
                }

                return string.Empty;
            }
        }

        [RishValueType]
        public struct ProgressionUnlocksListProps
        {
            public int id;
            public int level;
        }

        [RishValueType]
        public struct ProgressionUnlocksListState
        {
            public Children children;
            public float scrollPosition;
            public float totalHeight;
            public float unlockedHeight;
            public bool animateOverlay;
        }
    }
}