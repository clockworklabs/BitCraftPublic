using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class EntityConcept : RishElement<EntityConceptProps>
        {
            protected override Element Render() => Props.type switch
            {
                EntityType.Item => ItemConcept.Create(
                    id: Props.id,
                    showItemList: Props.showItemList,
                    selectable: true,
                    selected: Props.selected,
                    hideButtonsInTooltip: true,
                    hideOpenInCompendiumInTooltip: true,
                    advancedAction: Sappy.OnItemClicked),
                EntityType.Cargo => CargoConcept.Create(
                    id: Props.id,
                    selectable: true,
                    selected: Props.selected,
                    hideButtonsInTooltip: true,
                    hideOpenInCompendiumInTooltip: true,
                    action: Sappy.OnClicked),
                EntityType.Creature => CreatureConcept.Create(
                    enemyType: (EnemyType)Props.id,
                    selectable: true,
                    selected: Props.selected,
                    hideButtonsInTooltip: true,
                    hideOpenInCompendiumInTooltip: true,
                    action: Sappy.OnClicked),
                EntityType.Resource => ResourceConcept.Create(
                    id: Props.id,
                    selectable: true,
                    selected: Props.selected,
                    hideButtonsInTooltip: true,
                    hideOpenInCompendiumInTooltip: true,
                    action: Sappy.OnClicked),
                EntityType.Building => BuildingConcept.Create(
                    id: Props.id,
                    selectable: true,
                    selected: Props.selected,
                    hideButtonsInTooltip: true,
                    hideOpenInCompendiumInTooltip: true,
                    action: Sappy.OnClicked),
                EntityType.Collectible => CollectibleConcept.Create(
                    id: Props.id,
                    selectable: true,
                    selected: Props.selected,
                    hideButtonsInTooltip: true,
                    hideOpenInCompendiumInTooltip: true,
                    action: Sappy.OnClicked),
                EntityType.Placeable => PlaceableConcept.Create(
                    id: Props.id,
                    selected: Props.selected,
                    action: Sappy.OnClicked),
                EntityType.Biome => BiomeDesc.Get((Biome)Props.id).IsVisibleInCompendium()
                    ? SmallButton.Create(
                        label: BiomeDesc.Get((Biome)Props.id)?.Name,
                        action: Sappy.OnClicked)
                    : Element.Null
            };

            [SapTarget]
            private void OnItemClicked(ItemType itemType, int itemId) => Props.clickAction?.Invoke(itemType == ItemType.Item ? EntityType.Item : EntityType.Cargo, itemId);

            [SapTarget]
            private void OnClicked() => Props.clickAction?.Invoke(Props.type, Props.id);
        }

        [RishValueType]
        public struct EntityConceptProps
        {
            public EntityType type;
            public int id;
            public bool showItemList;
            public bool selected;

            [IgnoreComparison]
            public Action<EntityType, int> clickAction;
        }
    }
}