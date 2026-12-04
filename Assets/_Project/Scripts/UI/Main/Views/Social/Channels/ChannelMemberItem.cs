using BitCraft.Global;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class ChannelMemberItem : RishElement<ChannelMemberItemProps, ChannelMemberItemState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var content = Square.Create(
                    className: new ClassName
                    {
                        "channel-member-item",
                        "p-2",
                        "themed",
                        "tint-white--30"
                    },
                    radius: 1,
                    children: H6.Create(text: State.name, skipI18N: true));

                if (Props.rank == ChatChannelPermission.Owner || Props.rank == Props.localPlayerRank || (Props.localPlayerRank != ChatChannelPermission.Owner && Props.localPlayerRank != ChatChannelPermission.Officer))
                {
                    return content;
                }

                var contextualEntries = new RishList<ContextualEntry>();

                if (Props.rank == ChatChannelPermission.Banned)
                {
                    contextualEntries.Add(new ContextualEntry
                    {
                        label = "Unban",
                        action = Sappy.Unban
                    });
                }
                else
                {
                    if (Props.rank == ChatChannelPermission.Member)
                    {
                        contextualEntries.Add(new ContextualEntry
                        {
                            label = "Promote",
                            action = Sappy.SetAsOfficer
                        });
                    }
                    else if (Props.rank is ChatChannelPermission.Officer or ChatChannelPermission.AccessRequested)
                    {
                        contextualEntries.Add(new ContextualEntry
                        {
                            label = Props.rank == ChatChannelPermission.AccessRequested ? "Accept" : "Demote",
                            action = Sappy.SetAsMember
                        });
                    }

                    contextualEntries.Add(new ContextualEntry
                    {
                        label = Props.rank == ChatChannelPermission.AccessRequested ? "Deny" : "Remove",
                        action = Sappy.Remove
                    });

                    contextualEntries.Add(new ContextualEntry
                    {
                        label = "Ban",
                        action = Sappy.Ban
                    });
                }

                return SimpleContextual.Create(
                    entries: contextualEntries,
                    content: content);
            }

            [SapTarget]
            private void SetAsOfficer() => SpacetimeService.global.Reducers.EditChatChannelMemberPermission(Props.channelEntityId, Props.playerEntityId, ChatChannelPermission.Officer);
            [SapTarget]
            private void SetAsMember() => SpacetimeService.global.Reducers.EditChatChannelMemberPermission(Props.channelEntityId, Props.playerEntityId, ChatChannelPermission.Member);
            [SapTarget]
            private void Ban() => SpacetimeService.global.Reducers.BanPlayerFromChatChannel(Props.channelEntityId, Props.playerEntityId);
            [SapTarget]
            private void Unban() => SpacetimeService.global.Reducers.UnbanPlayerFromChatChannel(Props.channelEntityId, Props.playerEntityId);
            [SapTarget]
            private void Remove() => SpacetimeService.global.Reducers.RemoveChatChannelMember(Props.channelEntityId, Props.playerEntityId);

            private async void Setup()
            {
                var state = PlayerUsernameState.Get(Props.playerEntityId);
                if (state == null)
                {
                    var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.playerEntityId}");
                    state = results.Length > 0 ? results[0] : null;
                }

                SetName(state?.Username);
            }

            private void PlayerUsernameState_OnUpdate(EventContext context, PlayerUsernameState oldRow, PlayerUsernameState newRow)
            {
                if (newRow.EntityId != Props.playerEntityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerUsernameState state) => SetName(state?.CensoredUsername);
        }

        [RishValueType]
        public struct ChannelMemberItemProps
        {
            public ulong channelEntityId;
            public ulong playerEntityId;
            public ChatChannelPermission rank;
            public ChatChannelPermission? localPlayerRank;
        }

        [RishValueType]
        public struct ChannelMemberItemState
        {
            public RishString name;
        }
    }
}