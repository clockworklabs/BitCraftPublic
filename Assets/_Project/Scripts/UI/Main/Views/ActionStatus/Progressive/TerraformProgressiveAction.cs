using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class TerraformProgressiveAction : RishElement<TerraformProgressiveActionProps, TerraformProgressiveActionState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TerraformProgressState.OnUpdate += OnTerraformProgressUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TerraformProgressState.OnUpdate -= OnTerraformProgressUpdate;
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
                    action: "Terraforming",
                    progress: State.progress,
                    total: State.total,
                    toolType: State.toolType,
                    skillId: (int)SkillType.Construction,
                    duration: Props.duration,
                    targetEntityId: Props.targetEntityId)
                : Element.Null;

            private void Setup()
            {
                string name, iconSpriteAddress;
                int toolType, total;
                Tier tier;
                if (TerraformRecipeDesc.TryGetRecipeByDistance((short)Props.recipeId, out var terraformRecipe))
                {
                    toolType = terraformRecipe.ToolRequirement?.ToolType ?? 0;
                    total = terraformRecipe.ActionsCount;

                    if (BuildingState.TryGet(Props.targetEntityId, out var buildingState) && BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var building))
                    {
                        name = building.Name;
                        iconSpriteAddress = building.IconAssetName;
                        tier = building.Level;
                    }
                    else
                    {
                        throw new UnityException("Building not found");
                    }

                }
                else
                {
                    throw new UnityException("Construction Recipe not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetToolType(toolType);
                SetTotal(total);

                Setup(TerraformProgressState.Get(Props.targetEntityId));
            }

            private void OnTerraformProgressUpdate(EventContext ctx, TerraformProgressState oldValue, TerraformProgressState newValue)
            {
                if (newValue.EntityId != Props.targetEntityId) return;

                Setup(newValue);
            }

            private void Setup(TerraformProgressState state) => SetProgress(state?.Progress ?? 0);
        }

        [RishValueType]
        public struct TerraformProgressiveActionProps
        {
            public ulong targetEntityId;
            public int recipeId;
            public float duration;
        }

        [RishValueType]
        public struct TerraformProgressiveActionState
        {
            public int progress;
            public int total;

            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
        }
    }
}
