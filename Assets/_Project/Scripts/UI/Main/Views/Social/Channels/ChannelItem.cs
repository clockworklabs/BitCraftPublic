using System;
using BitCraft.Global;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class ChannelItem : RishElement<ChannelItemProps, ChannelItemState>, IMountingListener, IPropsListener<ChannelItemProps>
        {
            private SubscriptionHandle Subscription { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert += ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete += ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate += ChatChannelPermissionState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert -= ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete -= ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate -= ChatChannelPermissionState_OnUpdate;

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = null;
            }

            void IPropsListener<ChannelItemProps>.PropsDidChange(ChannelItemProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                SetMembersCount(0);
                foreach (var state in SpacetimeService.global.Db.ChatChannelPermissionState.ChatChannelEntityId.Filter(Props.entityId))
                {
                    ChatChannelPermissionState_OnInsert(null, state);
                }

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = SpacetimeService.global.SubscriptionBuilder()
                    .Subscribe(new[]
                    {
                        $"SELECT * FROM chat_channel_permission_state WHERE chat_channel_entity_id = {Props.entityId}"
                    });
            }
            void IPropsListener<ChannelItemProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var container = InteractableSimpleContainer.Create(
                    action: Sappy.Inspect,
                    disabled: Props.entityId <= 0,
                    content: Div.Create(
                        className: new ClassName
                        {
                            "chat-channel-item",
                            "justify-content-center"
                        },
                        children: Props.entityId > 0
                            ? new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "justify-content-between"
                                    },
                                    children: new Children
                                    {
                                        // TODO: RTLs
                                    }),
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "align-items-center",
                                        "p-4"
                                    },
                                    gap: 4,
                                    children: new Children
                                    {
                                        VStack.Create(
                                            className: "flex-grow-1",
                                            gap: 2,
                                            children: new Children
                                            {
                                                H6.Create(className: ChatArea.GlobalState.GetChannelTextClass(Props.slotIndex), text: Props.name),
                                                IconLabel.Create(className: "alpha-50", icon: Props.rank.GetIcon(), label: Props.rank.GetName())
                                            }),
                                        State.membersCount > 0
                                            ? P.Create(className: "alpha-70", text: $"{{0}} / {{1}}|~{State.membersCount}|~{Channels.MAX_MEMBERS_PER_CHAT_CHANNELS}")
                                            : LoadingSpinner.Create()
                                    })
                            }
                            : H6.Create(
                                className: new ClassName
                                {
                                    "text-middle-center",
                                    "alpha-50"
                                },
                                text: "Empty")));

                if (Props.entityId <= 0)
                {
                    return container;
                }

                return SimpleContextual.Create(
                    entries: new RishList<ContextualEntry>
                    {
                        new()
                        {
                            label = "Inspect",
                            action = Sappy.Inspect
                        },
                        new()
                        {
                            label = "Leave",
                            action = Sappy.Leave,
                            disabled = Props.rank == ChatChannelPermission.Owner,
                            tooltip = Props.rank == ChatChannelPermission.Owner ? "You can't leave a channel you're the owner of." : null
                        }
                    },
                    content: container);
            }

            [SapTarget]
            private void Inspect() => InspectAction(Props.entityId);
            [SapTarget]
            private void Leave() => LeaveAction(Props.entityId);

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
        }

        [RishValueType]
        public struct ChannelItemProps
        {
            public ulong entityId;
            public RishString name;
            public ChatChannelPermission rank;
            public int slotIndex;

            public Action<ulong> inspectAction;
            public Action<ulong> leaveAction;
        }

        [RishValueType]
        public struct ChannelItemState
        {
            public RishString description;
            public int membersCount;
        }
    }
}