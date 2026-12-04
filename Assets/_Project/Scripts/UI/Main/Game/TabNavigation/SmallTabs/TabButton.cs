using RishUI;
using RishUI.Events;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CustomSmallTabs
    {
        public partial class TabButton : RishElement<TabButtonProps>, IMountingListener
        {
            public enum State { Normal, Hovered, Pressed, Selected }

            private CustomSmallTabs Tabs { get; set; }

            public TabButton()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange);
            }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                Tabs?.UnregisterButton(this);
                Tabs = null;
            }

            protected override Element Render() => AbstractButton.Create(
                isDisabled: Props.selected,
                action: Sappy.OnAction,
                normal: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Normal,
                    title: Props.title,
                    pip: Props.pip,
                    icon: Props.icon),
                hovered: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Hovered,
                    title: Props.title,
                    pip: Props.pip,
                    icon: Props.icon),
                pressed: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Pressed,
                    title: Props.title,
                    pip: Props.pip,
                    icon: Props.icon),
                disabled: TabButtonContent.Create(
                    context: Props.context,
                    state: State.Selected,
                    title: Props.title,
                    pip: Props.pip,
                    icon: Props.icon));

            [SapTarget]
            private void OnAction() => Tabs?.Navigate(Props.index);

            private void OnVisualChange(VisualChangeEvent evt)
            {
                Tabs = GetFirstAncestorOfType<CustomSmallTabs>();
                Tabs?.RegisterButton(this);
            }
        }

        [RishValueType]
        public struct TabButtonProps
        {
            public UIContext context;
            public int index;
            public bool selected;
            public RishString title;
            public int? pip;
            public RishString icon;
        }
    }
}