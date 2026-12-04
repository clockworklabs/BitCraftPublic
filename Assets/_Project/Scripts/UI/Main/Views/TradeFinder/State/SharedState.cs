using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        private static class SharedState
        {
            public static event Action OnDirty;

            private static List<ClaimState> Entries { get; } = new();
            private static ReadOnlyCollection<ClaimState> _readOnlyEntries;
            private static ReadOnlyCollection<ClaimState> ReadOnlyEntries => _readOnlyEntries ??= Entries.AsReadOnly();

            public static bool Initialized => Entries.Count > 0;

            private static Dictionary<ulong, AuctionListingState> BuyOrders { get; } = new();
            private static Dictionary<ulong, AuctionListingState> SellOrders { get; } = new();
            private static Dictionary<ulong, LocationState> LocationStates { get; } = new();
            private static Dictionary<ulong, Spacetime.ClaimState> ClaimStates { get; } = new();
            private static Dictionary<ulong, List<InventoryState>> InventoryStates { get; } = new();
            private static Dictionary<ulong, BarterStallState> BarterStallStates { get; } = new();

            private static Dictionary<ulong, ClaimState> ClaimsDictionary { get; } = new();
            private static Stack<ClaimState> ClaimsPool { get; } = new();
            private static Dictionary<ulong, OrderState> OrdersDictionary { get; } = new();
            private static Stack<OrderState> OrdersPool { get; } = new();

            private static ShopFilterData LastFilter { get; set; }

            public static AuctionListingState GetBuyOrder(ulong entityId) => BuyOrders.GetValueOrDefault(entityId);
            public static AuctionListingState GetSellOrder(ulong entityId) => SellOrders.GetValueOrDefault(entityId);
            public static LocationState GetLocationState(ulong entityId) => LocationStates.GetValueOrDefault(entityId);
            public static Spacetime.ClaimState GetClaimState(ulong entityId) => ClaimStates.GetValueOrDefault(entityId);
            public static async Task<List<InventoryState>> GetInventoryStatesByOwner(ulong entityId)
            {
                if (InventoryStates.TryGetValue(entityId, out var state))
                {
                    return state;
                }

                var results = await SpacetimeService.conn.Db.InventoryState.RemoteQuery($"WHERE owner_entity_id = {entityId}");
                var list = results.ToList();

                InventoryStates[entityId] = list;

                return list;
            }
            public static async Task<BarterStallState> GetBarterStallState(ulong entityId)
            {
                BarterStallState state;
                if (!BarterStallStates.TryGetValue(entityId, out state))
                {
                    var results = await SpacetimeService.conn.Db.BarterStallState.RemoteQuery($"WHERE entity_id = {entityId}");
                    state = results.Length > 0 ? results[0] : null;
                    BarterStallStates[entityId] = state;
                }

                return state;
            }

            private static ClaimState CreateClaim(ClaimEntryData data)
            {
                if (!ClaimsPool.TryPop(out var claim))
                {
                    claim = new ClaimState();
                }
                claim.Create(data);
                ClaimsDictionary.Add(data.entityId, claim);

                return claim;
            }
            public static void ResetClaim(ulong entityId)
            {
                if (ClaimsDictionary.TryGetValue(entityId, out var claim))
                {
                    ClaimsPool.Push(claim);
                    ClaimsDictionary.Remove(entityId);
                }
            }

            public static OrderState CreateOrder(ulong entityId, ClaimState claim)
            {
                if (!OrdersPool.TryPop(out var order))
                {
                    order = new OrderState();
                }
                order.Create(entityId, claim);
                OrdersDictionary.Add(entityId, order);

                return order;
            }
            public static void ResetOrder(ulong entityId)
            {
                if (OrdersDictionary.TryGetValue(entityId, out var order))
                {
                    OrdersPool.Push(order);
                    OrdersDictionary.Remove(entityId);
                }
            }

            public static ClaimState GetClaim(ulong entityId) => ClaimsDictionary[entityId];
            public static OrderState GetOrder(ulong entityId) => OrdersDictionary[entityId];

            public static void Setup(AuctionListingState[] buyOrders, AuctionListingState[] sellOrders, LocationState[] locations, Spacetime.ClaimState[] claimDescriptions, RishList<ClaimEntryData> entries, ShopFilterData filter)
            {
                Reset();

                foreach (var state in buyOrders)
                {
                    BuyOrders.Add(state.EntityId, state);
                }
                foreach (var state in sellOrders)
                {
                    SellOrders.Add(state.EntityId, state);
                }
                foreach (var state in locations)
                {
                    LocationStates.Add(state.EntityId, state);
                }
                foreach (var state in claimDescriptions)
                {
                    ClaimStates.Add(state.EntityId, state);
                }

                LastFilter = filter;
                foreach (var data in entries)
                {
                    var claim = CreateClaim(data);
                    Entries.Add(claim);
                }

                OnDirty?.Invoke();
            }

            public static void Reset()
            {
                foreach (var claim in Entries)
                {
                    claim.Reset();
                }
                Entries.Clear();

                BuyOrders.Clear();
                SellOrders.Clear();
                LocationStates.Clear();
                ClaimStates.Clear();
                InventoryStates.Clear();
                BarterStallStates.Clear();
            }

            public static void Filter(ShopFilterData filter)
            {
                LastFilter = filter;

                var dirty = false;
                foreach (var claim in Entries)
                {
                    dirty |= claim.Filter(filter);
                }

                if (dirty)
                {
                    OnDirty?.Invoke();
                }
            }

            public static void ReFilter(ClaimState claimState)
            {
                if (claimState.Filter(LastFilter))
                {
                    OnDirty?.Invoke();
                }
            }

            public static void ReFilter(OrderState orderState)
            {
                if (orderState.Filter(LastFilter))
                {
                    OnDirty?.Invoke();
                }
            }

            public static bool IsVisible()
            {
                foreach (var claim in Entries)
                {
                    if (claim.Visible) return true;
                }

                return false;
            }

            public static ReadOnlyCollection<ClaimState> GetAllClaims() => ReadOnlyEntries;

            public static void OnChildDirty() => OnDirty?.Invoke();
        }
    }
}