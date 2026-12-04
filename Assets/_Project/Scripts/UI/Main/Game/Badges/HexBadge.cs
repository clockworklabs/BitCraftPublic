using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HexBadge : RishElement<HexBadgeProps>
    {
        public enum Type { Home, QuickTeleport }

        [RequiresManagedContext]
        public static Element Home => Create(type: Type.Home);
        [RequiresManagedContext]
        public static Element QuickTeleport => Create(type: Type.QuickTeleport);

        protected override Element Render()
        {
            string icon, fillColor, strokeColor;
            switch (Props.type)
            {
                case Type.Home:
                    icon = BasicIcons.House;
                    fillColor = "sand";
                    strokeColor = "butter";
                    break;
                case Type.QuickTeleport:
                    icon = BasicIcons.Teleport;
                    fillColor = "green";
                    strokeColor = "mint";
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            return Image.Create(
                className: new ClassName {
                    "hex-badge",
                    $"tint-{strokeColor}",
                },
                spriteAddress: "UI/badge-hex-outerstroke",
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "tint-white"
                        },
                        spriteAddress: "UI/badge-hex-innerstroke"),
                    Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            $"tint-{fillColor}"
                        },
                        spriteAddress: "UI/badge-hex-fill"),
                    Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "align-items-center",
                            "justify-content-center",
                        },
                        children: Icon.Create(
                            className: "text-white",
                            size: 1,
                            symbol: icon,
                            showOutline: true,
                            outlineClassName: $"text-{strokeColor}"))
                });
        }
    }

    [RishValueType]
    public struct HexBadgeProps
    {
        public HexBadge.Type type;
    }
}