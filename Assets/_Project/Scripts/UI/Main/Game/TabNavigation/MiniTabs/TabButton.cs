using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MiniTabs
    {
        public partial class TabButton : RishElement<TabButtonProps>, IMountingListener
        {
            public enum State { Normal, Hovered, Pressed, Selected }

            private MiniTabs Tabs { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Tabs = GetFirstAncestorOfType<MiniTabs>();
                Tabs?.RegisterButton(this);
            }
            void IMountingListener.ElementWillUnmount()
            {
                Tabs?.UnregisterButton(this);
                Tabs = null;
            }

            protected override Element Render() => AbstractButton.Create(
                isDisabled: Props.selected,
                action: OnAction,
                normal: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Normal,
                    title: Props.title,
                    ellipsisAction: OnEllipsis),
                hovered: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Hovered,
                    title: Props.title,
                    ellipsisAction: OnEllipsis),
                pressed: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Pressed,
                    title: Props.title,
                    ellipsisAction: OnEllipsis),
                disabled: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Selected,
                    title: Props.title,
                    ellipsisAction: OnEllipsis));

            private void OnAction() => Tabs?.Navigate(Props.index);
            private void OnEllipsis() => Tabs?.OnEllipsis(Props.index);
        }
        [RishValueType]
        public struct TabButtonProps
        {
            public UIContext context;
            public int index;
            public bool selected;
            public RishString title;
        }
    }
}