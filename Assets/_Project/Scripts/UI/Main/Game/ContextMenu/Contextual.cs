using RishUI;
using Roots;
using RootsContextual = Roots.Contextual;

namespace BitCraft.UI.Randy
{
    public partial class Contextual : RishElement<ContextualProps>
    {
        protected override Element Render() => RootsContextual.Create(
            normal: Props.content,
            menu: ContextMenu.Create(entries: Props.entries),
            menuAnchor: ContextualAnchor.TopLeft,
            menuAnchorCanChange: true);
    }

    [RishValueType]
    public struct ContextualProps
    {
        public Element content;
        public Children entries;
    }
}