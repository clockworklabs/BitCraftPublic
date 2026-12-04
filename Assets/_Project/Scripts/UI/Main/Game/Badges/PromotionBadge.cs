using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PromotionBadge : RishElement<PromotionBadgeProps>
    {
        public enum Color { Green, Yellow }
        
        protected override Element Render() => Sprite.Create(
            attributes: Props.attributes + new ClassName
            {
                "promotion-badge",
                Props.color switch
                {
                    Color.Green => "tint-green",
                    Color.Yellow => "tint-yellow"
                }
            },
            address: "UI/badge-promotion-fill",
            children: Sprite.Create(
                attributes: new ClassName
                {
                    "absolute-fill",
                    Props.color switch
                    {
                        Color.Green => "tint-mint",
                        Color.Yellow => "tint-butter"
                    },
                    "align-items-center",
                    "text-white"
                },
                address: "UI/badge-promotion-rtl",
                children: new Children
                {
                    Icon.Create(
                        className: new ClassName 
                        {
                            "position-absolute",
                            "promotion-badge-icon"
                        },
                        size: 3,
                        symbol: Props.icon),
                    H4.Create(
                        className: new ClassName 
                        {
                            "position-absolute",
                            "promotion-badge-test"
                        },
                        text: Props.value)
                }));
    }

    [RishValueType]
    public struct PromotionBadgeProps
    {
        [Expand]
        public VisualAttributes attributes;
        
        public PromotionBadge.Color color;
        public RishString icon;
        public RishString value;
    }
}