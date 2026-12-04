using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class CapitalTrackerContent : RishElement<CapitalTrackerContentProps>
        {
            protected override Element Render() => Div.Create(
                className: "capitol-tracker-holder",
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            Props.mini
                                ? new ClassName
                                {
                                    "capitol-mini-tracker",
                                    "translate-middle"
                                }
                                : "capitol-tracker",
                            "position-absolute",
                            "tint-indigo"
                        },
                        spriteAddress: Props.mini
                            ? "UI/map-marker-mini-empire-container-stroke-outer"
                            : "UI/map-marker-empire-container-stroke-outer",
                        children: new Children
                        {
                            Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "tint-white"
                                },
                                spriteAddress: Props.mini
                                    ? "UI/map-marker-mini-empire-container-stroke-inner"
                                    : "UI/map-marker-empire-container-stroke-inner",
                                children: Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        Props.state switch
                                        {
                                            MapTrackerState.Normal => "tint-azure",
                                            MapTrackerState.Hovered => "tint-sea",
                                            MapTrackerState.Pressed => "tint-indigo"
                                        }
                                    },
                                    spriteAddress: Props.mini
                                        ? "UI/map-marker-mini-empire-fill"
                                        : "UI/map-marker-empire-fill",
                                    children: Image.Create(
                                        className: new ClassName { "absolute-fill", "tint-yellow" },
                                        spriteAddress: Props.mini
                                            ? "UI/map-marker-mini-empire-crown"
                                            : "UI/map-marker-empire-crown",
                                        children: Image.Create(
                                            className: "absolute-fill",
                                            tintColor: Props.primaryColor,
                                            spriteAddress: Props.mini
                                                ? "UI/map-marker-mini-empire-color-primary"
                                                : "UI/map-marker-empire-color-primary",
                                            children: Image.Create(
                                                className: "absolute-fill",
                                                tintColor: Props.secondaryColor,
                                                spriteAddress: Props.mini
                                                    ? "UI/map-marker-mini-empire-color-secondary"
                                                    : "UI/map-marker-empire-color-secondary")))))
                        }),
                    Props.mini
                        ? Element.Null
                        : new Children
                        {
                            Props.hasWaystone ? WaystoneBadge.Create(activated: Props.discovered) : Element.Null,
                            Props.isLocalPlayerHome || Props.isLocalPlayerTeleport
                                ? HomeAndQuickTeleportBadges.Create(isLocalPlayerHome: Props.isLocalPlayerHome, isLocalPlayerTeleport: Props.isLocalPlayerTeleport)
                                : Element.Null,
                            Icon.Create(
                                className: Props.supplied ? "text-white" : "text-sea",
                                size: 4,
                                symbol: Props.tier.GetIcon(),
                                showOutline: true,
                                outlineClassName: "text-indigo")
                        }
                });
        }

        [RishValueType]
        public struct CapitalTrackerContentProps
        {
            public bool mini;
            public MapTrackerState state;
            public bool supplied;
            public Color primaryColor;
            public Color secondaryColor;
            public Tier tier;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
            public bool hasWaystone;
            public bool discovered;
        }
    }
}