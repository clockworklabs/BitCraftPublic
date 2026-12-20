using System;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TransferWatchtowerOwnership : RishElement<TransferWatchtowerOwnershipProps, TransferWatchtowerOwnershipState>, IPropsListener
    {
        private const string Title = "Transfer Watchtower";
        
        private static TakeoverAlert Takeover { get; set; }
        private static ulong WatchtowerEntityId { get; set; }
        private static ulong SearchedEmpireEntityId { get; set; }

        void IPropsListener.PropsDidChange()
        {
            if (Props.takeover)
            {
                Takeover = GetFirstAncestorOfType<TakeoverAlert>();
                WatchtowerEntityId = Props.watchtowerEntityId;
            }
            else
            {
                Takeover = null;
            }
        }
        void IPropsListener.PropsWillChange() { }
        
        protected override Element Render() => VStack.Create(
            className: new ClassName
            {
                "text-center",
                "themed",
                "text-azure"
            },
            gap: 3,
            children: new Children
            {
                Props.takeover ? Element.Null : H4.Create(text: Title),
                P.Create(text: "Do you want to transfer watchtower ownership to another empire?"),
                P.Create(className: "text-red", text: "If the request is accepted, the watchtower will pass to the other empire's control."),
                P.Create(text: "Search for an empire by name."),
                SubmitTextInput.Create(
                    value: State.searchText,
                    displayValue: "Empire name",
                    displayValueIsPlaceholder: true,
                    buttonDisabled: State.searchText == State.lastUsedSearchText,
                    buttonLabel: "Search",
                    onChange: Sappy.OnTextInputChanged,
                    submitAction: Sappy.OnSearchButtonClicked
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
                                Icon.Create(size: 3, symbol: SimplifiedIcons.Empire),
                                H5.Create(text: State.lastUsedSearchText)
                            }))
                    : !State.lastUsedSearchText.IsEmpty
                        ? P.Create(className: "text-red", text: $"No empire named \"{{0}}\" found.|~{State.lastUsedSearchText}")
                        : Element.Null,
                HStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        SmallButton.Create(
                            className: "flex-basis-50",
                            label: "Submit",
                            disabled: State.searchedEmpireEntityId == 0,
                            action: Sappy.StartTransfer),
                        SmallButton.Create(
                            className: "flex-basis-50",
                            type: SmallButton.Type.Secondary,
                            label: "Cancel",
                            action: Sappy.Close)
                    })
            });

        [SapTarget]
        private void OnTextInputChanged(string value) => SetSearchText(value);

        [SapTarget]
        private void OnSearchButtonClicked()
        {
            var empireState = Global.EmpireState.GetByName(State.searchText);
            SetSearchedEmpireEntityId(empireState?.EntityId ?? 0);
            SetLastUsedSearchText(State.searchText);
        }

        [RequiresManagedContext]
        public static Takeover BuildTakeover(ulong entityId) => new Takeover
        {
            title = Title,
            content = Create(watchtowerEntityId: entityId, takeover: true),
        };

        [SapTarget]
        private void StartTransfer()
        {
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Are you sure you want to transfer ownership of this watchtower?",
                    submitText = "Submit",
                    critical = true,
                    // className = new ClassName { "text-red", "text-center" },
                    irreversible = true,
                    showCancel = true,
                    submitAction = Sappy.Submit
                });
            }
        }
        
        [SapTarget]
        private void Submit()
        {
            if (SearchedEmpireEntityId <= 0) return;
            
            SpacetimeService.global.Reducers.EmpireTransferWatchtowerOwnership(Takeover != null ? WatchtowerEntityId : Props.watchtowerEntityId, SearchedEmpireEntityId);

            Close();
        }

        [SapTarget]
        public void Close()
        {
            if (Takeover != null)
            {
                Takeover.DequeueAll();
            }
            else
            {
                RishClose();
            }
        }

        private void SetSearchedEmpireEntityId(ulong value)
        {
            SearchedEmpireEntityId = value;
            RishSetSearchedEmpireEntityId(value);
        }
    }

    [RishValueType]
    public struct TransferWatchtowerOwnershipProps
    {
        public bool takeover;
        public ulong watchtowerEntityId;

        public Action close;
        
    }
    [RishValueType]
    public struct TransferWatchtowerOwnershipState
    {
        public RishString searchText;
        public RishString lastUsedSearchText;
        public ulong searchedEmpireEntityId;
    }
}