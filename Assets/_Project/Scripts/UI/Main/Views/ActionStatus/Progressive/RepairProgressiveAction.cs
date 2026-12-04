using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class RepairProgressiveAction : RishElement<RepairProgressiveActionProps, RepairProgressiveActionState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate += OnProjectSiteUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate -= OnProjectSiteUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.progress > 0
                ? ProgressiveAction.Create(
                    iconSpriteAddress: State.iconSpriteAddress,
                    iconSize: IconSize.Square,
                    tier: State.tier,
                    name: State.name,
                    action: "Reparing",
                    progress: State.progress,
                    total: State.total,
                    toolType: State.toolType,
                    skillId: State.skillId,
                    duration: Props.duration)
                : Element.Null;

            private void Setup()
            {
                string name, iconSpriteAddress;
                int toolType, total;
                int skillId;
                Tier tier;

                if (BuildingState.TryGet(Props.targetEntityId, out var buildingState) &&
                    BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var building))
                {
                    name = building.Name;
                    iconSpriteAddress = building.IconAssetName;
                    tier = building.Level;
                    total = building.MaxHealth;

                    // This is just to get the construction tool and skill in a more dynamic way
                    if (ConstructionRecipeDesc.TryGetByBuildingId(buildingState.BuildingDescriptionId, out var constructionRecipe))
                    {
                        toolType = constructionRecipe.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                        skillId = constructionRecipe.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;
                    }
                    else
                    {
                        throw new ArgumentException("Construction Recipe not found");
                    }
                }
                else
                {
                    throw new ArgumentException("Building not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetToolType(toolType);
                SetSkillId(skillId);
                SetTotal(total);
            }

            private void OnProjectSiteUpdate(EventContext ctx, ProjectSiteState oldValue, ProjectSiteState newValue)
            {
                if (newValue.EntityId != Props.targetEntityId) return;

                Setup(newValue);
            }

            private void Setup(ProjectSiteState state) => SetProgress(state?.Progress ?? 0);
        }

        [RishValueType]
        public struct RepairProgressiveActionProps
        {
            public ulong targetEntityId;
            public int recipeId;
            public float duration;
        }

        [RishValueType]
        public struct RepairProgressiveActionState
        {
            public int progress;
            public int total;

            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
        }
    }
}