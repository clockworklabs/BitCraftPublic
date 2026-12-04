using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    // TODO: We should get rid of this eventually. Right now it's being used by OldStack for Grids.
    public partial class Gap : RishElement<GapProps>
    {
        protected override Element Render() => Props.spacer <= 0
            ? Element.Null
            : Div.Create(
                className: new ClassName
                {
                    $"spacer-{Props.spacer}",
                    "pointer-none"
                });
    }

    [RishValueType]
    public struct GapProps
    {
        public Spacer spacer;
    }
}