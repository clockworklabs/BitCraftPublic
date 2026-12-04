using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabs
    {
        public partial class TabButtonBackground : RishElement<TabButtonBackgroundProps, TabButtonBackgroundState>, IPropsListener
        {
            void IPropsListener.PropsDidChange() { }
            void IPropsListener.PropsWillChange()
            {
                SetPrevState(Props.state);
            }

            protected override Element Render()
            {
                var visible = Props.selected || Props.state is not TabButton.VisualState.Normal;
                return MotionDiv.Create(
                    className: "absolute-fill",
                    initial: new Initial
                    {
                        right = Length.Percent(100),
                        left = Length.Percent(-100)
                    },
                    animate: new Target
                    {
                        right = visible ? 0 : Length.Percent(100),
                        left = visible ? 0 : Length.Percent(-100)
                    },
                    children: new Children
                    {
                        Props.expanded
                            ? Element.Null
                            : FadeDiv.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "mt-n1",
                                    "mr-n1",
                                    "mb-n1",
                                },
                                visible: Props.state is not TabButton.VisualState.Normal,
                                preset: FadeDiv.Preset.Fast,
                                children: Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "tint-wine--50"
                                    },
                                    spriteAddress: "UI/tab-large-shadow")),
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                Props.selected
                                    ? GetTintColor(TabButton.VisualState.Normal)
                                    : Props.state is TabButton.VisualState.Normal
                                        ? GetTintColor(State.prevState)
                                        : GetTintColor(Props.state)
                            },
                            spriteAddress: "UI/tab-large-button-fill"),
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                Props.selected
                                    ? GetRTLTintColor(TabButton.VisualState.Normal)
                                    : Props.state is TabButton.VisualState.Normal
                                        ? GetRTLTintColor(State.prevState)
                                        : GetRTLTintColor(Props.state)
                            },
                            spriteAddress: "UI/tab-large-button-rtl"),
                    });
            }

            private static string GetTintColor(TabButton.VisualState state) => state switch
            {
                TabButton.VisualState.Normal => "tint-azure",
                TabButton.VisualState.Hovered => "tint-sand",
                TabButton.VisualState.Pressed => "tint-indigo"
            };

            [RequiresManagedContext]
            private static ClassName GetRTLTintColor(TabButton.VisualState state) => state switch
            {
                TabButton.VisualState.Normal or TabButton.VisualState.Pressed => new ClassName
                {
                    "tint-paper",
                    "dm-tint-raisin"
                },
                TabButton.VisualState.Hovered => "tint-azure"
            };
        }

        [RishValueType]
        public struct TabButtonBackgroundProps
        {
            public TabButton.VisualState state;
            public bool selected;
            public bool expanded;
        }

        [RishValueType]
        public struct TabButtonBackgroundState
        {
            public TabButton.VisualState prevState;
        }
    }
}