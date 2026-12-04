using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class InviteMemberOverlay : RishElement<InviteMemberOverlayProps, InviteMemberOverlayState>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    className: "social-overlay",
                    gap: 3,
                    children: new Children
                    {
                        H4.Create(className: "text-center", text: "Invite Member"),
                        P.Create(className: "text-center", text: "Search for a player by name."),
                        PlayerSearch.Create(searchText: State.searchText, playerEntityId: State.playerEntityId, searchAction: Search),
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: Sappy.Invite,
                                    label: "Invite",
                                    disabled: State.playerEntityId <= 0),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: SappyProps.Close,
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

            [SapTarget]
            private void Invite()
            {
                SpacetimeService.global.Reducers.InviteToChatChannel(Props.entityId, State.playerEntityId);

                Close();
            }
        }

        [RishValueType]
        public struct InviteMemberOverlayProps
        {
            public ulong entityId;
            public Action close;
        }

        [RishValueType]
        public struct InviteMemberOverlayState
        {
            public RishString searchText;
            public ulong playerEntityId;
        }
    }
}