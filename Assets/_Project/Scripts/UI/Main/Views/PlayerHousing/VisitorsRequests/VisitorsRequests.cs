using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class VisitorRequests : RishElement<VisitorRequestsProps>
        {
            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(action: GoBack, icon: BasicIcons.ChevronLeft),
                            H4.Create(className: "flex-grow-1", text: "Visitor Requests"),
                            Info.Create(
                                side: Info.TooltipSide.Right,
                                tooltipContent: VStack.Create(
                                    gap: 3,
                                    children: new Children
                                    {
                                        H6.Create(text: "Visitor"),
                                        P.Create(text: "Has the ability to visit the house.")
                                    }))
                        }),
                    VisitorRequestsList.Create()
                });

            private void GoBack() => Props.onNavigation?.Invoke(NavigationRoute.Home);
        }

        [RishValueType]
        public struct VisitorRequestsProps
        {
            [IgnoreComparison]
            public Action<NavigationRoute> onNavigation;
        }
    }
}