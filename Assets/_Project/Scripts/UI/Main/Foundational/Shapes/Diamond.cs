using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Diamond : RishElement<DiamondProps>
    {
        protected override Element Render()
        {
            return Image.Create(
                attributes: Props.attributes + "shape-diamond",
                spriteAddress: "UI/shape-diamond",
                children: Props.children);
        }
    }

    [RishValueType]
    public struct DiamondProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }
}