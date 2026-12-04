using RishUI;
using RishUI.Events;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabs
    {
        public partial class TabButtonHStack : RishElement<TabButtonHStackProps>, IMountingListener
        {
            private TabButtonContent Parent { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Parent = GetFirstAncestorOfType<TabButtonContent>();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Parent = null;
            }

            public TabButtonHStack()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            }

            protected override Element Render()
            {
                StyleLength minWidth = Props.minWidth.HasValue ? Props.minWidth.Value : RishStyleKeyword.Null;
                StyleLength maxWidth = Props.maxWidth.HasValue ? Props.maxWidth.Value : RishStyleKeyword.Null;

                return HStack.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "large-tab",
                        "pl-5",
                        "pr-7",
                        "align-items-center",
                        "themed",
                        Props.selected
                            ? "text-paper"
                            : Props.state switch
                            {
                                TabButton.VisualState.Normal => "text-azure",
                                TabButton.VisualState.Hovered => "text-azure",
                                TabButton.VisualState.Pressed => "text-paper"
                            },
                    },
                    style: new Style
                    {
                        minWidth = minWidth,
                        maxWidth = maxWidth,
                    },
                    gap: 3,
                    children: new Children
                    {
                        Icon.Create(size: 4, symbol: Props.title.icon),
                        FadeDiv.Create(
                            visible: Props.expanded || Props.state is TabButton.VisualState.Hovered or TabButton.VisualState.Pressed,
                            preset: FadeDiv.Preset.Fast,
                            keepChildrenWhenInvisible: true,
                            children: H5.Create(
                                className: new ClassName
                                {
                                    "text-nowrap",
                                    "text-ellipsis"
                                },
                                text: Props.title.label))
                    });
            }

            private void OnVisualChange(VisualChangeEvent evt) => Parent?.SetWidth(Layout.width);
        }

        [RishValueType]
        public struct TabButtonHStackProps
        {
            public bool expanded;
            public float? minWidth;
            public float? maxWidth;
            public TabButton.VisualState state;
            public bool selected;
            public LargeTabTitle title;
        }
    }
}