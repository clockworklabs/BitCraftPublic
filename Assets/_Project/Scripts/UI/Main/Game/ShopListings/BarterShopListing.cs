using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class BarterShopListing : RishElement<BarterShopListingProps, BarterShopListingState>, IMountingListener, IPropsListener
    {
        // TODO: This is a quick fix. We can clean this up.
        private Dictionary<int, int> LocalPlayerSkillLevels { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.TradeOrderState.OnUpdate += TradeOrderState_OnUpdate;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
            SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.TradeOrderState.OnUpdate -= TradeOrderState_OnUpdate;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            InitialSetup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!State.loaded)
            {
                return ShopListing.Create();
            }

            var shopStock = State.isNPCStore ? State.shopTotal : State.shopStock;
            var outOfStock = shopStock <= 0;
            var alreadyOwned = State.isNPCStore && State.offers.All(o => !o.isCargo && ItemStack.IsAlreadyAutoCollected(o.id));

            var requirementsNotMet = State.playerStock <= 0;

            var playerInventories = InventoryState.GetNearbyPlayerInventories(Player.Local);

            var requirements = new Children();
            for (int i = 0, n = State.requirements.Count; i < n; i++)
            {
                var requirement = State.requirements[i];
                var requirementNotMet = !Props.viewOnlyMode && playerInventories.Select(inv => inv.QuantityOf(requirement)).Sum() < requirement.quantity;
                requirements.Add(ShopModalCommon.CreateItemElement(requirement, error: requirementNotMet));
            }

            var offerName = "";
            var offers = new Children();
            for (int i = 0, n = State.offers.Count; i < n; i++)
            {
                var offer = State.offers[i];
                if (string.IsNullOrEmpty(offerName))
                {
                    offerName = offer.GetName();
                }
                var requirementNotMet = !Props.viewOnlyMode && State.stallQuantities[i] < offer.quantity;
                offers.Add(ShopModalCommon.CreateItemElement(offer, error: requirementNotMet));
            }

            var extraRequirements = Element.Null;
            if (State.xpRequirements.Count > 0)
            {
                foreach (var (skillId, levelRequired) in State.xpRequirements)
                {
                    if (!SkillDesc.TryGet(skillId, out var skillDesc) || (LocalPlayerSkillLevels.TryGetValue(skillId, out var level) && level >= levelRequired)) continue;
                    extraRequirements = P.Create(className: "text-red", text: $"Lv. {{0}} {{1}} Required|~{levelRequired}|~{skillDesc.Name}");
                    break;
                }
            }

            return ShopListing.Create(
                disabled: (!Props.editable && (outOfStock || requirementsNotMet || alreadyOwned)) || Props.viewOnlyMode,
                isNPCStore: State.isNPCStore,
                shopStock: shopStock,
                shopTotal: State.shopTotal,
                offerName: offerName,
                offersContent: HStack.Create(
                    className: new ClassName
                    {
                        "listing-offer-entity",
                        "justify-content-start"
                    },
                    gap: 1,
                    children: offers),
                requirementsContent: HStack.Create(
                    className: new ClassName
                    {
                        "listing-asking-price",
                        "justify-content-end"
                    },
                    gap: 1,
                    children: requirements),
                extraRequirementsContent: extraRequirements,
                clickAction: OnShopListingButtonClicked);
        }

        private void TradeOrderState_OnUpdate(EventContext dbEvent, TradeOrderState oldValue, TradeOrderState newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            Setup(newValue);
            SetupShopStock(newValue, InventoryState.GetAllByOwner(Props.shopEntityId));
            SetupPlayerStock(newValue);
        }

        private void InventoryState_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId == Props.shopEntityId)
            {
                SetupShopStock(InventoryState.GetAllByOwner(Props.shopEntityId));
            }
            else if (newValue.OwnerEntityId == Player.LocalEntityId || SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(Player.LocalEntityId).Any(x => x.EntityId == newValue.OwnerEntityId))
            {
                SetupPlayerStock();
            }
        }

        private void ExperienceState_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            SetupPlayerLevels(newValue);
        }

        private void Setup(TradeOrderState state)
        {
            using (ManagedContext.New())
            {
                var requirements = new RishList<UIItemStack>();
                var offers = new RishList<UIItemStack>();
                var xpRequirements = new RishList<(int, int)>();
                if (state != null)
                {
                    foreach (var offer in state.GetOfferedItemStacks())
                    {
                        offers.Add(offer);
                    }
                    foreach (var requirement in state.GetRequiredItemStacks())
                    {
                        requirements.Add(requirement);
                    }

                    if (TravelerTradeOrderDesc.TryGet(state.TravelerTradeOrderId, out var tradeOrderDesc))
                    {
                        foreach (var requirement in tradeOrderDesc.LevelRequirements)
                        {
                            if (requirement.SkillId > 0 && requirement.Level > 0)
                            {
                                xpRequirements.Add((requirement.SkillId, requirement.Level));
                            }
                        }
                    }
                }

                SetOffers(offers);
                SetRequirements(requirements);
                SetXpRequirements(xpRequirements);
            }

            SetShopTotal(state?.RemainingStock ?? 0);
            SetupPlayerStock(state);
        }

        private async void SetupShopStock(List<InventoryState> inventories)
        {
            if (!TradeOrderState.TryGet(Props.entityId, out var tradeOrder))
            {
                var results = await SpacetimeService.conn.Db.TradeOrderState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                tradeOrder = results.Length > 0 ? results[0] : null;
            }

            SetupShopStock(tradeOrder, inventories);
        }
        private void SetupShopStock(TradeOrderState tradeOrder, List<InventoryState> inventories)
        {
            if (!IsMounted) return;
            var stallQuantities = new List<int>();
            if (tradeOrder.TravelerTradeOrderId != null)
            {
                TravelerTradeOrderDesc.TryGet(tradeOrder.TravelerTradeOrderId, out var travelerOrderDesc);
                foreach (var offer in travelerOrderDesc.OfferItems)
                {
                    stallQuantities.Add(tradeOrder.RemainingStock);
                }
            }
            else
            {
                foreach (var offer in tradeOrder.OfferItems)
                {
                    var qty = inventories.Select(inv => inv.QuantityOf(offer)).Sum();
                    stallQuantities.Add(qty);
                }
            }
            using (ManagedContext.New())
            {
                SetStallQuantities(stallQuantities);
            }
            SetShopStock(TradeOrderState.GetBarterAvailableStock(tradeOrder, inventories, Props.treasury));
        }

        private async void SetupPlayerStock()
        {
            if (!TradeOrderState.TryGet(Props.entityId, out var tradeOrder))
            {
                var results = await SpacetimeService.conn.Db.TradeOrderState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                tradeOrder = results.Length > 0 ? results[0] : null;
            }

            SetupPlayerStock(tradeOrder);
        }
        private void SetupPlayerStock(TradeOrderState tradeOrder)
        {
            if (!IsMounted) return;

            var shopStock = tradeOrder.OfferedItemStacks.Count == 0 ? int.MaxValue : State.shopStock;
            SetPlayerStock(ShopModalCommon.GetNumOrdersPlayerCanAfford(tradeOrder, State.isNPCStore ? State.shopTotal : shopStock));

            using (ManagedContext.New())
            {
                var building = BuildingState.Get(Props.shopEntityId);
                var inventories = building != null
                    ? InventoryState.GetNearbyPlayerInventories(Player.Local, building)
                    : InventoryState.GetNearbyDeployableInventories(Player.Local, DeployableStateV2.Get(Props.shopEntityId));
                var quantities = new RishList<int>();
                foreach (var offer in State.offers)
                {
                    var quantity = inventories.Sum(x => x.QuantityOf(offer.type, offer.id));
                    quantities.Add(quantity);
                }

                SetPlayerQuantities(quantities);
            }
        }

        private void SetupPlayerLevels(ExperienceState state)
        {
            foreach (var stack in state.ExperienceStacks)
            {
                var skillId = stack.SkillId;
                if (skillId == (int)SkillType.Any) continue;

                var level = stack.Level;
                if (LocalPlayerSkillLevels.TryGetValue(skillId, out var currentLevel) && currentLevel == level) continue;

                LocalPlayerSkillLevels[skillId] = level;
                Dirty();
            }
        }

        private async void InitialSetup()
        {
            TradeOrderState tradeOrder;
            List<InventoryState> inventories;
            if (BuildingState.TryGet(Props.shopEntityId, out var building))
            {
                tradeOrder = TradeOrderState.Get(Props.entityId);
                inventories = InventoryState.GetAllByOwner(Props.shopEntityId);
            }
            else
            {
                var buildingQuery = SpacetimeService.conn.Db.BuildingState.RemoteQuery($"WHERE entity_id = {Props.shopEntityId}");
                var tradeOrderQuery = SpacetimeService.conn.Db.TradeOrderState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                var inventoriesQuery = SpacetimeService.conn.Db.InventoryState.RemoteQuery($"WHERE owner_entity_id = {Props.shopEntityId}");

                await Task.WhenAll(tradeOrderQuery, buildingQuery, inventoriesQuery);

                if (!IsMounted) return;

                building = buildingQuery.Result.Length > 0 ? buildingQuery.Result[0] : null;
                tradeOrder = tradeOrderQuery.Result.Length > 0 ? tradeOrderQuery.Result[0] : null;
                inventories = inventoriesQuery.Result.ToList();
            }

            SetIsNPCStore(BuildingDesc.Get(building?.BuildingDescriptionId ?? 0)?.HasCategory(BuildingCategory.TradingPost) ?? false);
            SetupShopStock(tradeOrder, inventories);
            Setup(tradeOrder);
            SetupPlayerLevels(ExperienceState.Get(Player.LocalEntityId));
        }

        private void OnShopListingButtonClicked() => Props.clickAction?.Invoke(Props.entityId);
    }

    [RishValueType]
    public struct BarterShopListingProps
    {
        public ulong entityId;
        public ulong shopEntityId;
        public uint treasury;
        public bool editable;
        public bool viewOnlyMode;

        [IgnoreComparison]
        public System.Action<ulong> clickAction;
    }

    [RishValueType]
    public struct BarterShopListingState
    {
        public bool isNPCStore;

        public int shopStock;
        public int shopTotal;

        public int playerStock;

        public RishList<UIItemStack> offers;
        public RishList<UIItemStack> requirements;
        public RishList<int> playerQuantities;
        public RishList<int> stallQuantities;
        public RishList<(int, int)> xpRequirements;

        public bool loaded => requirements.Count > 0;
    }
}