using System;
using System.Linq;
using BitCraft.Global;
using C5;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class JoinTabContent : RishElement<JoinTabContentProps, JoinTabContentState>, IMountingListener
        {
            private static SubscriptionHandle Subscription { get; set; }

            private static HashSet<ulong> Members { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.ChatChannelState.OnInsert += ChatChannelState_OnInsert;
                SpacetimeService.global.Db.ChatChannelState.OnDelete += ChatChannelState_OnDelete;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate += ChatChannelState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert += ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete += ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate += ChatChannelPermissionState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.ChatChannelState.OnInsert -= ChatChannelState_OnInsert;
                SpacetimeService.global.Db.ChatChannelState.OnDelete -= ChatChannelState_OnDelete;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate -= ChatChannelState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert -= ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete -= ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate -= ChatChannelPermissionState_OnUpdate;

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = null;
            }

            protected override Element Render()
            {
                var valid = State.channelVisibility != ChatChannelVisibility.Unlisted && !State.loading && !State.searchText.IsEmpty && State.channelEntityId > 0;
                var invalid = !State.loading && !State.searchText.IsEmpty && (State.channelEntityId <= 0 || State.channelVisibility == ChatChannelVisibility.Unlisted);

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                SearchBar.Create(
                                    placeholder: "Search channel names",
                                    value: State.searchText,
                                    invalid: invalid,
                                    autoFocus: true,
                                    onChange: Sappy.Search),
                                State.loading
                                    ? Div.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "justify-content-center",
                                            "align-items-center"
                                        },
                                        children: LoadingSpinner.Create())
                                    : Element.Null,
                                invalid
                                    ? P.Create(className: "text-red", text: $"No channel named {{0}} found.|~{State.searchText}")
                                    : Element.Null,
                                valid
                                    ? ComplexContainer.Create(
                                        content: VStack.Create(
                                            className: "p-5",
                                            gap: 2,
                                            children: new Children
                                            {
                                                HStack.Create(
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        H6.Create(text: State.channelName),
                                                        P.Create(className: "alpha-70", text: $"{{0}} / {{1}}|~{State.membersCount}|~{Channels.MAX_MEMBERS_PER_CHAT_CHANNELS}")
                                                    }),
                                                P.Create(className: "text-ellipsis", text: State.channelDescription)
                                            }))
                                    : Element.Null,
                                Props.emptySlots <= 0
                                    ? P.Create(className: "text-red", text: "Channel slots full.")
                                    : Element.Null,
                            }),
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: Sappy.Join,
                                    label: "Join",
                                    disabled: Props.emptySlots <= 0 || State.loading || State.searchText.IsEmpty || invalid || State.membersCount >= Channels.MAX_MEMBERS_PER_CHAT_CHANNELS),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: SappyProps.Close,
                                    label: "Cancel",
                                    type: SmallButton.Type.Secondary)
                            })
                    });
            }

            [SapTarget]
            private void Search(string v)
            {
                SetSearchText(v);
                SetLoading(true);

                var lower = $"{v.ToLowerInvariant()}";

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = SpacetimeService.global.SubscriptionBuilder().OnApplied(Sappy.ClearLoading)
                    .Subscribe(new[]
                    {
                        $"SELECT * FROM chat_channel_state WHERE lowercase_name = '{lower}'",
                        $"SELECT chat_channel_permission_state.* FROM chat_channel_permission_state JOIN chat_channel_state ON chat_channel_permission_state.chat_channel_entity_id == chat_channel_state.entity_id WHERE chat_channel_state.lowercase_name = '{lower}'"
                    });

                Setup(SpacetimeService.global.Db.ChatChannelState.LowercaseName.Filter(lower).FirstOrDefault());
            }

            [SapTarget]
            private void Join()
            {
                SpacetimeService.global.Reducers.JoinChatChannel(State.channelEntityId);
                Close();
            }

            private void ChatChannelState_OnInsert(EventContext context, ChatChannelState row)
            {
                if (row.LowercaseName != State.searchText.ToLowerInvariant()) return;
                Setup(row);
            }
            private void ChatChannelState_OnDelete(EventContext context, ChatChannelState row)
            {
                if (row.EntityId != State.channelEntityId) return;
                Setup(null);
            }
            private void ChatChannelState_OnUpdate(EventContext context, ChatChannelState oldRow, ChatChannelState newRow)
            {
                if (newRow.EntityId != State.channelEntityId) return;
                Setup(newRow);
            }
            private void ChatChannelPermissionState_OnInsert(EventContext context, ChatChannelPermissionState row)
            {
                if (row.ChatChannelEntityId != State.channelEntityId) return;
                var rank = (ChatChannelPermission)row.Rank;
                if (rank is ChatChannelPermission.Banned or ChatChannelPermission.AccessRequested) return;
                if (!Members.Add(row.PlayerEntityId)) return;
                SetMembersCount(Members.Count);
            }
            private void ChatChannelPermissionState_OnDelete(EventContext context, ChatChannelPermissionState row)
            {
                if (row.ChatChannelEntityId != State.channelEntityId) return;
                var rank = (ChatChannelPermission)row.Rank;
                if (rank is ChatChannelPermission.Banned or ChatChannelPermission.AccessRequested) return;
                if (!Members.Remove(row.PlayerEntityId)) return;
                SetMembersCount(Members.Count);
            }
            private void ChatChannelPermissionState_OnUpdate(EventContext context, ChatChannelPermissionState oldRow, ChatChannelPermissionState newRow)
            {
                ChatChannelPermissionState_OnDelete(context, oldRow);
                ChatChannelPermissionState_OnInsert(context, newRow);
            }

            private void Setup(ChatChannelState state)
            {
                SetChannelEntityId(state?.EntityId ?? 0);
                SetChannelName(state?.Name);
                SetChannelDescription(state?.Description);
                SetChannelVisibility(state?.Visibility ?? ChatChannelVisibility.Unlisted);

                Members.Clear();
                SetMembersCount(0);
                if (state != null)
                {
                    foreach (var permissionState in SpacetimeService.global.Db.ChatChannelPermissionState.ChatChannelEntityId.Filter(state.EntityId))
                    {
                        ChatChannelPermissionState_OnInsert(null, permissionState);
                    }
                }
            }

            [SapTarget]
            private void ClearLoading(SubscriptionEventContext ctx) => SetLoading(false);
        }

        [RishValueType]
        public struct JoinTabContentProps
        {
            public int emptySlots;
            public Action close;
        }

        [RishValueType]
        public struct JoinTabContentState
        {
            public RishString searchText;
            public ulong channelEntityId;
            public string channelName;
            public string channelDescription;
            public ChatChannelVisibility channelVisibility;
            public int membersCount;
            public bool loading;
        }
    }
}