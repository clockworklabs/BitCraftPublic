using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class RTL : RishElement<RTLProps>
    {
        public enum Size { S300, S400, S600 }

        protected override Element Render()
        {
            return Image.Create(
                attributes: Props.attributes + new ClassName()
                {
                    "align-self-center",
                    Props.size switch
                    {
                        Size.S300 => "rtl-300",
                        Size.S400 => "rtl-400",
                        Size.S600 => "rtl-600",
                        _ => throw new ArgumentOutOfRangeException()
                    },
                    Props.details.v switch
                    {
                        1 => "rtl-1",
                        2 => "rtl-2",
                        3 => "rtl-3",
                        4 => "rtl-4",
                        5 => "rtl-5",
                        _ => throw new ArgumentOutOfRangeException()
                    },
                    Props.customColor
                        ? string.Empty
                        : Props.context == UIContext.Modal
                            ? new ClassName
                            {
                                "themed",
                                "tint-wine--10",
                                "dm-tint-jasmine--05"
                            }
                            : "tint-white"
                },
                spriteAddress: Props.size switch
                {
                    Size.S300 => Props.details.v switch
                    {
                        1 => "UI/rtl-lines-verycomplex-300wide",
                        2 => "UI/rtl-lines-complex-300wide",
                        3 => "UI/rtl-lines-balanced",
                        4 => "UI/rtl-lines-simple-300wide",
                        5 => "UI/rtl-lines-verysimple",
                        _ => throw new ArgumentException()
                    },
                    Size.S400 => Props.details.v switch
                    {
                        1 => "UI/rtl-lines-verycomplex-400wide",
                        2 => "UI/rtl-lines-complex-400wide",
                        3 => "UI/rtl-lines-balanced",
                        4 => "UI/rtl-lines-simple-400wide",
                        5 => "UI/rtl-lines-verysimple",
                        _ => throw new ArgumentException()
                    },
                    Size.S600 => Props.details.v switch
                    {
                        1 => "UI/rtl-lines-verycomplex-600wide",
                        2 => "UI/rtl-lines-complex-600wide",
                        3 => "UI/rtl-lines-balanced",
                        4 => "UI/rtl-lines-simple-600wide",
                        5 => "UI/rtl-lines-verysimple",
                        _ => throw new ArgumentException()
                    },
                    _ => throw new ArgumentOutOfRangeException()
                });
        }
    }

    [RishValueType]
    public struct RTLProps
    {
        public UIContext context;

        [Expand]
        public VisualAttributes attributes;

        public RTL.Size size;
        public RTLDetails details;
        public bool customColor;
    }
}