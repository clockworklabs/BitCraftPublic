using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class CollectiblesGrid : RishElement<CollectiblesGridProps>
        {
            protected override Element Render()
            {
                var pockets = new Children();

                foreach (var collectibleInfo in Props.collectibles)
                {
                    var collectibleDesc = CollectibleDesc.Get(collectibleInfo.id);

                    pockets.Add(collectibleDesc.CollectibleType switch
                    {
                        CollectibleType.Deployable => DeployablePocket.Create(
                            index: collectibleInfo.index,
                            id: collectibleInfo.id,
                            isActivated: collectibleInfo.isActivated,
                            quantity: collectibleInfo.quantity,
                            locked: collectibleDesc.Locked),

                        CollectibleType.Pet => PetPocket.Create(
                            index: collectibleInfo.index,
                            id: collectibleInfo.id,
                            isActivated: collectibleInfo.isActivated,
                            quantity: collectibleInfo.quantity,
                            locked: collectibleDesc.Locked),

                        CollectibleType.HousingFloor => HousingItemPocket.Create(
                            index: collectibleInfo.index,
                            id: collectibleInfo.id,
                            isActivated: collectibleInfo.isActivated,
                            quantity: collectibleInfo.quantity,
                            locked: collectibleDesc.Locked),
                        CollectibleType.HousingWalls => HousingItemPocket.Create(
                            index: collectibleInfo.index,
                            id: collectibleInfo.id,
                            isActivated: collectibleInfo.isActivated,
                            quantity: collectibleInfo.quantity,
                            locked: collectibleDesc.Locked),

                        CollectibleType.Emote => AppearancePocket.Create(
                            index: collectibleInfo.index,
                            id: collectibleInfo.id,
                            isActivated: collectibleInfo.isActivated,
                            quantity: collectibleInfo.quantity,
                            locked: collectibleDesc.Locked),

                        _ => AppearancePocket.Create(
                            index: collectibleInfo.index,
                            id: collectibleInfo.id,
                            isActivated: collectibleInfo.isActivated,
                            quantity: collectibleInfo.quantity,
                            locked: false),
                    });
                }

                return GridScrollView.Create(
                    className: "flex-grow-1",
                    elementsPerRow: 5,
                    children: pockets,
                    scrollBarOverlapsContent: true,
                    gap: 1
                );
            }
        }

        [RishValueType]
        public struct CollectiblesGridProps
        {
            public RishList<CollectibleInfo> collectibles;
        }
    }
}