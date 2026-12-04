using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class NewFriendOverlay : RishElement<NewFriendOverlayProps, NewFriendOverlayState>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    className: "social-overlay",
                    gap: 3,
                    children: new Children
                    {
                        H4.Create(className: "text-center", text: "Add Friend"),
                        P.Create(className: "text-center", text: "Search for a player by name."),
                        PlayerSearch.Create(searchText: State.searchText, playerEntityId: State.playerEntityId, searchAction: Search),
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: Add,
                                    label: "Add",
                                    disabled: State.playerEntityId <= 0),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: Close,
                                    label: "Cancel",
                                    type: SmallButton.Type.Secondary)
                            })
                    });
            }

            private async void Search(string v)
            {
                SetSearchText(v);
                var results = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{v.ToLowerInvariant()}'");

                SetPlayerEntityId(results.Length > 0 ? results[0].EntityId : 0);
            }

            private void Add()
            {
                SpacetimeService.global.Reducers.AddFriend(State.playerEntityId);
                Close();
            }

            private void Close() => Props.close?.Invoke();
        }

        [RishValueType]
        public struct NewFriendOverlayProps
        {
            public Action close;
        }

        [RishValueType]
        public struct NewFriendOverlayState
        {
            public RishString searchText;
            public ulong playerEntityId;
        }
    }
}