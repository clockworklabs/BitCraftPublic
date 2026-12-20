using System;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class SubmitEmpireOverlay : RishElement<SubmitEmpireOverlayProps, SubmitEmpireOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-modal-overlays",
                    "text-center",
                    "themed",
                    "text-azure"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Submit Empire"),
                    P.Create(text: $"Do you want to send a request to submit {{0}} to another empire?|~{I18N.DontLocalize(State.empireName)}"),
                    P.Create(
                        className: "text-red",
                        text: "If the request is accepted, your empire territory will be taken over and your empire will cease to exist. This will forgo your and all your authorities’ ranks and permissions. You will not be able to undo this action as a citizen."),
                    P.Create(text: "Search for an empire by name to submit empire."),
                    SubmitTextInput.Create(
                        value: State.searchText,
                        displayValue: "Empire name",
                        displayValueIsPlaceholder: true,
                        buttonDisabled: State.searchText == State.lastUsedSearchText,
                        buttonLabel: "Search",
                        onChange: OnTextInputChanged,
                        submitAction: OnSearchButtonClicked
                    ),
                    State.searchedEmpireEntityId != 0
                        ? Square.Create(
                            className: new ClassName
                            {
                                "themed",
                                "tint-wine--10",
                                "p-3"
                            },
                            radius: 2,
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "justify-content-center",
                                    "align-items-center"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    Icon.Create(
                                        size: 3,
                                        symbol: SimplifiedIcons.Empire),
                                    H5.Create(text: State.lastUsedSearchText)
                                }))
                        : !State.lastUsedSearchText.IsEmpty
                            ? P.Create(
                                className: "text-red",
                                text: $"No empire named \"{{0}}\" found.|~{State.lastUsedSearchText}")
                            : Element.Null,
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Submit",
                                disabled: State.searchedEmpireEntityId == 0 || State.searchedEmpireEntityId == Props.empireEntityId,
                                action: OnSubmitButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked)
                        })
                });

            private void InitState()
            {
                if (Global.EmpireState.TryGet(Props.empireEntityId, out var empireState))
                {
                    SetEmpireName(empireState.CensoredName);
                }
            }

            private void OnTextInputChanged(string value) => SetSearchText(value);

            private void OnSearchButtonClicked()
            {
                var empireState = Global.EmpireState.GetByName(State.searchText);
                SetSearchedEmpireEntityId(empireState?.EntityId ?? 0);
                SetLastUsedSearchText(State.searchText);
            }

            private void OnSubmitButtonClicked()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Are you sure you want to submit your empire?",
                        message = "Donated Shards will be transferred over and Shards spent creating and developing the empire will not be refunded. Additionally, any Hexite Foundry will be destroyed along with its contents.",
                        submitText = "Submit",
                        critical = true,
                        className = new ClassName { "text-red", "text-center" },
                        irreversible = true,
                        showCancel = true,
                        submitAction = () =>
                        {
                            RequestManager.Shared.EmpireSubmit(State.searchedEmpireEntityId);

                            Props.overlayChangedAction?.Invoke(Element.Null);
                        }
                    });
                }
            }

            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct SubmitEmpireOverlayProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct SubmitEmpireOverlayState
        {
            public RishString empireName;
            public RishString searchText;
            public RishString lastUsedSearchText;
            public ulong searchedEmpireEntityId;
        }
    }
}