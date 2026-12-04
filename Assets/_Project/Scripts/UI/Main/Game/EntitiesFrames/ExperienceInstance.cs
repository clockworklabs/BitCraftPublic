using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ExperienceInstance : RishElement<ExperienceInstanceProps>
    {
        protected override Element Render()
        {
            var skill = SkillDesc.Get(Props.skillId);

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Small,
                quantity: Props.quantity,
                rarity: Rarity.Common(),
                iconChar: skill.IconAssetName,
                buttonType: Props.buttonType);

            return ExperienceTooltip.Create(
                id: Props.skillId,
                content: frame,
                experienceAmount: Props.quantity,
                anchor: Props.tooltipAnchor);
        }
    }

    [RishValueType]
    public struct ExperienceInstanceProps
    {
        public int skillId;
        public int quantity;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;
    }
}