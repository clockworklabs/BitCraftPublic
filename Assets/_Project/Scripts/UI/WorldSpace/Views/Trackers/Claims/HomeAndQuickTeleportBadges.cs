using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class HomeAndQuickTeleportBadges : RishElement<HomeAndQuickTeleportBadgesProps>
        {
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "home-teleport-badges",
                    "position-absolute",
                    "left-50",
                    "translate-x"
                },
                children: HStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        Props.isLocalPlayerHome ? HexBadge.Create(type: HexBadge.Type.Home) : Element.Null,
                        Props.isLocalPlayerTeleport ? HexBadge.Create(type: HexBadge.Type.QuickTeleport) : Element.Null,
                    }));
        }

        [RishValueType]
        public struct HomeAndQuickTeleportBadgesProps
        {
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
        }
    }
}