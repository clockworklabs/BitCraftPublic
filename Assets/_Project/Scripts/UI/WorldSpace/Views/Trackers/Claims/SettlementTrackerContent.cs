using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class SettlementTrackerContent : RishElement<SettlementTrackerContentProps>
        {
            protected override Element Render() => Div.Create(
                className: "settlement-tracker-holder",
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            Props.mini
                                ? new ClassName
                                {
                                    "settlement-mini-tracker",
                                    "translate-middle"
                                }
                                : "settlement-tracker",
                            "position-absolute",
                            "tint-indigo"
                        },
                        spriteAddress: Props.mini
                            ? "UI/map-marker-mini-settlement-container-stroke-outer"
                            : "UI/map-marker-settlement-container-stroke-outer",
                        children: new Children
                        {
                            Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "tint-white"
                                },
                                spriteAddress: Props.mini
                                    ? "UI/map-marker-mini-settlement-container-stroke-inner"
                                    : "UI/map-marker-settlement-container-stroke-inner",
                                children: Image.Create(
                                    className: new ClassName {
                                        "absolute-fill",
                                        Props.state switch
                                        {
                                            MapTrackerState.Normal => "tint-azure",
                                            MapTrackerState.Hovered => "tint-sea",
                                            MapTrackerState.Pressed => "tint-indigo"
                                        }
                                    },
                                    spriteAddress: Props.mini
                                        ? "UI/map-marker-mini-settlement-fill"
                                        : "UI/map-marker-settlement-fill",
                                    children: Image.Create(
                                        className: "absolute-fill",
                                        tintColor: Props.primaryColor,
                                        spriteAddress: Props.mini
                                            ? "UI/map-marker-mini-settlement-color-primary"
                                            : "UI/map-marker-settlement-color-primary",
                                        children: Image.Create(
                                            className: "absolute-fill",
                                            tintColor: Props.secondaryColor,
                                            spriteAddress: Props.mini
                                                ? "UI/map-marker-mini-settlement-color-secondary"
                                                : "UI/map-marker-settlement-color-secondary"))))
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
        public struct SettlementTrackerContentProps
        {
            public bool mini;
            public MapTrackerState state;
            public bool supplied;
            public Tier tier;
            public Color primaryColor;
            public Color secondaryColor;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
            public bool hasWaystone;
            public bool discovered;
        }
    }
}