using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class EmpireStack : RishElement<EmpireStackProps>
        {
            protected override Element Render()
            {
                var hasSubtitle = !Props.subtitle.IsEmpty;

                return VStack.Create(
                    className: "empire-modal",
                    gap: 4,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                SmallButton.Create(
                                    icon: BasicIcons.ChevronLeft,
                                    action: OnBack),
                                Icon.Create(
                                    size: 3,
                                    symbol: Props.icon),
                                H4.Create(
                                    className: hasSubtitle ? null : "flex-grow-1",
                                    text: Props.title),
                                hasSubtitle
                                    ? P.Create(
                                        className: "flex-grow-1",
                                        text: Props.subtitle)
                                    : Element.Null,
                                !Props.hideSearchFilter
                                    ? TextInput.Create(
                                        className: "empire-stack-search",
                                        value: Props.searchFilter,
                                        displayValue: "Search",
                                        displayValueIsPlaceholder: true,
                                        updateOnEveryKeystroke: true,
                                        onChange: OnFilter)
                                    : Element.Null,
                                Props.showRenameButton ? SmallButton.Create(
                                    className: "empire-stack-search",
                                    label: "Rename Empire",
                                    action: OnRenameEmpireClicked) : Element.Null
                            }),
                        Props.content
                    });
            }

            private void OnRenameEmpireClicked()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = RenameEmpireOverlay.Create(overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }
            private void OnBack() => Props.backAction?.Invoke();
            private void OnFilter(string v) => Props.onSearchFilter?.Invoke(v);
        }

        [RishValueType]
        public struct EmpireStackProps
        {
            public RishString title;
            public RishString icon;
            public RishString subtitle;
            public bool showRenameButton;

            public bool hideSearchFilter;
            public RishString searchFilter;

            public Element content;

            [IgnoreComparison]
            public Action backAction;

            [IgnoreComparison]
            public Action<string> onSearchFilter;
            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }
    }
}