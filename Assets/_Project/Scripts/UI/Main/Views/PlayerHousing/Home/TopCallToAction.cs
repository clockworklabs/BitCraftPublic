using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class TopCallToAction : RishElement<TopCallToActionProps, TopCallToActionState>, IMountingListener, IPropsListener<TopCallToActionProps>
        {
            private CountdownId RelocatingCountdown { get; set; }

            private const int DeedId = 1008780724; // TODO: This should not be hardcoded and we should search for it

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert += PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete += PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate += PlayerHousingState_OnUpdate;
                SpacetimeService.conn.Db.PermissionState.OnInsert += PermissionState_OnInsert;
                SpacetimeService.conn.Db.PermissionState.OnDelete += PermissionState_OnDelete;
                SpacetimeService.conn.Db.PermissionState.OnUpdate += PermissionState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnInsert += PlayerHousingEvictPlayerTimer_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnDelete += PlayerHousingEvictPlayerTimer_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnUpdate += PlayerHousingEvictPlayerTimer_OnUpdate;

                Setup(PlayerUsernameState.Get(Player.LocalEntityId));
                Setup(PlayerHousingState.Get(Player.LocalEntityId));
                Setup(PlayerHousingEvictPlayerTimer.GetByPlayer(Player.LocalEntityId));
                SetupVisitorRequestsCount();
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert -= PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete -= PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate -= PlayerHousingState_OnUpdate;
                SpacetimeService.conn.Db.PermissionState.OnInsert -= PermissionState_OnInsert;
                SpacetimeService.conn.Db.PermissionState.OnDelete -= PermissionState_OnDelete;
                SpacetimeService.conn.Db.PermissionState.OnUpdate -= PermissionState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnInsert -= PlayerHousingEvictPlayerTimer_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnDelete -= PlayerHousingEvictPlayerTimer_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnUpdate -= PlayerHousingEvictPlayerTimer_OnUpdate;

                RelocatingCountdown.Stop();
            }

            void IPropsListener<TopCallToActionProps>.PropsDidChange(TopCallToActionProps? prev)
            {
                if (!Props.isHouseEntrance)
                {
                    SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate += KnowledgeSecondaryState_OnUpdate;
                    Setup(KnowledgeSecondaryState.Get(Player.LocalEntityId));
                }
            }
            void IPropsListener<TopCallToActionProps>.PropsWillChange()
            {
                if (!Props.isHouseEntrance)
                {
                    SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate -= KnowledgeSecondaryState_OnUpdate;
                }
            }

            protected override Element Render() => VStack.Create(
                gap: 3,
                children: new Children
                {
                    Props.isHouseEntrance || Props.slotsAvailable
                        ? HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                H4.Create(
                                    className: "flex-grow-1",
                                    text: Props.isHouseEntrance
                                        ? State.isRelocating
                                            ? "Relocating"
                                            : "Your House"
                                        : "Move In"),
                                Props.isHouseEntrance && State.visitorRequestsCount > 0
                                    ? SmallButton.Create(action: NavigateToVisitorRequests, label: $"Requests ({{0}})|~{State.visitorRequestsCount}", type: SmallButton.Type.Secondary)
                                    : Element.Null,
                                Props.isHouseEntrance
                                    ? SmallButton.Create(action: NavigateToPermissions, label: "Edit Permissions", type: SmallButton.Type.Secondary)
                                    : Element.Null
                            })
                        : Element.Null,
                    ComplexContainer.Create(
                        borderDetails: 2,
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "px-5",
                                "align-items-center"
                            },
                            gap: 3,
                            children: new Children
                            {
                                Props.isHouseEntrance
                                    ? Element.Null // TODO: Player Portrait
                                    : !Props.slotsAvailable || State.hasDeed
                                        ? Element.Null
                                        : ItemInstance.Create(id: DeedId, quantity: 1),
                                VStack.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "py-5",
                                        "align-items-start"
                                    },
                                    gap: 2,
                                    children: new Children
                                    {
                                        H5.Create(text: Props.isHouseEntrance
                                            ? $"{{0}}'s House|~{State.username}"
                                            : Props.slotsAvailable
                                                ? State.hasDeed
                                                    ? "Want to Move In?"
                                                    : "Deed required"
                                                : "No Vacancies"),
                                        Props.isHouseEntrance || Props.slotsAvailable
                                            ? IconLabel.Create(
                                                icon: Props.isHouseEntrance
                                                    ? State.isRelocating
                                                        ? BasicIcons.ArrowRight
                                                        : BasicIcons.Crown
                                                    : null,
                                                iconSize: 2, // TODO
                                                label: Props.isHouseEntrance
                                                    ? State.isRelocating
                                                        ? "Moving your home here"
                                                        : "Owner"
                                                    : State.hasDeed
                                                        ? "Make this your home!"
                                                        : "Acquire a deed from Brico")
                                            : Element.Null,
                                        Props.isHouseEntrance
                                            ? State.underEviction
                                                ? EvictionCountdown.Create(entityId: Player.LocalEntityId)
                                                : State.isRelocating
                                                    ? RelocationCountdown.Create(entityId: Player.LocalEntityId)
                                                    : Element.Null
                                            : Element.Null,
                                    }),
                                Props.isHouseEntrance
                                    ? SmallButton.Create(action: EnterLocalPlayerHouse, label: "Enter", disabled: State.isRelocating)
                                    : Props.slotsAvailable
                                        ? SmallButton.Create(action: MoveIn, label: "Move In", disabled: !State.hasDeed)
                                        : P.Create(className: "alpha-70", text: "There are no slots available")
                            }))
                });

            private static void EnterLocalPlayerHouse() => MainSceneController.EnterPlayerHousing(Player.LocalEntityId);
            private void MoveIn()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(MoveInOverlay.Create(entityId: Props.entityId, closeOverlay: CloseOverlay));
                }
            }
            private void NavigateToPermissions() => OnNavigation(NavigationRoute.Permissions, Player.LocalEntityId);
            private void NavigateToVisitorRequests() => OnNavigation(NavigationRoute.VisitorsRequests);

            private void OnNavigation(NavigationRoute route, ulong entityId = 0) => Props.onNavigation?.Invoke(route, entityId);
            private void CloseOverlay() => OnOverlay(Element.Null);
            private void OnOverlay(Element value) => Props.onOverlay?.Invoke(value);

            private void PlayerUsernameState_OnUpdate(EventContext context, PlayerUsernameState oldRow, PlayerUsernameState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(row);
            }
            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup((PlayerHousingState)null);
            }
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }
            private void KnowledgeSecondaryState_OnUpdate(EventContext context, KnowledgeSecondaryState oldRow, KnowledgeSecondaryState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void PermissionState_OnInsert(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Player.LocalEntityId || row.Rank != (int)Permission.PendingVisitor) return;

                IncreaseVisitorRequestsCount();
            }
            private void PermissionState_OnDelete(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Player.LocalEntityId || row.Rank != (int)Permission.PendingVisitor) return;

                DecreaseVisitorRequestsCount();
            }
            private void PermissionState_OnUpdate(EventContext context, PermissionState oldRow, PermissionState newRow)
            {
                if (newRow.OrdainedEntityId != Player.LocalEntityId || oldRow.Rank == newRow.Rank) return;

                if (oldRow.Rank == (int)Permission.PendingVisitor)
                {
                    DecreaseVisitorRequestsCount();
                }
                else if (newRow.Rank == (int)Permission.PendingVisitor)
                {
                    IncreaseVisitorRequestsCount();
                }
            }

            private void PlayerHousingEvictPlayerTimer_OnInsert(EventContext context, PlayerHousingEvictPlayerTimer row)
            {
                if (row.PlayerEntityId != Player.LocalEntityId) return;

                Setup(row);
            }
            private void PlayerHousingEvictPlayerTimer_OnDelete(EventContext context, PlayerHousingEvictPlayerTimer row)
            {
                if (row.PlayerEntityId != Player.LocalEntityId) return;

                Setup((PlayerHousingEvictPlayerTimer)null);
            }
            private void PlayerHousingEvictPlayerTimer_OnUpdate(EventContext context, PlayerHousingEvictPlayerTimer oldRow, PlayerHousingEvictPlayerTimer newRow)
            {
                if (newRow.PlayerEntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerHousingEvictPlayerTimer timer) => SetUnderEviction(timer != null && timer.ScheduledAt.SecondsLeft() > 0);

            private void IncreaseVisitorRequestsCount() => SetVisitorRequestsCount(State.visitorRequestsCount + 1);
            private void DecreaseVisitorRequestsCount() => SetVisitorRequestsCount(State.visitorRequestsCount - 1);

            private void SetupVisitorRequestsCount()
            {
                SetVisitorRequestsCount(SpacetimeService.conn.Db.PermissionState.OrdainedEntityId.Filter(Player.LocalEntityId).Count(p => p.Rank == (int)Permission.PendingVisitor));
            }

            private void Setup(PlayerUsernameState state) => SetUsername(state?.Username);

            private void Setup(PlayerHousingState state)
            {
                RelocatingCountdown.Stop();

                if (state == null)
                {
                    SetIsRelocating(false);
                    return;
                }

                var lockedUntil = (ulong)state.LockedUntil.MicrosecondsSinceUnixEpoch;
                var currentTime = (ulong)ServerTime.CurrentTime * 1000;
                var relocating = lockedUntil > currentTime;
                SetIsRelocating(relocating);

                if (relocating)
                {
                    var relocationSecondsLeft = (lockedUntil - currentTime) * 0.000001f;
                    RelocatingCountdown = DoMotion.Countdown(relocationSecondsLeft, ClearRelocation);
                }
            }

            private void ClearRelocation() => SetIsRelocating(false);

            private void Setup(KnowledgeSecondaryState _)
            {
                var value = PlayerHousingDesc.Enumerator.Any(desc => Discovery.AcquiredSecondaryKnowledge(desc.SecondaryKnowledgeId));
                SetHasDeed(value);
            }
        }

        [RishValueType]
        public struct TopCallToActionProps
        {
            public ulong entityId;
            public bool slotsAvailable;
            public bool isHouseEntrance;

            [IgnoreComparison]
            public Action<NavigationRoute, ulong> onNavigation;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct TopCallToActionState
        {
            public RishString username;
            public bool isRelocating;
            public bool underEviction;
            public int visitorRequestsCount;
            public bool hasDeed;
        }
    }
}