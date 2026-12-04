using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class Divider : RishElement<DividerProps>
        {
            protected override Element Render()
            {
                var rtl = FlexibleRTL.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "themed",
                        "tint-wine--10"
                    });
                return MotionDiv.Create(
                    initial: new Initial
                    {
                        opacity = false
                    },
                    animate: new Target
                    {
                        opacity = Props.focused ? 1 : 0
                    },
                    children: HStack.Create(
                        className: new ClassName
                        {
                            "my-1",
                            "align-items-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            rtl,
                            H5.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "text-azure--60"
                                },
                                text: TimeFormat.Date(Props.date)),
                            rtl
                        }));
            }
        }

        [RishValueType]
        public struct DividerProps
        {
            public bool focused;
            public DateTime date;
        }
    }
}