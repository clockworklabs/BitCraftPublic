using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlayerTrackers
    {
        public partial class LocalPlayerDetailedContent : RishElement<LocalPlayerDetailedContentProps>
        {
            protected override Element Render() => Div.Create(
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            "local-player-detailed",
                            "position-absolute",
                            "justify-content-center",
                            "align-items-center",
                            "tint-indigo"
                        },
                        style: new Style
                        {
                            rotate = -Props.rotation
                        },
                        spriteAddress: "UI/map-marker-player-container-stroke-outer",
                        children: Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "tint-white"
                            },
                            spriteAddress: "UI/map-marker-player-container-stroke-inner",
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "tint-azure"
                                },
                                spriteAddress: "UI/map-marker-player-container-fill"))),
                    Icon.Create(
                        className: "text-white",
                        size: 2,
                        symbol: BasicIcons.Player,
                        showOutline: true,
                        outlineClassName: "text-indigo")
                });
        }

        [RishValueType]
        public struct LocalPlayerDetailedContentProps
        {
            public float rotation;
        }
    }
}