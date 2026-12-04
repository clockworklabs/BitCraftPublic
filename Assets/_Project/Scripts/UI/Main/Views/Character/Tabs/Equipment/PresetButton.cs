using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab
    {
        public partial class PresetButton : RishElement<PresetButtonProps>
        {
            protected override Element Render() => InteractableOutlineContainer.Create(
                className: "equipment-preset-button",
                action: Sappy.DoAction,
                defaultVisualState: Props.isBeingInspected ? InteractableOutlineContainer.VisualState.Pressed : InteractableOutlineContainer.VisualState.Normal,
                content: Square.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "m-1",
                        "themed",
                        Props.isEquipped ? "tint-azure" : "tint-azure--0",
                        "align-items-center",
                        "justify-content-center"
                    },
                    radius: 1,
                    children: H4.Create(
                        className: new ClassName
                        {
                            "themed",
                            Props.isEquipped ? "text-paper" : "text-azure"
                        },
                        text: $"{Props.index + 1}")));

            [SapTarget]
            private void DoAction() => OnToggle(Props.index);
        }

        [RishValueType]
        public struct PresetButtonProps
        {
            public int index;
            public bool isEquipped;
            public bool isBeingInspected;

            public Action<int> onToggle;
        }
    }
}