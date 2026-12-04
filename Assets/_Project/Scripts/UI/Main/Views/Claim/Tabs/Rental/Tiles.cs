using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class Tiles : RishElement<ListingsProps>
        {
            protected override Element Render()
            {
                var rentalOpeningsChildren = new Children();
                foreach (var rentalEntityId in Props.rentals)
                {
                    rentalOpeningsChildren.Add(Tile.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: rentalEntityId,
                        onOverlay: OnOverlay));
                }

                return VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(text: Props.title),
                        rentalOpeningsChildren
                    });
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(new ModalOverlay
            {
                border = RTLDetails.Balanced(),
                content = content
            });
        }

        [RishValueType]
        public struct ListingsProps
        {
            public ulong claimEntityId;
            public RishString title;
            public RishList<ulong> rentals;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}