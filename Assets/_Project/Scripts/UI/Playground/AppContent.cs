using RishUI;
using Roots;

namespace BitCraft
{
    public partial class AppContent : RishElement<AppContentProps, AppContentState>
    {
        protected override Element Render() => SelectorContext.Create(
            name: "entity-selector",
            className: "absolute-fill",
            children: DragAndDropContext.Create(
                name: "drag-and-drop",
                className: "absolute-fill",
                onDrag: SetDragging,
                children: ContextualContext.Create(
                    name: "contextual",
                    className: "absolute-fill",
                    onShow: SetShowingContextMenu,
                    children: TooltipsContext.Create(
                        name: "tooltips",
                        className: "absolute-fill",
                        hideTooltips: State.dragging || State.showingContextMenu,
                        children: DropdownContext.Create(
                            name: "dropdown",
                            className: "absolute-fill",
                            children: WindowsContext.Create(
                                name: "windows",
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "p-5"
                                },
                                safeZoneSize: 100,
                                children: Props.content))))));
    }

    [RishValueType]
    public struct AppContentProps
    {
        public Element content;
    }

    [RishValueType]
    public struct AppContentState
    {
        public bool dragging;
        public bool showingContextMenu;
    }
}