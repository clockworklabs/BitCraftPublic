using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        public partial class Content : RishElement<TradeFinderModalProps, ContentState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                Refresh();
            }
            void IMountingListener.ElementWillUnmount()
            {
                SharedState.Reset();
            }

            void IPropsListener.PropsDidChange()
            {
                SetFilter(Props.inputFilter);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 4,
                children: new Children
                {
                    ShopFilters.Create(
                        data: State.filter,
                        filterByLocation: true,
                        disabled: State.loading,
                        basic: true,
                        onChange: SetFilter),
                    Entries.Create(loading: State.loading),
                    SmallButton.Create(
                        action: Refresh,
                        disabled: State.loading,
                        label: "Refresh Results")
                });

            private void Refresh()
            {
                if (State.loading) return;

                var currentTime = ServerTime.CurrentTime;
                if (currentTime - State.lastRefresh < 10000) return;

                LoadEntries();
            }

            private async void LoadEntries()
            {
                SetLoading(true);

                var buyOrdersQuery = SpacetimeService.conn.Db.BuyOrderState.RemoteQuery("");
                var sellOrdersQuery = SpacetimeService.conn.Db.SellOrderState.RemoteQuery("");
                var locationsQuery = SpacetimeService.conn.Db.LocationState.RemoteQuery("JOIN claim_state ON claim_state.owner_building_entity_id = location_state.entity_id");
                var claimsQuery = SpacetimeService.conn.Db.ClaimState.RemoteQuery("");

                await Task.WhenAll(buyOrdersQuery, sellOrdersQuery, locationsQuery, claimsQuery);

                var buyOrdersResult = buyOrdersQuery.Result;
                var sellOrdersResult = sellOrdersQuery.Result;
                var locationsResult = locationsQuery.Result;
                var claimsResult = claimsQuery.Result;

                using (ManagedContext.New())
                {
                    var entries = new RishList<ClaimEntryData>();
                    if (buyOrdersResult.Length > 0 || sellOrdersResult.Length > 0)
                    {
                        entries.Add(new ClaimEntryData
                        {
                            entityId = 0, // Synthetic regional marketplace entry; real claims retain their own IDs.
                            buyEntries = buyOrdersResult.Select(order => order.EntityId).ToList(),
                            sellEntries = sellOrdersResult.Select(order => order.EntityId).ToList()
                        });
                    }
                    SetEntries(buyOrdersResult, sellOrdersResult, locationsResult, claimsResult, entries);
                }

                SetLoading(false);
                SetLastRefresh(ServerTime.CurrentTime);
            }

            private void SetFilter(ShopFilterData filter)
            {
                SharedState.Filter(filter);

                RishSetFilter(filter);
            }

            private void SetEntries(AuctionListingState[] buyOrders, AuctionListingState[] sellOrders, LocationState[] locations, Spacetime.ClaimState[] claimDescriptions, RishList<ClaimEntryData> entries)
            {
                SharedState.Setup(buyOrders, sellOrders, locations, claimDescriptions, entries, State.filter);

                SetEntries(entries);
            }
        }

        [RishValueType]
        public struct ClaimEntryData
        {
            public ulong entityId;
            public RishList<ulong> buyEntries;
            public RishList<ulong> sellEntries;
        }

        [RishValueType]
        public struct EntityData
        {
            public int id;
            public bool isCargo;

            public RishString GetName() => isCargo
                ? CargoDesc.Get(id)?.Name
                : ItemDesc.Get(id)?.Name;

            public Tier GetTier() => isCargo
                ? CargoDesc.Get(id)?.Tier ?? 0
                : ItemDesc.Get(id)?.Tier ?? 0;

            public Rarity GetRarity() => isCargo
                ? CargoDesc.Get(id)?.Rarity ?? 0
                : ItemDesc.Get(id)?.Rarity ?? 0;

            public RishString GetSpriteAddress() => isCargo
                ? CargoDesc.Get(id)?.IconAssetName
                : ItemDesc.Get(id)?.GetSpriteAddress();

            public bool IsTier(Tier tier) => GetTier() == tier;

            public bool IsType(ItemFilterType filter)
            {
                if (filter.IsCargo)
                {
                    return isCargo;
                }

                if (filter.IsFood)
                {
                    return FoodDesc.TryGet(id, out _);
                }

                if (filter.IsEquipment)
                {
                    var filterSlot = filter.GetEquipmentSlot();

                    if (EquipmentDesc.TryGet(id, out var equipment))
                    {
                        foreach (var slot in equipment.Slots)
                        {
                            if (slot == filterSlot)
                            {
                                return true;
                            }
                        }
                    }

                    return false;
                }

                return true;
            }
        }

        [RishValueType]
        public struct ContentState
        {
            public long lastRefresh;
            public bool loading;
            public ShopFilterData filter;
            public RishList<ClaimEntryData> entries;
        }
    }
}