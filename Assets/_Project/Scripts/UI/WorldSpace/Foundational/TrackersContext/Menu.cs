using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TrackersContext
    {
        public partial class Menu : RishElement<MenuProps>, IMountingListener
        {
            public static event Action<bool> OnShow;
            
            private TrackersContext Context { get; set; }
        
            void IMountingListener.ElementDidMount()
            {
                Context = GetFirstAncestorOfType<TrackersContext>();
                Context.RegisterMenu(this);
                
                OnShow?.Invoke(true);
            }
            void IMountingListener.ElementWillUnmount() {
                Context.UnregisterMenu(this);
                
                OnShow?.Invoke(false);
            }
            
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "position-absolute",
                    "bottom-100",
                    "left-50",
                    "translate-x",
                    "mb-3",
                    "pointer-detection"
                },
                children: new Children
                {
                    ComplexContainer.Create(
                        className: new ClassName
                        {
                            "p-4",
                            "themed",
                            "text-azure"
                        },
                        context: UIContext.HUD,
                        borderDetails: RTLDetails.Balanced(),
                        content: Props.content),
                    Image.Create(
                        className: new ClassName
                        {
                            "tracker-menu-tip",
                            "position-absolute",
                            "themed",
                            "tint-white--60",
                            "dm-tint-wine--95",
                            "left-50",
                            "top-100",
                            "translate-x"
                        },
                        spriteAddress: "UI/tooltip-large-tip-down",
                        children: Image.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "themed",
                                "tint-wine--20",
                                "dm-tint-jasmine--10",
                                "left-50",
                                "top-0",
                                "translate-x",
                                "mt-n1"
                            },
                            spriteAddress: "UI/tooltip-large-tip-stroke-down"))
                });
        }

        [RishValueType]
        public struct MenuProps
        {
            public Element content;
        }
    }
}