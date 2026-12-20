using System;
using System.Linq;
using BitCraft.Internationalization;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class TransferOwnershipOverlay : RishElement<TransferOwnershipOverlayProps, TransferOwnershipOverlayState>, IPropsListener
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
                    H4.Create(text: "Transfer Empire Ownership"),
                    H6.Create(text: $"Transfer ownership of {{0}}?|~{I18N.DontLocalize(State.empireName)}"),
                    P.Create(
                        className: "text-red",
                        text: "This will revoke your Rank 1 Emperor title and permissions. You will NOT be able to undo this action as a citizen."),
                    P.Create(text: $"Search for a player by name to transfer ownership to them. The player must already be a citizen of {{0}}.|~{I18N.DontLocalize(State.empireName)}"),
                    PlayerSearch.Create(
                        searchText: State.searchText,
                        playerEntityId: State.searchedPlayerEntityId,
                        searchAction: OnPlayerSearched),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Transfer",
                                irreversible: true,
                                disabled: State.searchedPlayerEntityId == 0 || State.searchedPlayerEntityId == Player.LocalEntityId,
                                action: OnTransferButtonClicked),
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

            private async void OnPlayerSearched(string searchText)
            {
                var empirePlayerDataStates = await SpacetimeService.global.Db.EmpirePlayerDataState.RemoteQuery($"JOIN player_lowercase_username_state ON empire_player_data_state.entity_id = player_lowercase_username_state.entity_id " +
                    $"WHERE empire_player_data_state.empire_entity_id = {Props.empireEntityId} AND player_lowercase_username_state.username_lowercase = '{searchText.ToLower()}'");
                var empirePlayerDataState = empirePlayerDataStates.FirstOrDefault();

                SetSearchText(searchText);
                SetSearchedPlayerEntityId(empirePlayerDataState?.EntityId ?? 0);
            }

            private void OnTransferButtonClicked()
            {
                RequestManager.Shared.EmpireTransferEmperorship(State.searchedPlayerEntityId);

                Props.overlayChangedAction?.Invoke(Element.Null);
            }

            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct TransferOwnershipOverlayProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct TransferOwnershipOverlayState
        {
            public RishString empireName;
            public RishString searchText;
            public ulong searchedPlayerEntityId;
        }
    }
}