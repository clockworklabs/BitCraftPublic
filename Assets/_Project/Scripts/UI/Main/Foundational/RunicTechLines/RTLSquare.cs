using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class RTLSquare : RishElement<RTLSquareProps>
    {
        protected override Element Render() => Sprite.Create(
            attributes: Props.attributes + new ClassName
            {
                "rtl-square",
                Props.details.v switch
                {
                    1 => "rtl-square-1",
                    2 => "rtl-square-2",
                    3 => "rtl-square-3",
                    4 => "rtl-square-4",
                    5 => "rtl-square-5"
                }
            },
            address: Props.details.v switch
            {
                1 => "UI/rtl-square-verycomplex",
                2 => "UI/rtl-square-complex",
                3 => "UI/rtl-square-balanced",
                4 => "UI/rtl-square-simple",
                5 => "UI/rtl-square-verysimple"
            },
            children: Props.children);
    }

    [RishValueType]
    public struct RTLSquareProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RTLDetails details;

        public Children children;
    }
}