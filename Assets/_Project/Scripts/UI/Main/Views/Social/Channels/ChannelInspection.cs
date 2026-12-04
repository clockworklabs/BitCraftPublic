using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BitCraft.Global;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class ChannelInspection : RishElement<ChannelInspectionProps, ChannelInspectionState>, IMountingListener, IPropsListener
        {
            private static SubscriptionHandle Subscription { get; set; }

            private CountdownId LazyCountdown { get; set; }
            private Task<ChatChannelState[]> CollisionSearchTask { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                LazyCountdown.Stop();
                CollisionSearchTask = null;

                if (Subscription != null && Subscription.IsActive)
                {
                    Subscription.Unsubscribe();
                }
                Subscription = null;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.entityId <= 0) return;

                Setup(SpacetimeService.global.Db.ChatChannelState.EntityId.Find(Props.entityId));
                foreach (var state in SpacetimeService.global.Db.ChatChannelPermissionState.ChatChannelEntityId.Filter(Props.entityId))
                {
                    ChatChannelPermissionState_OnInsert(null, state);
                }

                SpacetimeService.global.Db.ChatChannelState.OnInsert += ChatChannelState_OnInsert;
                SpacetimeService.global.Db.ChatChannelState.OnDelete += ChatChannelState_OnDelete;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate += ChatChannelState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert += ChatChannelPermissionState_OnInsert;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete += ChatChannelPermissionState_OnDelete;
                SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate += ChatChannelPermissionState_OnUpdate;

                Subscription = SpacetimeService.global.SubscriptionBuilder()
                    .Subscribe(new[]
                    {
                        $"SELECT * FROM chat_channel_state WHERE entity_id = {Props.entityId}",
                        $"SELECT * FROM chat_channel_permission_state WHERE chat_channel_entity_id = {Props.entityId}",
                        $"SELECT player_username_state.* FROM player_username_state JOIN chat_channel_permission_state ON player_username_state.entity_id = chat_channel_permission_state.player_entity_id WHERE chat_channel_permission_state.chat_channel_entity_id = {Props.entityId}",
                    });
            }
            void IPropsListener.PropsWillChange()
            {
                if (Props.entityId > 0)
                {
                    if (Subscription != null && Subscription.IsActive)
                    {
                        Subscription.Unsubscribe();
                    }
                    Subscription = null;

                    SpacetimeService.global.Db.ChatChannelState.OnInsert -= ChatChannelState_OnInsert;
                    SpacetimeService.global.Db.ChatChannelState.OnDelete -= ChatChannelState_OnDelete;
                    SpacetimeService.global.Db.ChatChannelState.OnUpdate -= ChatChannelState_OnUpdate;
                    SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert -= ChatChannelPermissionState_OnInsert;
                    SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete -= ChatChannelPermissionState_OnDelete;
                    SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate -= ChatChannelPermissionState_OnUpdate;
                }
            }

            protected override Element Render()
            {
                var visibilityInfo = Info.Create(
                    side: Info.TooltipSide.Right,
                    tooltipContent: VStack.Create(
                        className: "text-left",
                        gap: 3,
                        children: new Children
                        {
                            H6.Create(text: "Visibility"),
                            VStack.Create(
                                key: 1,
                                gap: 1,
                                children: new Children
                                {
                                    P.Create(text: "Unlisted"),
                                    P.Create(className: "alpha-70", text: "Unlisted channels are private and invite-only.")
                                }),
                            VStack.Create(
                                key: 2,
                                gap: 1,
                                children: new Children
                                {
                                    P.Create(text: "Controlled"),
                                    P.Create(className: "alpha-70", text: "Players can request access to controlled channels.")
                                }),
                            VStack.Create(
                                key: 3,
                                gap: 1,
                                children: new Children
                                {
                                    P.Create(text: "Public"),
                                    P.Create(className: "alpha-70", text: "Public channels are freely joined.")
                                })
                        }));

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(action: SappyProps.GoBack, icon: BasicIcons.ChevronLeft),
                                H4.Create(text: Props.entityId > 0 ? State.stateName : "New Channel")
                            }),
                        Props.entityId <= 0 || (!State.name.IsEmpty && State.owner > 0)
                            ? new Children
                            {
                                VScrollView.Create(
                                    className: "flex-grow-1",
                                    gap: 2,
                                    children: new Children
                                    {
                                        SimpleContainer.Create(
                                            key: 1,
                                            className: "p-4",
                                            content: Props.entityId <= 0 || State.localPlayerRank == ChatChannelPermission.Owner
                                                ? VStack.Create(
                                                    gap: 4,
                                                    children: new Children
                                                    {
                                                        HStack.Create(
                                                            className: new ClassName
                                                            {
                                                                "align-items-center",
                                                                "themed",
                                                                "text-gold"
                                                            },
                                                            gap: 2,
                                                            children: new Children
                                                            {
                                                                Icon.Create(size: 3, symbol: BasicIcons.Cog),
                                                                H4.Create(className: "flex-grow-1", text: "Channel Settings"),
                                                                visibilityInfo
                                                            }),
                                                        VStack.Create(
                                                            gap: 2,
                                                            children: new Children
                                                            {
                                                                VStack.Create(
                                                                    gap: 1,
                                                                    children: new Children
                                                                    {
                                                                        HStack.Create(
                                                                            key: 1,
                                                                            className: "align-items-center",
                                                                            gap: 3,
                                                                            children: new Children
                                                                            {
                                                                                P.Create(text: "Name"),
                                                                                FlexibleRTL.Create(className: "flex-grow-1"),
                                                                                TextInput.Create(
                                                                                    className: "settings-text-input",
                                                                                    value: State.name,
                                                                                    onChange: Sappy.SetName,
                                                                                    invalid: State.invalidName || State.nameCollision,
                                                                                    maxLength: 35,
                                                                                    updateOnEveryKeystroke: true)
                                                                            }),
                                                                        State.nameCollision ? P.Create(className: "text-red", text: "This name is already taken") : Element.Null
                                                                    }),
                                                                HStack.Create(
                                                                    key: 2,
                                                                    className: "align-items-center",
                                                                    gap: 3,
                                                                    children: new Children
                                                                    {
                                                                        P.Create(text: "Visibility"),
                                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                                        VisibilityDropdown.Create(
                                                                            className: "settings-dropdown",
                                                                            value: State.visibility,
                                                                            onChange: SappyState.SetVisibility)
                                                                    }),
                                                                HStack.Create(
                                                                    key: 3,
                                                                    className: "align-items-center",
                                                                    gap: 3,
                                                                    children: new Children
                                                                    {
                                                                        P.Create(text: "Description"),
                                                                        TextInput.Create(
                                                                            className: "flex-grow-1",
                                                                            value: State.description,
                                                                            onChange: Sappy.SetDescription,
                                                                            updateOnEveryKeystroke: true)
                                                                    })
                                                            })
                                                    })
                                                : VStack.Create(
                                                    gap: 2,
                                                    children: new Children
                                                    {
                                                        Div.Create(className: "align-self-end", children: visibilityInfo),
                                                        P.Create(text: State.stateDescription),
                                                        HStack.Create(
                                                            className: "align-items-center",
                                                            gap: 3,
                                                            children: new Children
                                                            {
                                                                P.Create(text: "Visibility"),
                                                                FlexibleRTL.Create(className: "flex-grow-1"),
                                                                P.Create(text: State.stateVisibility.GetName())
                                                            })
                                                    })),
                                        Props.entityId > 0
                                            ? SimpleContainer.Create(
                                                key: 2,
                                                className: "p-4",
                                                content: VStack.Create(
                                                    gap: 4,
                                                    children: new Children
                                                    {
                                                        HStack.Create(
                                                            className: new ClassName
                                                            {
                                                                "align-items-center",
                                                                "themed",
                                                                "text-gold"
                                                            },
                                                            gap: 2,
                                                            children: new Children
                                                            {
                                                                Icon.Create(size: 3, symbol: BasicIcons.Wave),
                                                                H4.Create(className: "flex-grow-1", text: "Permissions"),
                                                                State.localPlayerRank is ChatChannelPermission.Owner or ChatChannelPermission.Officer
                                                                    ? SmallButton.Create(
                                                                        action: Sappy.StartInvite,
                                                                        icon: BasicIcons.Plus,
                                                                        label: "Invite Member",
                                                                        type: SmallButton.Type.Secondary)
                                                                    : Element.Null,
                                                                Info.Create(
                                                                    side: Info.TooltipSide.Right,
                                                                    tooltipContent: VStack.Create(
                                                                        className: "text-left",
                                                                        gap: 3,
                                                                        children: new Children
                                                                        {
                                                                            H6.Create(text: "Permissions"),
                                                                            VStack.Create(
                                                                                key: 1,
                                                                                gap: 1,
                                                                                children: new Children
                                                                                {
                                                                                    P.Create(text: "Owner"),
                                                                                    P.Create(className: "alpha-70", text: "The owner can edit the channel details plus manage its members.")
                                                                                }),
                                                                            VStack.Create(
                                                                                key: 2,
                                                                                gap: 1,
                                                                                children: new Children
                                                                                {
                                                                                    P.Create(text: "Officer"),
                                                                                    P.Create(className: "alpha-70", text: "Officers can manage its members.")
                                                                                }),
                                                                            VStack.Create(
                                                                                key: 3,
                                                                                gap: 1,
                                                                                children: new Children
                                                                                {
                                                                                    P.Create(text: "Members"),
                                                                                    P.Create(className: "alpha-70", text: "All members can send messages.")
                                                                                })
                                                                        }))
                                                            }),
                                                        ChannelMembersGroup.Create(
                                                            rank: ChatChannelPermission.Owner,
                                                            entityIds: State.owner,
                                                            localPlayerRank: State.localPlayerRank,
                                                            channelEntityId: Props.entityId),
                                                        State.officers.Count > 0
                                                            ? ChannelMembersGroup.Create(
                                                                rank: ChatChannelPermission.Officer,
                                                                entityIds: State.officers,
                                                                localPlayerRank: State.localPlayerRank,
                                                                channelEntityId: Props.entityId)
                                                            : Element.Null,
                                                        State.members.Count > 0
                                                            ? ChannelMembersGroup.Create(
                                                                rank: ChatChannelPermission.Member,
                                                                entityIds: State.members,
                                                                localPlayerRank: State.localPlayerRank,
                                                                channelEntityId: Props.entityId)
                                                            : Element.Null,
                                                        State.localPlayerRank is ChatChannelPermission.Owner or ChatChannelPermission.Officer
                                                            ? new Children {
                                                                State.requestedAccess.Count > 0
                                                                    ? ChannelMembersGroup.Create(
                                                                        rank: ChatChannelPermission.AccessRequested,
                                                                        entityIds: State.requestedAccess,
                                                                        localPlayerRank: State.localPlayerRank,
                                                                        channelEntityId: Props.entityId)
                                                                    : Element.Null,
                                                                State.pendingInvites.Count > 0
                                                                    ? ChannelMembersGroup.Create(
                                                                        rank: ChatChannelPermission.PendingInvitation,
                                                                        entityIds: State.pendingInvites,
                                                                        localPlayerRank: State.localPlayerRank,
                                                                        channelEntityId: Props.entityId)
                                                                    : Element.Null,
                                                                State.banned.Count > 0
                                                                    ? ChannelMembersGroup.Create(
                                                                        rank: ChatChannelPermission.Banned,
                                                                        entityIds: State.banned,
                                                                        localPlayerRank: State.localPlayerRank,
                                                                        channelEntityId: Props.entityId)
                                                                    : Element.Null
                                                            }
                                                            : Element.Null,
                                                    }))
                                            : Element.Null,
                                    }),
                                Props.entityId <= 0
                                    ? SmallButton.Create(action: Sappy.CreateChannel, label: "Create Channel", disabled: State.invalidName || State.searchingForCollision || State.nameCollision)
                                    : VStack.Create(
                                        gap: 1,
                                        children: new Children
                                        {
                                            SmallButton.Create(action: Sappy.StartLeaveChannel, label: State.localPlayerRank == ChatChannelPermission.Owner ? "Delete Channel" : "Leave Channel", type: SmallButton.Type.Secondary),
                                            State.localPlayerRank == ChatChannelPermission.Owner && State.isDirty
                                                ? SmallButton.Create(action: Sappy.UpdateChannel, label: "Update Channel", disabled: State.invalidName || State.searchingForCollision || State.nameCollision)
                                                : Element.Null,
                                        })
                            }
                            : Div.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "align-items-center",
                                    "justify-content-center"
                                },
                                children: new Children
                                {
                                    LoadingSpinner.Create(),
                                    H5.Create(className: "text-center", text: "Loading...")
                                })
                    });
            }

            [SapTarget]
            private void CreateChannel()
            {
                SpacetimeService.global.Reducers.CreateChatChannel(name: State.name, description: State.description, visibility: State.visibility);

                GoBack();
            }

            [SapTarget]
            private void UpdateChannel()
            {
                SpacetimeService.global.Reducers.EditChatChannel(entityId: Props.entityId, name: State.name, description: State.description, visibility: State.visibility);

                GoBack();
            }

            [SapTarget]
            private void StartLeaveChannel()
            {
                if (Props.entityId <= 0) return;

                using (ManagedContext.New())
                {
                    OnOverlay(State.localPlayerRank is ChatChannelPermission.Owner
                        ? DeleteChannelOverlay.Create(entityId: Props.entityId, close: Sappy.CloseOverlayAndBack)
                        : LeaveChannelOverlay.Create(entityId: Props.entityId, close: Sappy.CloseOverlayAndBack));
                }
            }

            [SapTarget]
            private void StartInvite()
            {
                if (Props.entityId <= 0) return;

                using (ManagedContext.New())
                {
                    OnOverlay(InviteMemberOverlay.Create(entityId: Props.entityId, close: Sappy.CloseOverlay));
                }
            }

            [SapTarget]
            private void CloseOverlay() => OnOverlay(Element.Null);

            [SapTarget]
            private void CloseOverlayAndBack()
            {
                OnOverlay(Element.Null);
                GoBack();
            }

            [SapTarget]
            private void SetName(string v)
            {
                SetName((RishString)v);
                SetInvalidName(string.IsNullOrWhiteSpace(v) || !Regex.Match(v, @"^[\p{L}\p{N}\s]+$").Success);

                CollisionSearchTask = null;
                SetSearchingForCollision(true);

                LazyCountdown.Stop();
                LazyCountdown = DoMotion.Countdown(SearchBar.LazyTime, Sappy.CheckForCollision);
            }
            [SapTarget]
            private void SetDescription(string v) => SetDescription((RishString)v);

            [SapTarget]
            private void CheckForCollision()
            {
                SetSearchingForCollision(false);
                SetNameCollision(false);
                if (State.invalidName) return;
                var lowercaseName = State.name.ToLowerInvariant();
                if (string.Equals(lowercaseName, State.stateName.ToLowerInvariant())) return;
                SetSearchingForCollision(true);
                var otherChannel = SpacetimeService.global.Db.ChatChannelState.LowercaseName.Filter(lowercaseName).FirstOrDefault();
                if (otherChannel != null)
                {
                    OnCollision(otherChannel);
                }
                else
                {
                    CollisionSearchTask = SpacetimeService.global.Db.ChatChannelState.RemoteQuery($"WHERE lowercase_name = '{lowercaseName}'");
                    CollisionSearchTask.ContinueWith(OnCollisionResult);
                }
            }

            private void OnCollisionResult(Task<ChatChannelState[]> task)
            {
                if (CollisionSearchTask == null || CollisionSearchTask.Id != task.Id) return;
                CollisionSearchTask = null;
                var otherChannel = task.Result.FirstOrDefault();
                OnCollision(otherChannel);
            }

            private void OnCollision(ChatChannelState state)
            {
                SetSearchingForCollision(false);
                SetNameCollision(state != null);
            }

            private void ChatChannelState_OnInsert(EventContext context, ChatChannelState row)
            {
                if (row.EntityId != Props.entityId) return;

                Setup(row);
            }
            private void ChatChannelState_OnDelete(EventContext context, ChatChannelState row)
            {
                if (row.EntityId != Props.entityId) return;

                Setup(null);
            }
            private void ChatChannelState_OnUpdate(EventContext context, ChatChannelState oldRow, ChatChannelState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void ChatChannelPermissionState_OnInsert(EventContext context, ChatChannelPermissionState row)
            {
                if (row.ChatChannelEntityId != Props.entityId) return;

                var rank = (ChatChannelPermission)row.Rank;
                var playerEntityId = row.PlayerEntityId;

                switch (rank)
                {
                    case ChatChannelPermission.PendingInvitation:
                        using (ManagedContext.New())
                        {
                            if (AddTo(playerEntityId, State.pendingInvites, out var result))
                            {
                                SetPendingInvites(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.AccessRequested:
                        using (ManagedContext.New())
                        {
                            if (AddTo(playerEntityId, State.requestedAccess, out var result))
                            {
                                SetRequestedAccess(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Member:
                        using (ManagedContext.New())
                        {
                            if (AddTo(playerEntityId, State.members, out var result))
                            {
                                SetMembers(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Officer:
                        using (ManagedContext.New())
                        {
                            if (AddTo(playerEntityId, State.officers, out var result))
                            {
                                SetOfficers(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Banned:
                        using (ManagedContext.New())
                        {
                            if (AddTo(playerEntityId, State.banned, out var result))
                            {
                                SetBanned(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Owner:
                        SetOwner(playerEntityId);
                        break;
                }

                if (playerEntityId == Player.LocalEntityId)
                {
                    SetupLocalPlayerRank(row);
                }
            }
            private void ChatChannelPermissionState_OnDelete(EventContext context, ChatChannelPermissionState row)
            {
                if (row.ChatChannelEntityId != Props.entityId) return;

                var rank = (ChatChannelPermission)row.Rank;
                var playerEntityId = row.PlayerEntityId;

                switch (rank)
                {
                    case ChatChannelPermission.PendingInvitation:
                        using (ManagedContext.New())
                        {
                            if (RemoveFrom(playerEntityId, State.pendingInvites, out var result))
                            {
                                SetPendingInvites(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.AccessRequested:
                        using (ManagedContext.New())
                        {
                            if (RemoveFrom(playerEntityId, State.requestedAccess, out var result))
                            {
                                SetRequestedAccess(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Member:
                        using (ManagedContext.New())
                        {
                            if (RemoveFrom(playerEntityId, State.members, out var result))
                            {
                                SetMembers(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Officer:
                        using (ManagedContext.New())
                        {
                            if (RemoveFrom(playerEntityId, State.officers, out var result))
                            {
                                SetOfficers(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Banned:
                        using (ManagedContext.New())
                        {
                            if (RemoveFrom(playerEntityId, State.banned, out var result))
                            {
                                SetBanned(result);
                            }
                        }
                        break;
                    case ChatChannelPermission.Owner:
                        SetOwner(0);
                        break;
                }

                if (playerEntityId == Player.LocalEntityId)
                {
                    SetupLocalPlayerRank(null);
                }
            }
            private void ChatChannelPermissionState_OnUpdate(EventContext context, ChatChannelPermissionState oldRow, ChatChannelPermissionState newRow)
            {
                ChatChannelPermissionState_OnDelete(context, oldRow);
                ChatChannelPermissionState_OnInsert(context, newRow);
            }

            [RequiresManagedContext]
            private bool AddTo(ulong entityId, RishList<ulong> list, out RishList<ulong> result)
            {
                result = new RishList<ulong>();
                foreach (var item in list)
                {
                    if (entityId == item)
                    {
                        result = list;
                        return false;
                    }

                    result.Add(item);
                }
                result.Add(entityId);

                return true;
            }

            [RequiresManagedContext]
            private bool RemoveFrom(ulong entityId, RishList<ulong> list, out RishList<ulong> result)
            {
                result = new RishList<ulong>();
                foreach (var item in list)
                {
                    if (entityId == item) continue;
                    result.Add(item);
                }

                return result.Count < list.Count;
            }

            private void Setup(ChatChannelState state)
            {
                SetStateName(state?.Name);
                SetStateDescription(state?.Description);
                SetStateVisibility(state?.Visibility ?? ChatChannelVisibility.Unlisted);
                SetName(State.stateName);
                SetDescription(State.stateDescription);
                SetVisibility(State.stateVisibility);
            }
            private void SetupLocalPlayerRank(ChatChannelPermissionState state) => SetLocalPlayerRank(state != null ? (ChatChannelPermission)state.Rank : null);
        }

        [RishValueType]
        public struct ChannelInspectionProps
        {
            public ulong entityId;

            public Action<Element> onOverlay;
            public Action goBack;
        }

        [RishValueType]
        public struct ChannelInspectionState
        {
            public RishString stateName;
            public RishString stateDescription;
            public ChatChannelVisibility stateVisibility;

            public bool invalidName;
            public bool searchingForCollision;
            public bool nameCollision;

            public ChatChannelPermission? localPlayerRank;

            public RishString name;
            public RishString description;
            public ChatChannelVisibility visibility;

            public RishList<ulong> pendingInvites;
            public RishList<ulong> requestedAccess;
            public RishList<ulong> members;
            public RishList<ulong> officers;
            public RishList<ulong> banned;
            public ulong owner;

            public bool isDirty => stateVisibility != visibility || stateName != name || stateDescription != description;
        }
    }
}