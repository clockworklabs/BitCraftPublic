using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class EntityInstance : RishElement<EntityInstanceProps>
        {
            protected override Element Render() => Props.type switch
            {
                EntityType.Item => ItemInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    selectable: Props.selectable,
                    hideOpenInCompendiumInTooltip: true,
                    advancedAction: Sappy.OnItemClicked),
                EntityType.Cargo => CargoInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    selectable: Props.selectable,
                    hideOpenInCompendiumInTooltip: true,
                    action: Sappy.OnClicked)
            };

            [SapTarget]
            private void OnItemClicked(ItemType itemType, int itemId) => Props.clickAction?.Invoke(itemType == ItemType.Item ? EntityType.Item : EntityType.Cargo, itemId);

            [SapTarget]
            private void OnClicked() => Props.clickAction?.Invoke(Props.type, Props.id);
        }

        [RishValueType]
        public struct EntityInstanceProps
        {
            public EntityType type;
            public int id;
            public QuantityRange quantity;
            public bool selectable;

            [IgnoreComparison]
            public Action<EntityType, int> clickAction;
        }
    }
}