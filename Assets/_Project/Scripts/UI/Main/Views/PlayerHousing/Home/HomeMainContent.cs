using System;
using BitCraft.Global;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class HomeMainContent : RishElement<HomeMainContentProps>, IManualState
        {
            private int? _playerRegionIndex;
            private int PlayerRegionIndex => _playerRegionIndex ??= Player.Local.RegionIndex;

            void IManualState.Restart()
            {
                _playerRegionIndex = null;
            }

            protected override Element Render()
            {
                Element relocateButton;
                if (Props.canRelocate)
                {
                    var disabled = Props.houseRegionIndex != PlayerRegionIndex && !Props.isHouseEmpty;
                    var button = SmallButton.Create(
                        className: "flex-basis-50",
                        action: Relocate,
                        label: "Relocate",
                        type: SmallButton.Type.Secondary,
                        disabled: disabled);
                    relocateButton = disabled
                        ? SimpleTooltip.Create(text: "Your house must be empty to relocate to a new region", content: button)
                        : button;
                }
                else
                {
                    relocateButton = Element.Null;
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            children: new Children
                            {
                                H4.Create(className: "flex-grow-1", text: "Visit A House"),
                                Props.totalSlotsCount > 0
                                    ? P.Create(className: "alpha-70", text: $"{{0}}/{{1}} slots occupied|~{Props.occupiedSlotsCount}|~{Props.totalSlotsCount}")
                                    : Element.Null
                            }),
                        DirectoryList.Create(
                            entityId: Props.entityId,
                            empireEntityId: Props.empireEntityId,
                            claimEntityIds: Props.claimEntityIds,
                            onNavigation: OnNavigation,
                            canVisitOnly: true),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                HStack.Create(
                                    gap: 1,
                                    children: new Children
                                    {
                                        relocateButton,
                                        SmallButton.Create(
                                            className: "flex-grow-1",
                                            action: NavigateToDirectory,
                                            label: "See Full Directory",
                                            type: SmallButton.Type.Secondary)
                                    }),
                                Props.canEvict
                                    ? SmallButton.Create(action: NavigateToManage, label: "Manage House")
                                    : Element.Null
                            })
                    });
            }

            private async void Relocate()
            {
                var playerHousing = PlayerHousingState.Get(Player.LocalEntityId);
                var playerHousingCosts = SpacetimeService.conn.Db.PlayerHousingMovingCostState.EntityId.Find(Player.LocalEntityId);
                var instant = Props.isHouseEmpty;

                if (playerHousing != null)
                {
                    var previousHousingBuilding = await SpacetimeService.conn.Db.BuildingState.RemoteQuery($"WHERE entity_id = {playerHousing.EntranceBuildingEntityId}");
                    if (previousHousingBuilding.Length > 0)
                    {
                        var newBuilding = BitCraft.Spacetime.BuildingState.Get(Props.entityId);
                        if (previousHousingBuilding[0].ClaimEntityId == newBuilding.ClaimEntityId && newBuilding.ClaimEntityId != 0)
                        {
                            instant = true;
                        }
                    }
                }

                using (ManagedContext.New())
                {
                    OnOverlay(RelocateOverlay.Create(
                        entityId: Props.entityId,
                        relocationMinutes: instant ? 0 : playerHousingCosts?.MovingTimeCostMinutes ?? 0,
                        closeOverlay: CloseOverlay));
                }
            }

            private void NavigateToDirectory() => OnNavigation(NavigationRoute.Directory);
            private void NavigateToManage() => OnNavigation(NavigationRoute.Manage);

            private void OnNavigation(NavigationRoute route, ulong entityId = 0) => Props.onNavigation?.Invoke(route, entityId);
            private void CloseOverlay() => OnOverlay(Element.Null);
            private void OnOverlay(Element value) => Props.onOverlay?.Invoke(value);
        }

        [RishValueType]
        public struct HomeMainContentProps
        {
            public ulong entityId;
            public bool canEvict;
            public bool canRelocate;
            public bool isHouseEmpty;
            public int houseRegionIndex;
            public int totalSlotsCount;
            public int occupiedSlotsCount;

            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;

            [IgnoreComparison]
            public Action<NavigationRoute, ulong> onNavigation;
            [IgnoreComparison]
            public Action<Element> onOverlay;
        }
    }
}