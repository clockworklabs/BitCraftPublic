using System;
using RishUI;
using UnityEngine.UIElements;
using Image = Roots.Image;


namespace BitCraft.UI.Randy
{
    public partial class LargeButton
    {
        public enum State { Normal, Hovered, Pressed, Disabled }

        private partial class Content : RishElement<ContentProps>
        {
            protected override Element Render()
            {
                var content = ButtonLabel.Create(
                    icon: Props.icon,
                    label: Props.label,
                    ellipsisPosition: Props.ellipsisPosition);
                if (Props.hexCoins.HasValue)
                {
                    content = HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            content,
                            HexcoinLabel.Create(value: Props.hexCoins.Value, labelHierarchy: HexcoinLabel.LabelHierarchy.H5)
                        });
                }

                var isPrimary = Props.type == Type.Primary;

                return Image.Create(
                    attributes: Props.attributes + new ClassName
                    {
                        "btn-large",
                        "text-middle-center",
                        "align-items-center",
                        "justify-content-center",
                        "themed",
                        "pointer-detection",
                        Props.state switch
                        {
                            State.Normal => new ClassName
                            {
                                "tint-azure",
                                isPrimary
                                    ? "text-paper"
                                    : "text-azure"
                            },
                            State.Hovered => new ClassName
                            {
                                "tint-sea",
                                isPrimary
                                    ? "text-sand"
                                    : "text-sea"
                            },
                            State.Pressed => new ClassName
                            {
                                "tint-indigo",
                                isPrimary
                                    ? "text-sand"
                                    : "text-indigo"
                            },
                            State.Disabled => new ClassName
                            {
                                "tint-wine--2",
                                "dm-tint-jasmine--1",
                                "text-azure"
                            }
                        }
                    },
                    spriteAddress: isPrimary
                        ? "UI/button-primary"
                        : "UI/button-secondary",
                    children: content);
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public VisualAttributes attributes;

            public Type type;
            public State state;

            public RishString icon;
            public RishString label;
            public TextOverflowPosition? ellipsisPosition;
            public int? hexCoins;
        }
    }
}