using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Collapsible : RishElement<CollapsibleProps, CollapsibleState>, IPropsListener<CollapsibleProps>
    {
        void IPropsListener<CollapsibleProps>.PropsDidChange(CollapsibleProps? prev)
        {
            if (prev.HasValue) return;
            SetIsCollapsed(Props.initialCollapsed);
        }
        void IPropsListener<CollapsibleProps>.PropsWillChange() { }

        protected override Element Render() => VStack.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            gap: Props.gap,
            children: new Children
            {
                AbstractButton.Create(
                    normal: Content.Create(context: Props.context, header: Props.header, isCollapsed: State.isCollapsed, state: ContentProps.SelectionState.Normal),
                    hovered: Content.Create(context: Props.context, header: Props.header, isCollapsed: State.isCollapsed, state: ContentProps.SelectionState.Hovered),
                    pressed: Content.Create(context: Props.context, header: Props.header, isCollapsed: State.isCollapsed, state: ContentProps.SelectionState.Pressed),
                    disabled: Content.Create(context: Props.context, header: Props.header, isCollapsed: State.isCollapsed, state: ContentProps.SelectionState.Disabled),
                    action: OnHeaderClicked),
                !State.isCollapsed ? Props.content : Element.Null
            });

        private void OnHeaderClicked()
        {
            SetIsCollapsed(!State.isCollapsed);
            Props.onCollapseClicked?.Invoke(State.isCollapsed);
        }
    }

    [RishValueType]
    public struct CollapsibleProps
    {
        [Expand]
        public VisualAttributes attributes;

        [IgnoreComparison]
        public Action<bool> onCollapseClicked;

        public UIContext context;
        public Element header;
        public Element content;
        public Spacer gap;
        public bool initialCollapsed;
    }

    [RishValueType]
    public struct CollapsibleState
    {
        public bool isCollapsed;
    }
}