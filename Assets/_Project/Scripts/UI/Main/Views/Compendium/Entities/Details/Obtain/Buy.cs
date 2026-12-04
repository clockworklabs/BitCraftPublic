using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class Buy : RishElement<BuyProps, BuyState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => !State.isHidden
                ? BuyOrSellContent.Create(
                    title: "Buy",
                    text: "Purchasable from",
                    travelerTradeOrderIds: State.travelerTradeOrderIds)
                : Element.Null;

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var isHidden = true;
                    var travelerTradeOrderIds = new RishList<int>();

                    foreach (var travelerTradeOrderDesc in SpacetimeService.conn.Db.TravelerTradeOrderDesc.Iter())
                    {
                        if (!CompendiumModalExtensions.IsRecipeVisible(Discovery.DiscoveredNpc(travelerTradeOrderDesc.Traveler),
                                travelerTradeOrderDesc.RequiredKnowledges)) continue;
                        if (!TravelerOffersEntity(travelerTradeOrderDesc))
                        {
                            continue;
                        }

                        isHidden = false;

                        travelerTradeOrderIds.Add(travelerTradeOrderDesc.Id);
                    }

                    SetIsHidden(isHidden);
                    SetTravelerTradeOrderIds(travelerTradeOrderIds);
                }
            }

            private bool TravelerOffersEntity(TravelerTradeOrderDesc travelerTradeOrderDesc)
            {
                if (Props.entityType == EntityType.Item || Props.entityType == EntityType.Cargo)
                {
                    foreach (var offerItem in travelerTradeOrderDesc.OfferItems)
                    {
                        if (offerItem.ItemId == Props.entityId)
                        {
                            if (Props.entityType == EntityType.Item && offerItem.ItemType == ItemType.Item)
                            {
                                return true;
                            }
                            if (Props.entityType == EntityType.Cargo && offerItem.ItemType == ItemType.Cargo)
                            {
                                return true;
                            }
                        }
                    }
                }
                return false;
            }
        }

        [RishValueType]
        public struct BuyProps
        {
            public EntityType entityType;
            public int entityId;
        }

        [RishValueType]
        public struct BuyState
        {
            public bool isHidden;
            public RishList<int> travelerTradeOrderIds;
        }
    }
}