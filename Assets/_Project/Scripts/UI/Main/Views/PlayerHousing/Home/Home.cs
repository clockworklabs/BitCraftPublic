using System;
using BitCraft.Global;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class Home : RishElement<HomeProps, HomeState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.PlayerHousingState.OnInsert += PlayerHousingState_OnInsert;
                SpacetimeService.global.Db.PlayerHousingState.OnDelete += PlayerHousingState_OnDelete;
                SpacetimeService.global.Db.PlayerHousingState.OnUpdate += PlayerHousingState_OnUpdate;
                SpacetimeService.global.Db.PlayerHousingMovingCostState.OnUpdate += PlayerHousingMovingCostState_OnUpdate;

                Setup(PlayerHousingState.Get(Player.LocalEntityId));
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.PlayerHousingState.OnInsert -= PlayerHousingState_OnInsert;
                SpacetimeService.global.Db.PlayerHousingState.OnDelete -= PlayerHousingState_OnDelete;
                SpacetimeService.global.Db.PlayerHousingState.OnUpdate -= PlayerHousingState_OnUpdate;
                SpacetimeService.global.Db.PlayerHousingMovingCostState.OnUpdate -= PlayerHousingMovingCostState_OnUpdate;
            }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 4,
                children: new Children
                {
                    State.houseEntranceEntityId <= 0 || State.houseEntranceEntityId == Props.entityId
                        ? TopCallToAction.Create(
                            entityId: Props.entityId,
                            slotsAvailable: Props.slotsAvailable,
                            isHouseEntrance: State.houseEntranceEntityId > 0,
                            onNavigation: OnNavigation,
                            onOverlay: OnOverlay)
                        : Element.Null,
                    HomeMainContent.Create(
                        entityId: Props.entityId,
                        canEvict: Props.canEvict,
                        canRelocate: State.houseEntranceEntityId > 0 && State.houseEntranceEntityId != Props.entityId,
                        houseRegionIndex: State.houseRegionIndex,
                        isHouseEmpty: State.isHouseEmpty,
                        totalSlotsCount: Props.totalSlotsCount,
                        occupiedSlotsCount: Props.occupiedSlotsCount,
                        empireEntityId: Props.empireEntityId,
                        claimEntityIds: Props.claimEntityIds,
                        onNavigation: OnNavigation,
                        onOverlay: OnOverlay)
                });

            private void OnNavigation(NavigationRoute route, ulong entityId) => Props.onNavigation?.Invoke(route, entityId);
            private void OnOverlay(Element value) => Props.onOverlay?.Invoke(value);

            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(row);
            }

            private void PlayerHousingMovingCostState_OnUpdate(EventContext context, PlayerHousingMovingCostState oldRow, PlayerHousingMovingCostState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                SetupMovingCost(newRow);
            }

            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(null);
            }
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerHousingState state)
            {
                SetHouseEntranceEntityId(state?.EntranceBuildingEntityId ?? 0);
                SetHouseRegionIndex(state?.RegionIndex ?? 0);
                SetIsHouseEmpty(state?.IsEmpty ?? false);
            }

            private void SetupMovingCost(PlayerHousingMovingCostState state)
            {
                SetIsHouseEmpty(state == null ? false : state.MovingTimeCostMinutes == 0);
            }
        }

        [RishValueType]
        public struct HomeProps
        {
            public ulong entityId;
            public bool canEvict;
            public int totalSlotsCount;
            public int occupiedSlotsCount;

            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;

            [IgnoreComparison]
            public Action<NavigationRoute, ulong> onNavigation;
            [IgnoreComparison]
            public Action<Element> onOverlay;

            public bool slotsAvailable => totalSlotsCount <= 0 || occupiedSlotsCount < totalSlotsCount;
        }

        [RishValueType]
        public struct HomeState
        {
            public ulong houseEntranceEntityId;
            public int houseRegionIndex;
            public bool isHouseEmpty;
        }
    }
}