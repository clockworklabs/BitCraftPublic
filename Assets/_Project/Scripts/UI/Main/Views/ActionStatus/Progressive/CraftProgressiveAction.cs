using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class CraftProgressiveAction : RishElement<CraftProgressiveActionProps, CraftProgressiveActionState>, IMountingListener, IPropsListener<CraftProgressiveActionProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += ProgressiveActionState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= ProgressiveActionState_OnUpdate;
            }

            void IPropsListener<CraftProgressiveActionProps>.PropsDidChange(CraftProgressiveActionProps? prev)
            {
                if (prev.HasValue && prev.Value.targetEntityId == Props.targetEntityId && prev.Value.recipeId == Props.recipeId) return;

                Setup(SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.targetEntityId).FirstOrDefault(x => x.OwnerEntityId == Player.LocalEntityId && x.RecipeId == Props.recipeId));
            }
            void IPropsListener<CraftProgressiveActionProps>.PropsWillChange() { }

            protected override Element Render() => State.progress > 0
                ? ProgressiveAction.Create(
                    iconSpriteAddress: State.iconSpriteAddress,
                    iconSize: State.iconSize,
                    tier: State.tier,
                    name: State.name,
                    action: "Crafting",
                    progress: State.progress,
                    estimatedTimeLeft: State.estimatedTimeLeft,
                    total: State.total,
                    toolType: State.toolType,
                    skillId: State.skillId,
                    duration: Props.duration)
                : Element.Null;

            private void Setup(ProgressiveActionState state)
            {
                if (state == null)
                {
                    SetProgress(0);
                    SetTotal(0);
                    SetEstimatedTimeLeft(0);
                    return;
                }

                string name, iconSpriteAddress;
                int toolType;
                int skillId;
                Tier tier;
                IconSize iconSize;
                if (CraftingRecipeDesc.TryGet(Props.recipeId, out var craftingRecipe))
                {
                    toolType = craftingRecipe.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                    skillId = craftingRecipe.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;

                    var stack = craftingRecipe.CraftedItemStack;
                    switch (stack.ItemType)
                    {
                        case ItemType.Item:
                            if (ItemDesc.TryGet(stack.ItemId, out var item))
                            {
                                name = item.Name;
                                iconSpriteAddress = item.GetSpriteAddress();
                                iconSize = IconSize.Slim;
                                tier = item.Tier;
                            }
                            else
                            {
                                throw new UnityException("Item not found");
                            }
                            break;
                        case ItemType.Cargo:
                            if (CargoDesc.TryGet(stack.ItemId, out var cargo))
                            {
                                name = cargo.Name;
                                iconSpriteAddress = cargo.IconAssetName;
                                iconSize = IconSize.Wide;
                                tier = cargo.Tier;
                            }
                            else
                            {
                                throw new UnityException("Cargo not found");
                            }
                            break;
                        default: throw new ArgumentOutOfRangeException();
                    }
                    SetProgress(state.Progress);
                    SetTotal(craftingRecipe.ActionsRequired * state.CraftCount);
                    SetEstimatedTimeLeft(ProgressiveActionState.EstimatedTime(craftingRecipe, state.CraftCount, state.Progress));
                }
                else
                {
                    throw new UnityException("Crafting Recipe not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetIconSize(iconSize);
                SetTier(tier);
                SetToolType(toolType);
                SetSkillId(skillId);
            }

            private void ProgressiveActionState_OnUpdate(EventContext ctx, ProgressiveActionState oldRow, ProgressiveActionState newRow)
            {
                if (newRow.BuildingEntityId != Props.targetEntityId || !SpacetimeService.IsTriggeredByMyIdentity(ctx) || newRow.RecipeId != Props.recipeId) return;

                Setup(newRow);
            }
        }

        [RishValueType]
        public struct CraftProgressiveActionProps
        {
            public ulong targetEntityId;
            public int recipeId;
            public float duration;
        }

        [RishValueType]
        public struct CraftProgressiveActionState
        {
            public int progress;
            public int total;

            public RishString name;
            public Tier tier;
            public IconSize iconSize;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
            public float estimatedTimeLeft;
        }
    }
}