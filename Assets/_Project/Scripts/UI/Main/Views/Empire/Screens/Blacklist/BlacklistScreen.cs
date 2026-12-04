using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class BlacklistScreen : RishElement<BlacklistScreenProps, BlacklistScreenState>, IMountingListener, IPropsListener<BlacklistScreenProps>
        {
            private Global.SubscriptionHandle subscription;
            private bool mounted;
            private int subscriptionVersion;
            private int overlayVersion;
            private bool overlayOpen;

            void IMountingListener.ElementDidMount()
            {
                mounted = true;
                SetLoading(true);
                SpacetimeService.global.Db.EmpireBlacklistState.OnInsert += OnEntryChanged;
                SpacetimeService.global.Db.EmpireBlacklistState.OnDelete += OnEntryChanged;
            }

            void IPropsListener<BlacklistScreenProps>.PropsWillChange() { }

            void IPropsListener<BlacklistScreenProps>.PropsDidChange(BlacklistScreenProps? previous)
            {
                if (previous.HasValue && previous.Value.empireEntityId == Props.empireEntityId) return;
                if (subscription?.IsActive == true) subscription.Unsubscribe();
                CloseOverlay();
                var version = ++subscriptionVersion;
                SetLoading(true);
                SetError(string.Empty);
                Global.SubscriptionHandle handle = null;
                handle = SpacetimeService.global.SubscriptionBuilder()
                    .OnApplied(_ =>
                    {
                        if (!mounted || version != subscriptionVersion)
                        {
                            handle?.Unsubscribe();
                            return;
                        }

                        SetLoading(false);
                        Refresh();
                    })
                    .OnError((_, exception) =>
                    {
                        if (!mounted || version != subscriptionVersion) return;
                        SetLoading(false);
                        SetError(exception.Message);
                    })
                    .Subscribe(new[] { $"SELECT * FROM empire_blacklist_state WHERE empire_entity_id = {Props.empireEntityId}", $"SELECT player_username_state.* FROM player_username_state JOIN empire_blacklist_state ON player_username_state.entity_id = empire_blacklist_state.player_entity_id WHERE empire_blacklist_state.empire_entity_id = {Props.empireEntityId}" });
                subscription = handle;
            }

            void IMountingListener.ElementWillUnmount()
            {
                mounted = false;
                ++subscriptionVersion;
                CloseOverlay();
                if (subscription?.IsActive == true) subscription.Unsubscribe();
                SpacetimeService.global.Db.EmpireBlacklistState.OnInsert -= OnEntryChanged;
                SpacetimeService.global.Db.EmpireBlacklistState.OnDelete -= OnEntryChanged;
            }

            protected override Element Render()
            {
                var players = new Children();
                for (int i = 0; i < State.playerIds.Count; i++)
                {
                    var playerId = State.playerIds[i];
                    players.Add(HStack.Create(
                                    key: playerId,
                                    className: new ClassName
                                    {
                                        "empire-blacklist-item",
                                        "align-items-center"
                                    },
                                    gap: 3,
                                    children: new Children
                                    {
                                        P.Create(className: "flex-grow-1", text: State.usernames[i], skipI18N: true),
                                        SimpleTooltip.Create(
                                            text: "Unblock",
                                            showTip: true,
                                            content: SmallButton.Create(icon: BasicIcons.Cross, action: () => Remove(playerId)))
                                    }));
                }

                return EmpireScreen.Create(
                    tab: Tab.Blacklist,
                    content: VStack.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        children: new Children
                        {
                            SimpleContainer.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "p-4"
                                },
                                content: VStack.Create(
                                    className: "flex-grow-1",
                                    gap: 3,
                                    children: new Children
                                    {
                                        !State.error.IsEmpty ? P.Create(className: "text-red", text: State.error, skipI18N: true) : Element.Null,
                                        State.loading
                                            ? P.Create(text: "Loading...")
                                            : players.Count == 0
                                                ? P.Create(text: "No players are blocked.")
                                                : VScrollView.Create(
                                                    className: "flex-grow-1",
                                                    children: FixedGrid.Create(
                                                        className: "flex-grow-1",
                                                        gapHorizontal: 6,
                                                        gapVertical: 2,
                                                        maxColumns: 2,
                                                        classNameHorizontal: "flex-grow-1",
                                                        children: players))
                                    })),
                            SmallButton.Create(label: "Block player", disabled: State.loading, action: OpenOverlay)
                        }));
            }

            private void Refresh()
            {
                if (!mounted) return;
                using (ManagedContext.New())
                {
                    var playerIds = new RishList<ulong>();
                    var usernames = new RishList<RishString>();
                    var sorted = SpacetimeService.global.Db.EmpireBlacklistState.EmpireEntityId.Filter(Props.empireEntityId)
                        .Select(entry => new
                        {
                            entry.PlayerEntityId,
                            Name = SpacetimeService.global.Db.PlayerUsernameState.EntityId.Find(entry.PlayerEntityId)?.CensoredUsername
                                   ?? entry.PlayerEntityId.ToString()
                        })
                        .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(entry => entry.PlayerEntityId);
                    foreach (var entry in sorted)
                    {
                        playerIds.Add(entry.PlayerEntityId);
                        usernames.Add(entry.Name);
                    }

                    SetPlayerIds(playerIds);
                    SetUsernames(usernames);
                }
            }

            private void OnEntryChanged(Global.EventContext ctx, Global.EmpireBlacklistState row)
            {
                if (row.EmpireEntityId == Props.empireEntityId) Refresh();
            }

            private void OpenOverlay()
            {
                if (State.loading || overlayOpen) return;
                var version = ++overlayVersion;
                overlayOpen = true;
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = BlacklistPlayerOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            closeAction: () =>
                            {
                                if (mounted && version == overlayVersion) CloseOverlay();
                            })
                    });
                }
            }

            private void CloseOverlay()
            {
                if (!overlayOpen) return;
                overlayOpen = false;
                ++overlayVersion;
                Props.overlayChangedAction?.Invoke(Element.Null);
            }

            private void Remove(ulong playerId)
            {
                SetError(string.Empty);
                SpacetimeService.global.Reducers.EmpireBlacklistRemove(Props.empireEntityId, playerId);
            }
        }

        [RishValueType]
        public struct BlacklistScreenProps
        {
            public ulong empireEntityId;
            [IgnoreComparison] public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct BlacklistScreenState
        {
            public RishList<ulong> playerIds;
            public RishList<RishString> usernames;
            public bool loading;
            public RishString error;
        }
    }
}