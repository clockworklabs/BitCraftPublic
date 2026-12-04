using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CircleBadge : RishElement<CircleBadgeProps>
    {
        public enum Type { WaystoneActivated, WaystoneUnactivated }

        [RequiresManagedContext]
        public static Element WaystoneActivated => Create(type: Type.WaystoneActivated);
        [RequiresManagedContext]
        public static Element WaystoneUnactivated => Create(type: Type.WaystoneUnactivated);

        protected override Element Render()
        {
            string icon, fillColor, iconStrokeColor, outerStrokeColor;
            switch (Props.type)
            {
                case Type.WaystoneActivated:
                    icon = BasicIcons.Teleport;
                    fillColor = "yellow";
                    iconStrokeColor = "mud";
                    outerStrokeColor = "mud";
                    break;
                case Type.WaystoneUnactivated:
                    icon = BasicIcons.Teleport;
                    fillColor = "silver";
                    iconStrokeColor = "fog";
                    outerStrokeColor = "silver";
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            return Div.Create(
                className: new ClassName {
                    "circle-badge",
                    $"bg-{outerStrokeColor}",
                    "align-items-center",
                    "justify-content-center",
                    "rounded-circle"
                },
                children: new Children
                {
                    Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "bg-white",
                            "m-h1",
                            "rounded-circle"
                        }),
                    Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            $"bg-{fillColor}",
                            "m-1",
                            "rounded-circle"
                        }),
                    Icon.Create(
                        className: "text-white",
                        size: 1,
                        symbol: icon,
                        showOutline: true,
                        outlineClassName: $"text-{iconStrokeColor}")
                });
        }
    }

    [RishValueType]
    public struct CircleBadgeProps
    {
        public CircleBadge.Type type;
    }
}