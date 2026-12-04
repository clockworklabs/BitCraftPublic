using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Hexagon : RishElement<HexagonProps>
    {
        protected override Element Render()
        {
            return Image.Create(
                attributes: Props.attributes + "shape-hexagon",
                spriteAddress: "UI/shape-hexagon",
                children: Props.children);
        }
    }

    [RishValueType]
    public struct HexagonProps
    {
        [Expand]
        public VisualAttributes attributes;
        public Children children;
    }
}