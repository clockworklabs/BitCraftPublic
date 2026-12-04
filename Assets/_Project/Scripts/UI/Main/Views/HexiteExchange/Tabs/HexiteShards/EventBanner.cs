using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class EventBanner : RishElement<EventBannerProps>
        {
            protected override Element Render() => Div.Create(
                children: new Children
                {
                    ComplexContainer.Create(
                        borderDetails: 3,
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "p-5"
                            },
                            gap: 2,
                            children: new Children
                            {
                                H5.Create(className: "flex-grow-1", text: Props.name),
                                P.Create(text: Props.description, enableRichText: true)
                            })),
                    Props.badge.IsEmpty
                        ? Element.Null
                        : BadgeLabel.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "mt-n1"
                            },
                            label: Props.badge,
                            backgroundFill: true,
                            badge: new SmallBadgeProps
                            {
                                icon = BasicIcons.Tag,
                                color = SmallBadge.Color.Green
                            })
                });
        }

        [RishValueType]
        public struct EventBannerProps
        {
            public RishString name;
            public RishString description;
            public RishString badge;
        }
    }
}