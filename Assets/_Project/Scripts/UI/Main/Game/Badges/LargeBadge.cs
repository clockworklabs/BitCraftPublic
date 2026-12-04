using System;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class LargeBadge : RishElement<LargeBadgeProps>
    {
        public enum Color { Green, Yellow }
        
        protected override Element Render() => Image.Create(
            spriteAddress: "UI/badge-large-fill",
            className: new ClassName
            {
                "large-badge",
                "align-items-center",
                "justify-content-center",
                "text-white",
                Props.color switch
                {
                    Color.Green => "tint-green",
                    Color.Yellow => "tint-yellow",
                    _ => throw new ArgumentException()
                }
            },
            children: new Children
            {
                Image.Create(
                    spriteAddress: "UI/badge-large-stroke",
                    className: new ClassName
                    {
                        "absolute-fill",
                        "tint-white--5"
                    }),
                Icon.Create(
                    size: 3,
                    symbol: Props.icon)
            });
    }

    [RishValueType]
    public struct LargeBadgeProps
    {
        public RishString icon;
        public LargeBadge.Color color;
    }
}
