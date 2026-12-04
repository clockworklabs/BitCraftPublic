using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionUnlockAction : RishElement<ProgressionUnlockActionProps, ProgressionUnlockActionState>, IPropsListener
        {
            public enum ActionType { Equip, Craft, Extract, Ability, Knowledge }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.content;

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    string verb;
                    Element entity;
                    switch (Props.actionType)
                    {
                        case ActionType.Craft:
                            if (CraftingRecipeDesc.TryGet(Props.id, out var craftingRecipeDesc))
                            {
                                verb = "Craft";
                                var stack = craftingRecipeDesc.CraftedItemStacks.FirstOrDefault();
                                if (stack == null)
                                {
                                    ResetState();
                                    return;
                                }
                                entity = stack.ItemType switch
                                {
                                    ItemType.Item => InlineItem.Create(id: stack.ItemId),
                                    ItemType.Cargo => InlineCargo.Create(id: stack.ItemId),
                                };
                            }
                            else
                            {
                                ResetState();
                                return;
                            }

                            break;
                        case ActionType.Equip:
                            if (ItemDesc.TryGet(Props.id, out _))
                            {
                                verb = "Equip";
                                entity = InlineItem.Create(id: Props.id);
                            }
                            else
                            {
                                ResetState();
                                return;
                            }

                            break;
                        case ActionType.Extract:
                            if (ExtractionRecipeDesc.TryGet(Props.id, out var extractionRecipeDesc))
                            {
                                verb = extractionRecipeDesc.VerbPhrase;
                                entity = InlineResource.Create(id: extractionRecipeDesc.ResourceId);
                            }
                            else
                            {
                                ResetState();
                                return;
                            }

                            break;
                        case ActionType.Ability:
                            if (AbilityUnlockDesc.TryGet(Props.id, out var abilityUnlockDesc) && abilityUnlockDesc.AbilityData is AbilityType.Prospecting ability && ProspectingDesc.TryGet(ability.Prospecting_, out var prospectingDesc))
                            {
                                if (ResourceClumpDesc.TryGet(prospectingDesc.ResourceClumpId, out var resourceClumpDesc))
                                {
                                    if (ResourceDesc.TryGet(resourceClumpDesc.ResourceId.FirstOrDefault(), out var resourceDesc))
                                    {
                                        verb = "Prospect for";
                                        entity = InlineResource.Create(id: resourceDesc.Id);
                                        break;
                                    }
                                }
                                else if (EnemyAiParamsDesc.TryGet(prospectingDesc.EnemyAiDescId, out var enemyAiParamsDesc))
                                {
                                    verb = "Prospect for";
                                    entity = InlineEnemy.Create(type: enemyAiParamsDesc.EnemyType);
                                    break;
                                }
                            }
                            else if (abilityUnlockDesc.AbilityData is AbilityType.Custom custom && AbilityCustomDesc.TryGet(custom.Custom_, out var abilityCustomDesc))
                            {
                                verb = "Use";
                                entity = InlineAbilityCustom.Create(id: abilityCustomDesc.Id);
                                break;
                            }

                            ResetState();
                            return;
                        case ActionType.Knowledge:
                            var knowledgeStatModifierDesc = SpacetimeService.conn.Db.KnowledgeStatModifierDesc.SecondaryKnowledgeId.Find(Props.id);
                            if (knowledgeStatModifierDesc != null && knowledgeStatModifierDesc.Stats.Count > 0)
                            {
                                var statRows = new Children();
                                foreach (var stat in knowledgeStatModifierDesc.Stats)
                                {
                                    var displayStat = EntityStat.FromCsvStatEntry(stat);
                                    if (displayStat.IsEmpty) continue;

                                    statRows.Add(HStack.Create(
                                        gap: 2,
                                        children: new Children
                                        {
                                            P.Create(text: "Permanently Gain"),
                                            P.Create(text: displayStat.name),
                                            P.Create(text: displayStat.value, enableRichText: true)
                                        }));
                                }

                                if (statRows.Count > 0)
                                {
                                    SetContent(VStack.Create(gap: 2, children: statRows));
                                    return;
                                }
                            }

                            var secondaryKnowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(Props.id);
                            if (secondaryKnowledgeDesc != null)
                            {
                                if (KnowledgeScrollDesc.TryGetBySecondaryKnowledge(Props.id, out var knowledgeScrollDesc))
                                {
                                    verb = "Learn";
                                    entity = InlineKnowledgeScroll.Create(id: knowledgeScrollDesc.ItemId);
                                    break;
                                }

                                verb = "Learn";
                                entity = P.Create(text: secondaryKnowledgeDesc.Name);
                                break;
                            }

                            ResetState();
                            return;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }

                    SetContent(HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            P.Create(text: verb),
                            entity
                        }));
                }
            }
        }

        [RishValueType]
        public struct ProgressionUnlockActionProps
        {
            public int id;
            public ProgressionUnlockAction.ActionType actionType;
        }

        [RishValueType]
        public struct ProgressionUnlockActionState
        {
            public Element content;
        }
    }
}