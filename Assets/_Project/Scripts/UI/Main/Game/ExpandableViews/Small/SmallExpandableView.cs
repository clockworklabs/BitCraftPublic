using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SmallExpandableView : RishElement<SmallExpandableViewProps, SmallExpandableViewState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            if (Props.expanded.HasValue)
            {
                SetExpanded(Props.expanded.Value);
            }
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Square.Create(
            className: new ClassName
            {
                "themed",
                "tint-sand--20",
                "p-3"
            },
            radius: 1,
            children: VStack.Create(
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            HStack.Create(
                                className: new ClassName {
                                    "align-items-center",
                                    "flex-grow-1"
                                },
                                gap: 3,
                                children: new Children
                                {
                                    H5.Create(text: Props.name),
                                    P.Create(className: "alpha-70", text: Props.description)
                                }),
                            HStack.Create(
                                className: "align-items-center",
                                gap: 3,
                                children: Props.metadata),
                            HStack.Create(
                                className: "align-items-center",
                                gap: 1,
                                children: new Children
                                {
                                    Props.buttons,
                                    SmallButton.Create(
                                        action: ToggleExpanded,
                                        icon: State.expanded
                                            ? BasicIcons.ChevronDown
                                            : BasicIcons.ChevronLeft,
                                        type: SmallButton.Type.Secondary)
                                })
                        }),
                    State.expanded
                        ? VStack.Create(
                            separator: FlexibleRTL.Create(),
                            children: Props.children)
                        : Element.Null
                }));

        private void ToggleExpanded()
        {
            SetExpanded(!State.expanded);
            Props.onExpanded?.Invoke(State.expanded);
        }
    }

    [RishValueType]
    public struct SmallExpandableViewProps
    {
        public RishString name;
        public RishString description;
        public Children metadata;
        public Children buttons;
        public Children children;

        public bool? expanded;
        [IgnoreComparison]
        public Action<bool> onExpanded;
    }

    [RishValueType]
    public struct SmallExpandableViewState
    {
        public bool expanded;
    }
}