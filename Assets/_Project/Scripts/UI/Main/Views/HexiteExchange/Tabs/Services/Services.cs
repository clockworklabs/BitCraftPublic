using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class Services : RishElement<ServicesProps, ServicesState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                using (ManagedContext.New())
                {
                    var listings = new RishList<ListingInfo>();
                    foreach (var entry in SpacetimeService.conn.Db.PremiumServiceDesc.Iter().Where(x => x.IsEnabled).OrderBy(x => x.Price))
                    {
                        listings.Add(entry);
                    }

                    SetListings(listings);
                }
            }
            void IMountingListener.ElementWillUnmount() { }
            
            protected override Element Render()
            {
                var listings = new Children();
                foreach (var info in State.listings)
                {
                    listings.Add(ListingTile.Create(
                        key: (ulong)info.id,
                        className: "absolute-fill",
#if !BITCRAFT_PRODUCTION
                        // isDisabled: true,
#endif
                        info: info,
                        action: SappyProps.SelectionAction));
                }
                
                return Screen.Create(
                    tab: Tab.Services,
                    shards: Props.shards,
                    content: HScrollView.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        elementsSize: 624,
                        showOverflow: true,
                        children: listings));
            }
        }

        [RishValueType]
        public struct ServicesProps
        {
            public uint shards;
            public Action<ListingInfo> selectionAction;
        }

        [RishValueType]
        public struct ServicesState
        {
            public RishList<ListingInfo> listings;
        }
    }
}