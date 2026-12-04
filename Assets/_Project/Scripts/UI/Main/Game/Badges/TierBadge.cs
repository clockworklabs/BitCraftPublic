using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TierBadge : RishElement<TierBadgeProps>
    {
        protected override Element Render() => Props.tier.v <= 0
            ? Element.Null
            : Image.Create(
                spriteAddress: "UI/badge-tier-container",
                className: new ClassName
                {
                    "tier-badge-container",
                    Props.context == UIContext.HUD
                        ? "tint-white"
                        : new ClassName {
                            "themed",
                            "tint-azure"
                        }
                }, children: Image.Create(
                    spriteAddress: Props.tier.v switch
                    {
                        1 => "UI/badge-tier-number-1",
                        2 => "UI/badge-tier-number-2",
                        3 => "UI/badge-tier-number-3",
                        4 => "UI/badge-tier-number-4",
                        5 => "UI/badge-tier-number-5",
                        6 => "UI/badge-tier-number-6",
                        7 => "UI/badge-tier-number-7",
                        8 => "UI/badge-tier-number-8",
                        9 => "UI/badge-tier-number-9",
                        10 => "UI/badge-tier-number-10"
                    },
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.context == UIContext.HUD
                            ? "tint-azure"
                            : new ClassName {
                                "themed",
                                "tint-paper"
                            }
                    }));
    }

    [RishValueType]
    public struct TierBadgeProps
    {
        public UIContext context;
        public Tier tier;
    }
}