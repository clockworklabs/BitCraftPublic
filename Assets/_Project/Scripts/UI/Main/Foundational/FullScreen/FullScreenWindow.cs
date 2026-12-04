using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class FullScreenContext
    {
        public partial class FullScreenWindow : RishElement<FullScreenWindowProps, FullScreenWindowState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.UITheme.ValueChanged += SappyState.SetTheme;
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.UITheme.ValueChanged -= SappyState.SetTheme;
            }
            
            protected override Element Render() => OverlayContext.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "themed",
                    "bg-paper",
                    "pointer-detection",
                    "text-azure"
                },
                children: new Children
                {
                    Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-3",
                            "p-1"
                        },
                        children: Props.content),
                    RTLSquare.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-3",
                            "themed",
                            "tint-sand--50",
                            "p-1",
                            "pointer-none"
                        },
                        details: 1),
                    CloseButton.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "right-0",
                            "m-3"
                        },
                        color: State.isInDarkMode ? CloseButton.Color.Paper : CloseButton.Color.Azure,
                        action: Sappy.Close)
                });

            [SapTarget]
            private void Close() => CloseLast();
        }

        [RishValueType]
        public struct FullScreenWindowProps
        {
            public Element content;
        }

        [RishValueType]
        public struct FullScreenWindowState
        {
            [DefaultCode("BitCraft.UserPrefs.UITheme.Value")]
            public UserPrefs.UIThemeOption theme;
        
            public bool isInDarkMode => theme == UserPrefs.UIThemeOption.Dark;
        }
    }
}