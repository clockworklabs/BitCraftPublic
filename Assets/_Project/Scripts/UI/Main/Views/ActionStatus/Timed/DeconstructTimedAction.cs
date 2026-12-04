using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class DeconstructTimedAction : RishElement<DeconstructTimedActionProps, DeconstructTimedActionState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TimedAction.Create(
                name: State.name,
                action: "Deconstructing",
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                startTimeMs: Props.startTimeMs,
                duration: Props.duration,
                toolType: State.toolType,
                hidePower: true,
                skillId: State.skillId);

            private void Setup()
            {
                string name, iconSpriteAddress;
                int toolType;
                Tier tier;
                int skillId;
                if (DeconstructionRecipeDesc.TryGet(Props.recipeId, out var deconstructionRecipe))
                {
                    toolType = deconstructionRecipe.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                    skillId = deconstructionRecipe.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;

                    if (BuildingDesc.TryGet(deconstructionRecipe.ConsumedBuilding, out var building))
                    {
                        name = building.Name;
                        iconSpriteAddress = building.IconAssetName;
                        tier = building.Level;

                        SetName(name);
                        SetIconSpriteAddress(iconSpriteAddress);
                        SetTier(tier);
                        SetToolType(toolType);
                        SetSkillId(skillId);

                    }
                }
            }
        }

        [RishValueType]
        public struct DeconstructTimedActionProps
        {
            public int recipeId;
            public long startTimeMs;
            public float duration;
        }

        [RishValueType]
        public struct DeconstructTimedActionState
        {
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
        }
    }
}
