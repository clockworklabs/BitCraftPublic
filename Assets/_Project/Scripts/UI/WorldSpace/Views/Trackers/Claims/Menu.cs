using BitCraft.Spacetime;
using RishUI;
using UnityEngine;
using System.Linq;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class Menu : RishElement<MenuProps, MenuState>, IMountingListener, IPropsListener<MenuProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate += Sappy.RegionPopulationInfo_OnUpdate;
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += Sappy.TeleportationEnergyState_OnUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += Sappy.InventoryState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnInsert += Sappy.ClaimTechState_OnInsert;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += Sappy.ClaimTechState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnDelete += Sappy.ClaimTechState_OnDelete;
                SpacetimeService.conn.Db.WaystoneState.OnInsert += Sappy.WaystoneState_OnInsert;
                SpacetimeService.conn.Db.WaystoneState.OnDelete += Sappy.WaystoneState_OnDelete;
                SpacetimeService.conn.Db.WaystoneState.OnUpdate += Sappy.WaystoneState_OnUpdate;
                SpacetimeService.conn.Db.RegionalBankState.OnInsert += Sappy.BankState_OnInsert;
                SpacetimeService.conn.Db.RegionalBankState.OnDelete += Sappy.BankState_OnDelete;
                SpacetimeService.conn.Db.RegionalBankState.OnUpdate += Sappy.BankState_OnUpdate;
                SpacetimeService.conn.Db.MarketplaceState.OnInsert += Sappy.MarketplaceState_OnInsert;
                SpacetimeService.conn.Db.MarketplaceState.OnDelete += Sappy.MarketplaceState_OnDelete;
                SpacetimeService.conn.Db.MarketplaceState.OnUpdate += Sappy.MarketplaceState_OnUpdate;

                Setup(TeleportationEnergyState.Get(Player.LocalEntityId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate -= Sappy.RegionPopulationInfo_OnUpdate;
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= Sappy.TeleportationEnergyState_OnUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= Sappy.InventoryState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnInsert -= Sappy.ClaimTechState_OnInsert;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= Sappy.ClaimTechState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnDelete -= Sappy.ClaimTechState_OnDelete;
                SpacetimeService.conn.Db.WaystoneState.OnInsert -= Sappy.WaystoneState_OnInsert;
                SpacetimeService.conn.Db.WaystoneState.OnDelete -= Sappy.WaystoneState_OnDelete;
                SpacetimeService.conn.Db.WaystoneState.OnUpdate -= Sappy.WaystoneState_OnUpdate;
                SpacetimeService.conn.Db.RegionalBankState.OnInsert -= Sappy.BankState_OnInsert;
                SpacetimeService.conn.Db.RegionalBankState.OnDelete -= Sappy.BankState_OnDelete;
                SpacetimeService.conn.Db.RegionalBankState.OnUpdate -= Sappy.BankState_OnUpdate;
                SpacetimeService.conn.Db.MarketplaceState.OnInsert -= Sappy.MarketplaceState_OnInsert;
                SpacetimeService.conn.Db.MarketplaceState.OnDelete -= Sappy.MarketplaceState_OnDelete;
                SpacetimeService.conn.Db.MarketplaceState.OnUpdate -= Sappy.MarketplaceState_OnUpdate;
            }

            void IPropsListener<MenuProps>.PropsDidChange(MenuProps? prev)
            {
                var regionIndex = Props.hexTile.Region.ToRegionIndex();
                if (!prev.HasValue || State.regionIndex != regionIndex)
                {
                    SetRegionIndex(regionIndex);
                    Setup(SpacetimeService.global.Db.RegionPopulationInfo.RegionId.Find(regionIndex));
                }
                if (!prev.HasValue || Props.entityId != prev.Value.entityId)
                {
                    SetRegionalBankCount(SpacetimeService.conn.Db.RegionalBankState.ClaimEntityId.Filter(Props.entityId).Count());
                    SetMarketplacesCount(SpacetimeService.conn.Db.MarketplaceState.ClaimEntityId.Filter(Props.entityId).Count());
                }
                if (!prev.HasValue || Props.entityId != prev.Value.entityId || Props.tier?.v != prev.Value.tier?.v)
                {
                    SetTierSubtitle(GetTierSubtitle(Props.tier, ClaimTechState.Get(Props.entityId)));
                }
                if (!prev.HasValue || Props.waystoneEntityId != prev.Value.waystoneEntityId)
                {
                    Setup(MobileEntityState.Get(Player.LocalEntityId));
                    Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex));
                }
            }
            void IPropsListener<MenuProps>.PropsWillChange() { }

            protected override Element Render()
            {
                Element teleportButton;
                if (Props.isLocalPlayerTeleport || (Props.hasWaystone && Props.discovered))
                {
                    bool teleportDisabled;
                    string teleportTooltip;
                    if (Props.entityId == State.playerClaimEntityId)
                    {
                        teleportDisabled = true;
                        teleportTooltip = "You are already in this claim";
                    }
                    else if (Props.isLocalPlayerTeleport)
                    {
                        teleportDisabled = false;
                        teleportTooltip = null;
                    }
                    else if (State.teleportCost > State.teleportEnergy)
                    {
                        teleportDisabled = true;
                        teleportTooltip = "Not enough teleportation energy";
                    }
                    else if (!State.isPlayerNearWaystone)
                    {

                        teleportDisabled = true;
                        teleportTooltip = "Not in a claim with a waystone";
                    }
                    else
                    {
                        teleportDisabled = false;
                        teleportTooltip = null;
                    }

                    teleportButton = SmallButton.Create(
                        key: 3,
                        action: Sappy.Teleport,
                        label: "Teleport Here",
                        disabled: teleportDisabled,
                        type: SmallButton.Type.Secondary);

                    if (teleportDisabled)
                    {
                        teleportButton = SimpleTooltip.Create(
                            text: teleportTooltip,
                            content: teleportButton);
                    }
                }
                else
                {
                    teleportButton = Element.Null;
                }

                return Tracker.Menu.Create(
                    entityId: Props.buildingEntityId,
                    hexTile: Props.hexTile,
                    title: Props.name,
                    subtitle: Props.subtitle,
                    extraSubtitle: State.tierSubtitle,
                    content: Props.isLocalPlayerHome || Props.isLocalPlayerTeleport || Props.hasWaystone || State.hasRegionalBank || State.hasMarketplace || State.buyingSupplies
                        ? VStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                Props.isLocalPlayerHome || Props.isLocalPlayerTeleport || Props.hasWaystone
                                    ? VStack.Create(
                                        gap: 1,
                                        children: new Children
                                        {
                                            Props.isLocalPlayerHome
                                                ? LargeListStat.Create(key: 1, iconOrBadge: HexBadge.Home, label: "Your home is here")
                                                : Element.Null,
                                            Props.isLocalPlayerTeleport
                                                ? LargeListStat.Create(key: 2, iconOrBadge: HexBadge.QuickTeleport, label: "Your quick teleport is here")
                                                : Element.Null,
                                            Props.hasWaystone
                                                ? Props.discovered
                                                    ? LargeListStat.Create(key: 3, iconOrBadge: CircleBadge.WaystoneActivated, label: "Waystone (Activated)")
                                                    : LargeListStat.Create(key: 3, iconOrBadge: CircleBadge.WaystoneUnactivated, label: "Waystone (Unactivated)")
                                                : Element.Null
                                        })
                                    : Element.Null,
                                State.hasRegionalBank || State.hasMarketplace || State.buyingSupplies
                                    ? HStack.Create(
                                        className: "align-self-center",
                                        gap: 1,
                                        children: new Children
                                        {
                                            State.hasRegionalBank
                                                ? BuildingTile.Bank
                                                : Element.Null,
                                            State.hasMarketplace
                                                ? BuildingTile.Marketplace
                                                : Element.Null,
                                            State.buyingSupplies
                                                ? BuildingTile.BuyingSupplies
                                                : Element.Null,
                                        })
                                    : Element.Null
                            })
                        : Element.Null,
                    actions: new Children
                    {
                        State.hasMarketplace ? SmallButton.Create(key: 2, action: Sappy.SeeTrades, label: "See Trades", type: SmallButton.Type.Secondary) : Element.Null,
                        teleportButton,
                        Props.tier.HasValue ? SmallButton.Create(key: 4, action: Sappy.SeeDetails, label: "See Claim Details") : Element.Null
                    });
            }

            [SapTarget]
            private void SeeTrades() => UIState.Open(ModalType.TradeFinder,
                new TradeFinderModalProps
                {
                    inputFilter = new ShopFilterData
                    {
                        locationSearch = Props.name
                    }
                });
            [SapTarget]
            private void Teleport()
            {
                if (Props.isLocalPlayerTeleport)
                {
                    RequestManager.Shared.StartPlayerQuickTeleport();
                }
                else
                {
                    RequestManager.Shared.StartPlayerTeleportWaystone(State.nearWaystoneEntityId, Props.waystoneEntityId, State.queueSize);
                }
            }
            [SapTarget]
            private void SeeDetails() => UIState.Open(ModalType.ArbitraryClaim, new ArbitraryClaimUniqueModalProps { entityId = Props.entityId });

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.RegionPopulationInfo>.UpdateEventHandler))]
            private void RegionPopulationInfo_OnUpdate(Global.EventContext ctx, Global.RegionPopulationInfo oldValue, Global.RegionPopulationInfo newValue)
            {
                if (newValue.RegionId != State.regionIndex) return;

                Setup(newValue);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, TeleportationEnergyState>.UpdateEventHandler))]
            private void TeleportationEnergyState_OnUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
            private void MobileEntityState_OnUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, InventoryState>.UpdateEventHandler))]
            private void InventoryState_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != Player.MainInventoryIndex) return;

                Setup(newValue);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimTechState>.RowEventHandler))]
            private void ClaimTechState_OnInsert(EventContext context, ClaimTechState row)
            {
                if (row.EntityId != Props.entityId) return;
                SetTierSubtitle(GetTierSubtitle(Props.tier, row));
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimTechState>.UpdateEventHandler))]
            private void ClaimTechState_OnUpdate(EventContext context, ClaimTechState prevRow, ClaimTechState newRow) => ClaimTechState_OnInsert(context, newRow);

            [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimTechState>.RowEventHandler))]
            private void ClaimTechState_OnDelete(EventContext context, ClaimTechState row)
            {
                if (row.EntityId != Props.entityId) return;
                SetTierSubtitle(GetTierSubtitle(Props.tier, null));
            }

            private static string GetTierSubtitle(Tier? tier, ClaimTechState research)
            {
                if (!tier.HasValue) return null;

                var tierName = TierFormat.LongName(tier.Value);
                if (research != null)
                {
                    var townshipUpgrade = ClaimTechDesc.GetTownshipUpgrade(tier.Value);
                    if (townshipUpgrade != 0 && research.HasResearched(townshipUpgrade)) return $"{{0}} Township|~{tierName}";

                    var homesteadUpgrade = ClaimTechDesc.GetHomesteadUpgrade(tier.Value);
                    if (homesteadUpgrade != 0 && research.HasResearched(homesteadUpgrade)) return $"{{0}} Homestead|~{tierName}";
                }

                return $"{{0}} Claim|~{tierName}";
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, WaystoneState>.RowEventHandler))]
            private void WaystoneState_OnInsert(EventContext context, WaystoneState row)
            {
                if (State.nearWaystoneEntityId > 0 || row.ClaimEntityId != State.playerClaimEntityId) return;
                SetNearWaystoneEntityId(row.BuildingEntityId);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, WaystoneState>.RowEventHandler))]
            private void WaystoneState_OnDelete(EventContext context, WaystoneState row)
            {
                if (State.nearWaystoneEntityId != row.BuildingEntityId) return;
                SetNearWaystoneEntityId(0);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, WaystoneState>.UpdateEventHandler))]
            private void WaystoneState_OnUpdate(EventContext context, WaystoneState prevRow, WaystoneState newRow)
            {
                if (prevRow.ClaimEntityId == newRow.ClaimEntityId) return;

                WaystoneState_OnDelete(context, prevRow);
                WaystoneState_OnInsert(context, newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, BankState>.RowEventHandler))]
            private void BankState_OnInsert(EventContext context, BankState row)
            {
                if (row.ClaimEntityId != Props.entityId) return;
                SetRegionalBankCount(State.regionalBankCount + 1);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, BankState>.RowEventHandler))]
            private void BankState_OnDelete(EventContext context, BankState row)
            {
                if (row.ClaimEntityId != Props.entityId) return;
                SetRegionalBankCount(State.regionalBankCount - 1);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, BankState>.UpdateEventHandler))]
            private void BankState_OnUpdate(EventContext context, BankState prevRow, BankState newRow)
            {
                if (prevRow.ClaimEntityId == newRow.ClaimEntityId) return;

                BankState_OnDelete(context, prevRow);
                BankState_OnInsert(context, newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MarketplaceState>.RowEventHandler))]
            private void MarketplaceState_OnInsert(EventContext context, MarketplaceState row)
            {
                if (row.ClaimEntityId != Props.entityId) return;
                SetMarketplacesCount(State.marketplacesCount + 1);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, MarketplaceState>.RowEventHandler))]
            private void MarketplaceState_OnDelete(EventContext context, MarketplaceState row)
            {
                if (row.ClaimEntityId != Props.entityId) return;
                SetMarketplacesCount(State.marketplacesCount - 1);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, MarketplaceState>.UpdateEventHandler))]
            private void MarketplaceState_OnUpdate(EventContext context, MarketplaceState prevRow, MarketplaceState newRow)
            {
                if (prevRow.ClaimEntityId == newRow.ClaimEntityId) return;

                MarketplaceState_OnDelete(context, prevRow);
                MarketplaceState_OnInsert(context, newRow);
            }

            private void Setup(Global.RegionPopulationInfo state) => SetQueueSize(state?.PlayersInQueue ?? 0);
            private void Setup(TeleportationEnergyState state) => SetTeleportEnergy(state?.Energy ?? 0);
            private void Setup(MobileEntityState state)
            {
                var claimEntityId = ClaimTileState.TryGetClaimOnTile(state.Location.ParentSmallTile);
                if (claimEntityId != State.playerClaimEntityId)
                {
                    SetPlayerClaimEntityId(claimEntityId);
                    SetNearWaystoneEntityId(SpacetimeService.conn.Db.WaystoneState.ClaimEntityId.Filter(claimEntityId).FirstOrDefault()?.BuildingEntityId ?? 0);
                }

                var distance = state.Location.ParentLargeTile.DistanceTo(Props.waystoneHexTile.ParentLargeTile);
                SetIsWaystoneInPlayerRegion(state.Location.ParentLargeTile.Region == Props.waystoneHexTile.ParentLargeTile.Region);

                var parameters = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0);
                var baseTeleportCost = parameters.TeleportationBaseEnergyCost;
                var costPerLargeTile = parameters.TeleportationCostPerLargeTile;

                var cost = baseTeleportCost + distance * costPerLargeTile;

                SetTeleportDistanceCost(cost);
            }
            // TODO: We should move this calculation to a utility function. We're using it in many places to match the server.
            private void Setup(InventoryState state)
            {
                float proportion;
                if (state == null)
                {
                    proportion = 0;
                }
                else
                {
                    var allPockets = state.Pockets;
                    var filledPocketsCount = allPockets.Count(p => p.Contents != null && p.Contents.Quantity > 0);
                    proportion = (float)filledPocketsCount / allPockets.Count;
                }

                var parameters = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0);
                var fullMultiplier = parameters.TeleportationFullInventoryMultiplier;

                var cost = 1f + proportion * (fullMultiplier - 1f);

                SetTeleportInventoryCost(cost);
            }
        }

        [RishValueType]
        public struct MenuProps
        {
            public ulong entityId;
            public bool isNeutral;
            public SmallHexTile hexTile;
            public RishString name;
            public RishString subtitle;
            public ulong buildingEntityId;
            public Tier? tier;
            public ulong waystoneEntityId;
            public SmallHexTile waystoneHexTile;
            public bool discovered;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;

            public bool hasWaystone => waystoneEntityId > 0;
        }

        [RishValueType]
        public struct MenuState
        {
            public RishString tierSubtitle;
            public byte regionIndex;
            public uint queueSize;
            public float teleportDistanceCost;
            public float teleportInventoryCost;
            public bool isWaystoneInPlayerRegion;
            public float teleportEnergy;
            public ulong playerClaimEntityId;
            public int regionalBankCount;
            public int marketplacesCount;
            public bool buyingSupplies; // TODO
            public ulong nearWaystoneEntityId;

            public int teleportCost => Mathf.CeilToInt(teleportDistanceCost * (isWaystoneInPlayerRegion ? 1f : teleportInventoryCost));
            public bool isPlayerNearWaystone => nearWaystoneEntityId > 0;
            public bool hasRegionalBank => regionalBankCount > 0;
            public bool hasMarketplace => marketplacesCount > 0;
        }
    }
}