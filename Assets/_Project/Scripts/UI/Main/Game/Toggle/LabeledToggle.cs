using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class LabeledToggle : RishElement<LabeledToggleProps>
    {
        protected override Element Render()
        {
            return HStack.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "align-items-center",
                },
                gap: 2,
                children: new Children
                {
                   BadgeLabel.Create(badge: Props.icon, label: Props.label),
                   FlexibleRTL.Create(className: "flex-grow-1"),
                   Toggle.Create(on: Props.toggleOn, action: Props.toggleAction)
                });
        }
    }

    [RishValueType]
    public struct LabeledToggleProps
    {
        public RishString label;
        public RishString icon;
        public bool toggleOn;

        [IgnoreComparison] public Action<bool> toggleAction;
    }
}