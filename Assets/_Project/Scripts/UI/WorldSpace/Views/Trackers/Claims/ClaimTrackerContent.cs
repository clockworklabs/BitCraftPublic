using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class ClaimTrackerContent : RishElement<ClaimTrackerContentProps>
        {
            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    Props.mini
                        ? "claim-mini-tracker"
                        : "claim-tracker",
                    "tint-indigo"
                },
                spriteAddress: Props.mini
                    ? "UI/map-marker-mini-claim-container-stroke-outer"
                    : "UI/map-marker-claim-container-stroke-outer",
                children: new Children
                {
                    Image.Create(
                        className: new ClassName {
                            "absolute-fill",
                            "tint-white"
                        },
                        spriteAddress: Props.mini
                            ? "UI/map-marker-mini-claim-container-stroke-inner"
                            : "UI/map-marker-claim-container-stroke-inner",
                        children: Image.Create(
                            className: new ClassName {
                                "absolute-fill",
                                Props.state switch
                                {
                                    MapTrackerState.Normal => "tint-azure",
                                    MapTrackerState.Hovered => "tint-sea",
                                    MapTrackerState.Pressed => "tint-indigo"
                                },
                                "align-items-center",
                                "justify-content-center"
                            },
                            spriteAddress: Props.mini
                                ? "UI/map-marker-mini-claim-fill"
                                : "UI/map-marker-claim-fill",
                            children: Props.mini
                                ? Element.Null
                                : new Children
                                {
                                    Props.hasWaystone ? WaystoneBadge.Create(activated: Props.discovered) : Element.Null,
                                    Props.isLocalPlayerHome || Props.isLocalPlayerTeleport
                                        ? HomeAndQuickTeleportBadges.Create(isLocalPlayerHome: Props.isLocalPlayerHome, isLocalPlayerTeleport: Props.isLocalPlayerTeleport)
                                        : Element.Null,
                                    Icon.Create(
                                        className: Props.supplied ? "text-white" : "text-sea",
                                        size: Props.tier.HasValue && Props.tier.Value > 0 ? 4 : 3,
                                        symbol: Props.tier.HasValue
                                            ? Props.tier.Value.GetIcon()
                                            : BasicIcons.RuinedClaim,
                                        outlineClassName: "text-indigo",
                                        showOutline: true)
                                }))
                });
        }

        [RishValueType]
        public struct ClaimTrackerContentProps
        {
            public bool mini;
            public MapTrackerState state;
            public bool supplied;
            public Tier? tier;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
            public bool hasWaystone;
            public bool discovered;
        }
    }
}