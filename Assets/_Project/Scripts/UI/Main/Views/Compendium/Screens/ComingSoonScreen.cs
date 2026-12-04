using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ComingSoonScreen : RishElement
        {
            protected override Element Render() => Div.Create(className: "flex-grow-1", children: ComingSoon.Create());
        }
    }
}