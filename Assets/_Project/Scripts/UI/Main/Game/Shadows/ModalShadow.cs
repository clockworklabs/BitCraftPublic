using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ModalShadow : RishElement<NewRishElementProps>
    {
        protected override Element Render()
        {
            var opacity = Props.opacity ?? Opacity.V100;

            return Image.Create(
                spriteAddress: Props.blur.v switch
                {
                    1 => "UI/shadow-20radius-8blur",
                    2 => "UI/shadow-20radius-16blur",
                    3 => "UI/shadow-20radius-32blur",
                    _ => throw new ArgumentException()
                },
                className: new ClassName { "absolute-fill", $"m-n{Props.blur}", $"tint-wine--{opacity}" });
        }
    }

    [RishValueType]
    public struct NewRishElementProps
    {
        public ShadowBlur blur;
        public Opacity? opacity;
    }
}