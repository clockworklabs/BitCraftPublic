using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class BuildProgressiveAction : RishElement<BuildProgressiveActionProps, BuildProgressiveActionState>, IMountingListener, IPropsListener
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
                    action: State.isResource ? "Planting" : "Constructing",
                    progress: State.progress,
                    total: State.total,
                    toolType: State.toolType,
                    skillId: State.skillId,
                    duration: Props.duration,
                    estimatedTimeLeft: State.estimatedTimeLeft,
                    targetEntityId: Props.targetEntityId)
                : Element.Null;

            private void Setup()
            {
                string name, iconSpriteAddress;
                int toolType, total;
                bool isResource;
                int skillId;
                Tier tier;
                float estimatedTimeLeft;
                if (ConstructionRecipeDesc.TryGet(Props.recipeId, out var constructionRecipe))
                {
                    toolType = constructionRecipe.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                    skillId = constructionRecipe.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;
                    total = constructionRecipe.ActionsRequired;
                    isResource = false;

                    if (BuildingDesc.TryGet(constructionRecipe.BuildingDescriptionId, out var building))
                    {
                        name = building.Name;
                        iconSpriteAddress = building.IconAssetName;
                        tier = building.Level;
                    }
                    else
                    {
                        throw new UnityException("Building not found");
                    }
                    estimatedTimeLeft = ProgressiveActionState.EstimatedTime(constructionRecipe, State.progress);
                }
                else if (ResourcePlacementRecipeDesc.TryGet(Props.recipeId, out var resourcePlacementRecipeDesc))
                {
                    toolType = resourcePlacementRecipeDesc.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                    skillId = resourcePlacementRecipeDesc.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;
                    total = resourcePlacementRecipeDesc.ActionsRequired;
                    isResource = true;

                    if (ResourceDesc.TryGet(resourcePlacementRecipeDesc.ResourceDescriptionId, out var resourceDesc))
                    {
                        name = resourceDesc.Name;
                        iconSpriteAddress = resourceDesc.IconAssetName;
                        tier = resourceDesc.Tier;
                    }
                    else
                    {
                        throw new UnityException("Resource not found");
                    }
                    estimatedTimeLeft = ProgressiveActionState.EstimatedTime(resourcePlacementRecipeDesc, State.progress);
                }
                else
                {
                    throw new UnityException("Recipe not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetToolType(toolType);
                SetSkillId(skillId);
                SetTotal(total);
                SetIsResource(isResource);
                SetEstimatedTimeLeft(estimatedTimeLeft);
            }

            private void OnProjectSiteUpdate(EventContext ctx, ProjectSiteState oldValue, ProjectSiteState newValue)
            {
                if (newValue.EntityId != Props.targetEntityId) return;

                Setup(newValue);
            }

            private void Setup(ProjectSiteState state)
            {
                SetProgress(state?.Progress ?? 0);
                if (ConstructionRecipeDesc.TryGet(Props.recipeId, out var constructionRecipe))
                {
                    var estimatedTimeLeft = ProgressiveActionState.EstimatedTime(constructionRecipe, State.progress);
                    SetEstimatedTimeLeft(estimatedTimeLeft);
                }
                else if (ResourcePlacementRecipeDesc.TryGet(Props.recipeId, out var resourcePlacementRecipeDesc))
                {
                    var estimatedTimeLeft = ProgressiveActionState.EstimatedTime(resourcePlacementRecipeDesc, State.progress);
                    SetEstimatedTimeLeft(estimatedTimeLeft);
                }
            }
        }

        [RishValueType]
        public struct BuildProgressiveActionProps
        {
            public ulong targetEntityId;
            public int recipeId;
            public float duration;
        }

        [RishValueType]
        public struct BuildProgressiveActionState
        {
            public float estimatedTimeLeft;
            public int progress;
            public int total;
            public bool isResource;

            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
        }
    }
}