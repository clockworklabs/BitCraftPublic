using System;
using System.Linq;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LargeExpandableView : RishElement<LargeExpandableViewProps, LargeExpandableViewState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            if (Props.expanded.HasValue)
            {
                SetExpanded(Props.expanded.Value);
            }
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var info = Props.infoTitle.IsEmpty && Props.info.IsEmpty
                ? Element.Null
                : VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        Props.infoTitle.IsEmpty ? Element.Null : H6.Create(text: Props.infoTitle),
                        Props.info.IsEmpty ? Element.Null : P.Create(text: Props.info)
                    });

            return SimpleContainer.Create(
                content: VStack.Create(
                    className: "p-4",
                    gap: 4,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName { "align-items-center", "flex-grow-1" },
                                    gap: 3,
                                    children: new Children
                                    {
                                        Props.icon.IsEmpty
                                            ? Element.Null
                                            : Icon.Create(size: 3, symbol: Props.icon),
                                        H5.Create(text: Props.name),
                                        P.Create(className: "alpha-70", text: Props.description),
                                        info.IsValid
                                            ? Info.Create(side: Info.TooltipSide.Right, tooltipContent: info)
                                            : Element.Null
                                    }),
                                Props.metadata.Count > 0
                                    ? HStack.Create(
                                        className: "align-items-center",
                                        gap: 3,
                                        children: Props.metadata)
                                    : Element.Null,
                                Props.buttons.Count > 0 || Props.content.IsValid
                                    ? HStack.Create(
                                        className: "align-items-center",
                                        gap: 1,
                                        children: new Children
                                        {
                                            Props.buttons,
                                            Props.content.IsValid
                                                ? SmallButton.Create(
                                                    action: ToggleExpanded,
                                                    icon: State.expanded
                                                        ? BasicIcons.ChevronDown
                                                        : BasicIcons.ChevronLeft)
                                                : Element.Null
                                        })
                                    : Element.Null,
                            }),
                        State.expanded
                            ? StickyLimits.Create(content: Props.content)
                            : Element.Null
                    }));
        }

        private void ToggleExpanded()
        {
            SetExpanded(!State.expanded);
            Props.onExpanded?.Invoke(State.expanded);
        }
    }

    [RishValueType]
    public struct LargeExpandableViewProps
    {
        public RishString icon;
        public RishString name;
        public RishString description;
        public RishString infoTitle;
        public RishString info;
        public Children metadata;
        public Children buttons;
        public Element content;

        public bool? expanded;

        [IgnoreComparison]
        public Action<bool> onExpanded;
    }

    [RishValueType]
    public struct LargeExpandableViewState
    {
        public bool expanded;
    }
}