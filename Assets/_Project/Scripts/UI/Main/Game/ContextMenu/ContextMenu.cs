using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Contextual
    {
        public partial class ContextMenu : RishElement<ContextMenuProps>
        {
            protected override Element Render() => TooltipsContext.Create(
                children: SimpleContainer.Create(
                    className: "context-menu",
                    context: UIContext.HUD,
                    showOverflow: true,
                    content: VStack.Create(children: Props.entries)));
        }

        [RishValueType]
        public struct ContextMenuProps
        {
            public Children entries;
        }
    }
}