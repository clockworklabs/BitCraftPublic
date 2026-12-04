using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class Reward : RishElement<RewardProps>
        {
            protected override Element Render() => Square.Create(
                className: "tint-sand--25",
                radius: 2,
                children: HStack.Create(
                    className: new ClassName
                    {
                        "px-2",
                        "py-h1",
                        "align-items-center"
                    },
                    gap: 1,
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                "task-reward-icon",
                                "justify-content-center",
                                "align-items-center"
                            },
                            spriteAddress: Props.spriteAddress,
                            scaleMode: ScaleMode.ScaleToFit,
                            children: Icon.Create(size: 3, symbol: Props.icon)),
                        H6.Create(text: $"{Props.amount}")
                    }));
        }

        [RishValueType]
        public struct RewardProps
        {
            public RishString icon;
            public RishString spriteAddress;
            public int amount;
        }
    }
}