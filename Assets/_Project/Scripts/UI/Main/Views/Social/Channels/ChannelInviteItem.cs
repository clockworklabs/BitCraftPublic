using BitCraft.Global;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class ChannelInviteItem : RishElement<ChannelInviteItemProps, ChannelInviteItemState>, IMountingListener, IPropsListener<ChannelInviteItemProps>
        {
            private SubscriptionHandle Subscription { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert += ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete += ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate += ChatChannelPermissionState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate += ChatChannelState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert -= ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete -= ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate -= ChatChannelPermissionState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate -= ChatChannelState_OnUpdate;

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = null;
            }

            void IPropsListener<ChannelInviteItemProps>.PropsDidChange(ChannelInviteItemProps? prev)
            {
                var entityId = Props.entityId;
                if (prev.HasValue && prev.Value.entityId == entityId) return;

                SetMembersCount(0);
                foreach (var state in SpacetimeService.global.Db.ChatChannelPermissionState.ChatChannelEntityId.Filter(entityId))
                {
                    ChatChannelPermissionState_OnInsert(null, state);
                }

                Setup(SpacetimeService.global.Db.ChatChannelState.EntityId.Find(entityId));

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = SpacetimeService.global.SubscriptionBuilder()
                    .Subscribe(new[]
                    {
                        $"SELECT * FROM chat_channel_permission_state WHERE chat_channel_entity_id = {entityId}"
                    });
            }
            void IPropsListener<ChannelInviteItemProps>.PropsWillChange() { }

            protected override Element Render() => SimpleContainer.Create(
                className: "p-4",
                content: HStack.Create(
                    className: "align-items-center",
                    gap: 4,
                    children: new Children
                    {
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 1,
                            children: new Children
                            {
                                HStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        H6.Create(text: Props.data.name),
                                        P.Create(className: "alpha-70", text: $"{{0}} / {{1}}|~{State.membersCount}|~{Channels.MAX_MEMBERS_PER_CHAT_CHANNELS}")
                                    }),
                                P.Create(
                                    className: new ClassName
                                    {
                                        "text-nowrap",
                                        "text-ellipsis"
                                    },
                                    text: State.description)
                            }),
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(action: Sappy.Accept, icon: BasicIcons.Check, disabled: Props.disabled),
                                SmallButton.Create(action: Sappy.Reject, icon: BasicIcons.Cross, type: SmallButton.Type.Secondary)
                            })
                    }));

            [SapTarget]
            private void Accept() => SpacetimeService.global.Reducers.JoinChatChannel(Props.entityId);
            [SapTarget]
            private void Reject() => SpacetimeService.global.Reducers.LeaveChatChannel(Props.entityId);

            private void ChatChannelPermissionState_OnInsert(EventContext context, ChatChannelPermissionState row)
            {
                if (row.ChatChannelEntityId != Props.entityId) return;
                var rank = (ChatChannelPermission)row.Rank;
                if (rank is ChatChannelPermission.Banned or ChatChannelPermission.AccessRequested) return;
                SetMembersCount(State.membersCount + 1);
            }
            private void ChatChannelPermissionState_OnDelete(EventContext context, ChatChannelPermissionState row)
            {
                if (row.ChatChannelEntityId != Props.entityId) return;
                var rank = (ChatChannelPermission)row.Rank;
                if (rank is ChatChannelPermission.Banned or ChatChannelPermission.AccessRequested) return;
                SetMembersCount(State.membersCount - 1);
            }
            private void ChatChannelPermissionState_OnUpdate(EventContext context, ChatChannelPermissionState oldRow, ChatChannelPermissionState newRow)
            {
                ChatChannelPermissionState_OnDelete(context, oldRow);
                ChatChannelPermissionState_OnInsert(context, newRow);
            }

            private void ChatChannelState_OnUpdate(EventContext context, ChatChannelState oldRow, ChatChannelState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(ChatChannelState state) => SetDescription(state?.Description);
        }

        [RishValueType]
        public struct ChannelInviteItemProps
        {
            public bool disabled;
            public ChannelData data;

            public ulong entityId => data.entityId;
        }

        [RishValueType]
        public struct ChannelInviteItemState
        {
            public RishString description;
            public int membersCount;
        }
    }
}