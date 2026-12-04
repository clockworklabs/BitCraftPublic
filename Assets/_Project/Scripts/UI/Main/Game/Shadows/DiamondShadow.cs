using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class DiamondShadow : RishElement<DiamondShadowProps>
    {
        protected override Element Render()
        {
            var opacity = Props.opacity ?? Opacity.V050;

            return Image.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    $"m-n{Props.blur}",
                    $"tint-wine--{opacity}"
                },
                spriteAddress: Props.blur.v switch
                {
                    1 => "UI/shadow-diamond-8blur",
                    2 => "UI/shadow-diamond-16blur",
                    3 => "UI/shadow-diamond-32blur"
                });
        }
    }

    [RishValueType]
    public struct DiamondShadowProps
    {
        public ShadowBlur blur;
        public Opacity? opacity;
    }
}