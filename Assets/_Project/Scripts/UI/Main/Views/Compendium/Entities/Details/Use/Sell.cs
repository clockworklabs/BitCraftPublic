using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class Sell : RishElement<SellProps, SellState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => !State.isHidden
                ? BuyOrSellContent.Create(
                    title: "Sell",
                    text: "May be sold to",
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
                        if (!TravelerRequiresEntity(travelerTradeOrderDesc))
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

            private bool TravelerRequiresEntity(TravelerTradeOrderDesc travelerTradeOrderDesc)
            {
                if (Props.entityType == EntityType.Item || Props.entityType == EntityType.Cargo)
                {
                    foreach (var offerItem in travelerTradeOrderDesc.RequiredItems)
                    {
                        if (offerItem.ItemId == Props.entityId)
                        {
                            if (offerItem.ItemType == ItemType.Item && Props.entityType == EntityType.Item)
                            {
                                return true;
                            }
                            if (offerItem.ItemType == ItemType.Cargo && Props.entityType == EntityType.Cargo)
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
        public struct SellProps
        {
            public EntityType entityType;
            public int entityId;
        }

        [RishValueType]
        public struct SellState
        {
            public bool isHidden;
            public RishList<int> travelerTradeOrderIds;
        }
    }
}