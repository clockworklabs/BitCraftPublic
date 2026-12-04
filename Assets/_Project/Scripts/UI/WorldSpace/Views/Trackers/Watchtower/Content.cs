using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WatchtowerTrackers
    {
        public partial class Content : RishElement<WatchtowerTrackerContentProps>
        {
            protected override Element Render()
            {
                ClassName className;
                string outerOutlineSpriteAddress;
                string innerOutlineSpriteAddress;
                string fillSpriteAddress;
                string primaryColorSpriteAddress;
                string secondaryColorSpriteAddress;
                string markSpriteAddress;
                if (Props.underSiege)
                {
                    if (Props.mini)
                    {
                        className = new ClassName
                        {
                            "watchtower-sieged-mini-tracker",
                            "translate-middle"
                        };
                        outerOutlineSpriteAddress = "UI/map-marker-mini-watchtower-sieged-container-stroke-outer";
                        innerOutlineSpriteAddress = "UI/map-marker-mini-watchtower-sieged-container-stroke-inner";
                        fillSpriteAddress = "UI/map-marker-mini-watchtower-sieged-fill";
                        primaryColorSpriteAddress = "UI/map-marker-mini-watchtower-sieged-color-primary";
                        secondaryColorSpriteAddress = "UI/map-marker-mini-watchtower-sieged-color-secondary";
                        markSpriteAddress = "UI/map-marker-mini-watchtower-sieged-marker";
                    }
                    else
                    {
                        className = "watchtower-sieged-tracker";
                        outerOutlineSpriteAddress = "UI/map-marker-watchtower-sieged-container-stroke-outer";
                        innerOutlineSpriteAddress = "UI/map-marker-watchtower-sieged-container-stroke-inner";
                        fillSpriteAddress = "UI/map-marker-watchtower-sieged-fill";
                        primaryColorSpriteAddress = "UI/map-marker-watchtower-sieged-color-primary";
                        secondaryColorSpriteAddress = "UI/map-marker-watchtower-sieged-color-secondary";
                        markSpriteAddress = "UI/map-marker-watchtower-sieged-marker";
                    }
                }
                else if (Props.markedForSiege)
                {
                    if (Props.mini)
                    {
                        className = new ClassName
                        {
                            "watchtower-marked-mini-tracker",
                            "translate-middle"
                        };
                        outerOutlineSpriteAddress = "UI/map-marker-mini-watchtower-marked-container-stroke-outer";
                        innerOutlineSpriteAddress = "UI/map-marker-mini-watchtower-marked-container-stroke-inner";
                        fillSpriteAddress = "UI/map-marker-mini-watchtower-marked-fill";
                        primaryColorSpriteAddress = "UI/map-marker-mini-watchtower-marked-color-primary";
                        secondaryColorSpriteAddress = "UI/map-marker-mini-watchtower-marked-color-secondary";
                        markSpriteAddress = "UI/map-marker-mini-watchtower-marked-marker";
                    }
                    else
                    {
                        className = "watchtower-marked-tracker";
                        outerOutlineSpriteAddress = "UI/map-marker-watchtower-marked-container-stroke-outer";
                        innerOutlineSpriteAddress = "UI/map-marker-watchtower-marked-container-stroke-inner";
                        fillSpriteAddress = "UI/map-marker-watchtower-marked-fill";
                        primaryColorSpriteAddress = "UI/map-marker-watchtower-marked-color-primary";
                        secondaryColorSpriteAddress = "UI/map-marker-watchtower-marked-color-secondary";
                        markSpriteAddress = "UI/map-marker-watchtower-marked-marker";
                    }
                }
                else
                {
                    if (Props.mini)
                    {
                        className = new ClassName
                        {
                            "watchtower-mini-tracker",
                            "translate-middle"
                        };
                        outerOutlineSpriteAddress = "UI/map-marker-mini-watchtower-container-stroke-outer";
                        innerOutlineSpriteAddress = "UI/map-marker-mini-watchtower-container-stroke-inner";
                        fillSpriteAddress = "UI/map-marker-mini-watchtower-fill";
                        primaryColorSpriteAddress = "UI/map-marker-mini-watchtower-color-primary";
                        secondaryColorSpriteAddress = "UI/map-marker-mini-watchtower-color-secondary";
                    }
                    else
                    {
                        className = "watchtower-tracker";
                        outerOutlineSpriteAddress = "UI/map-marker-watchtower-container-stroke-outer";
                        innerOutlineSpriteAddress = "UI/map-marker-watchtower-container-stroke-inner";
                        fillSpriteAddress = "UI/map-marker-watchtower-fill";
                        primaryColorSpriteAddress = "UI/map-marker-watchtower-color-primary";
                        secondaryColorSpriteAddress = "UI/map-marker-watchtower-color-secondary";
                    }

                    markSpriteAddress = null;
                }

                return Div.Create(
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                className,
                                "position-absolute",
                                "tint-indigo"
                            },
                            spriteAddress: outerOutlineSpriteAddress,
                            children: Image.Create(
                                className: new ClassName {
                                    "absolute-fill",
                                    "tint-white"
                                },
                                spriteAddress: innerOutlineSpriteAddress,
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
                                    spriteAddress: fillSpriteAddress,
                                    children: Image.Create(
                                        className: "absolute-fill",
                                        tintColor: Props.primaryColor,
                                        spriteAddress: primaryColorSpriteAddress,
                                        children: Image.Create(
                                            className: "absolute-fill",
                                            tintColor: Props.secondaryColor,
                                            spriteAddress: secondaryColorSpriteAddress,
                                            children:
                                                string.IsNullOrWhiteSpace(markSpriteAddress)
                                                    ? Element.Null
                                                    : Image.Create(
                                                        className: new ClassName
                                                        {
                                                            "absolute-fill",
                                                            "tint-red"
                                                        },
                                                        spriteAddress: markSpriteAddress)))))),
                        Props.mini
                            ? Element.Null
                            : Icon.Create(
                                className: "text-white",
                                size: 2,
                                symbol: BasicIcons.Watchtower,
                                showOutline: true,
                                outlineClassName: "text-indigo")
                    });
            }
        }

        [RishValueType]
        public struct WatchtowerTrackerContentProps
        {
            public bool mini;
            public MapTrackerState state;
            public ulong entityId;
            public ulong playerEmpireEntityId;
            public ulong empireEntityId;
            public Color primaryColor;
            public Color secondaryColor;
            public bool markedForSiege;
            public bool underSiege;
        }
    }
}