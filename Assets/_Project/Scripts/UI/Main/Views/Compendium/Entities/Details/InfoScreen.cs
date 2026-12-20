using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class InfoScreen : RishElement<InfoScreenProps>
        {
            protected override Element Render() => Div.Create(
                className: "mt-2",
                children: Props.entityType switch
                {
                    EntityType.Item => ItemInfo.Create(id: Props.entityId, hideOpenInCompendium: true),
                    EntityType.Cargo => CargoInfo.Create(id: Props.entityId, hideOpenInCompendium: true, filterCompendiumRecipes: true, selectable: true, action: Sappy.OnItemClicked),
                    EntityType.Creature => CreatureInfo.Create(type: (EnemyType)Props.entityId, hideOpenInCompendium: true),
                    EntityType.Resource => ResourceInfo.Create(id: Props.entityId, hideOpenInCompendium: true, filterCompendiumRecipes: true, selectable: true, action: Sappy.OnItemClicked),
                    EntityType.Building => BuildingInfo.Create(id: Props.entityId, hideOpenInCompendium: true, filterCompendiumRecipes: true, selectable: true, action: Sappy.OnItemClicked),
                    EntityType.Collectible => CollectibleInfo.Create(id: Props.entityId, hideOpenInCompendium: true),
                    EntityType.Biome => P.Create(text: BiomeDesc.Get((Biome)Props.entityId)?.Description),
                    EntityType.Placeable => P.Create(text: SpacetimeService.conn.Db.PlaceableDesc.Id.Find(Props.entityId)?.Description)
                });

            [SapTarget]
            private void OnItemClicked(ItemType itemType, int itemId) => Props.entityNavigationAction?.Invoke(itemType == ItemType.Item ? EntityType.Item : EntityType.Cargo, itemId);
        }

        [RishValueType]
        public struct InfoScreenProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }
    }
}