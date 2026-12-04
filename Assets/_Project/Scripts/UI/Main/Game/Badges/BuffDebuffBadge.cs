using System;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class BuffDebuffBadge : RishElement<BuffDebuffBadgeProps>
    {
        public enum Color { Green, Red }

        protected override Element Render() => Image.Create(
            spriteAddress: "UI/shape-diamond",
            className: new ClassName
            {
                "buffdebuff-badge",
                "align-items-center",
                "justify-content-center",
                "text-white",
                Props.color switch
                {
                    Color.Green => "tint-green",
                    Color.Red => "tint-red"
                }
            },
            children: Icon.Create(size: 2, symbol: Props.icon));
    }

    [RishValueType]
    public struct BuffDebuffBadgeProps
    {
        public RishString icon;
        public BuffDebuffBadge.Color color;
    }
}