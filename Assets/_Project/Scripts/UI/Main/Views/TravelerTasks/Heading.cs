using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class Heading : RishElement<HeadingProps>
        {
            protected override Element Render() => HStack.Create(
                className: new ClassName
                {
                    "py-3",
                    "align-items-center"
                },
                gap: 3,
                children: new Children
                {
                    Props.back != null
                        ? SmallButton.Create(
                            icon: BasicIcons.ChevronLeft,
                            action: Props.back
                        )
                        : Element.Null,
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            Icon.Create(
                                className: new ClassName { "themed", Props.credits > 0 ? "text-azure" : "text-red" },
                                size: 2,
                                symbol: SimplifiedIcons.Tutorials),
                            H5.Create(
                                className: new ClassName { "themed", Props.credits > 0 ? "text-azure" : "text-red" },
                                text: Props.credits.ToString()),
                            H5.Create(
                                className: "alpha-50",
                                text: Props.credits == 1 ? "Task" : "Tasks")
                        }),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    RefreshTimer.Create()
                });
        }

        [RishValueType]
        public struct HeadingProps
        {
            public uint credits;

            [IgnoreComparison]
            public Action back;
        }
    }
}