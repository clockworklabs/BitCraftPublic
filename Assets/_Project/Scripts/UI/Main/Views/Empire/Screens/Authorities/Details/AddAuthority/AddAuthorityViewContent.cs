using System;
using System.Linq;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AddAuthorityViewContent : RishElement<AddAuthorityViewContentProps, AddAuthorityViewContentState>
        {
            protected override Element Render() => Roots.Div.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    State.searchedPlayerEntityId != 0
                        ? Roots.Image.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "top-50",
                                "left-50",
                                "translate-middle",
                                "themed",
                                "tint-sand--5"
                            },
                            spriteAddress: "UI/empire-authority-add-background")
                        : Element.Null,
                    VStack.Create(
                        className: "flex-grow-1",
                        children: new Children
                        {
                            AddAuthorityHeader.Create(
                                rankTitle: Props.rankTitle,
                                searchedPlayerEntityId: State.searchedPlayerEntityId),
                            PlayerSearch.Create(
                                searchText: State.searchText,
                                playerEntityId: State.searchedPlayerEntityId,
                                searchAction: Search),
                            VStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    SmallButton.Create(
                                        type: SmallButton.Type.Secondary,
                                        label: "Choose Another Player",
                                        disabled: State.searchedPlayerEntityId == 0,
                                        action: OnChooseAnotherPlayerButtonClicked),
                                    SmallButton.Create(
                                        label: "Confirm and Add",
                                        disabled: State.searchedPlayerEntityId == 0,
                                        action: OnConfirmAndAddButtonClicked)
                                })
                        })
                });

            private async void Search(string searchText)
            {
                var empirePlayerDataStates = await SpacetimeService.global.Db.EmpirePlayerDataState.RemoteQuery($"JOIN player_lowercase_username_state ON empire_player_data_state.entity_id = player_lowercase_username_state.entity_id " +
                    $"WHERE empire_player_data_state.empire_entity_id = {Props.empireEntityId} AND player_lowercase_username_state.username_lowercase = '{searchText.ToLower()}'");
                var empirePlayerDataState = empirePlayerDataStates.FirstOrDefault();

                SetSearchText(searchText);
                SetSearchedPlayerEntityId(empirePlayerDataState?.EntityId ?? 0);
            }

            private void OnChooseAnotherPlayerButtonClicked()
            {
                SetSearchText(string.Empty);
                SetSearchedPlayerEntityId(0);
            }

            private void OnConfirmAndAddButtonClicked()
            {
                Props.saveAction?.Invoke(State.searchedPlayerEntityId);

                OnChooseAnotherPlayerButtonClicked(); // Clear the input fields to allow a new search
            }
        }

        [RishValueType]
        public struct AddAuthorityViewContentProps
        {
            public ulong empireEntityId;
            public RishString rankTitle;
            public RishList<bool> permissions;

            [IgnoreComparison]
            public Action<ulong> saveAction;
        }

        [RishValueType]
        public struct AddAuthorityViewContentState
        {
            public RishString searchText;
            public ulong searchedPlayerEntityId;
        }
    }
}