namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public enum Tab
        {
            Items,
            Cargo,
            Creatures,
            Resources,
            Structures,
            Collection,
            Progression,
            // Geography,
            Knowledge,
            // Tutorials,
            Placeables,
            Biomes,
            Count
        }

        public enum EntityDetailTab
        {
            Obtain,
            Use,
            Info,
            Count
        }

        public enum StateFilter
        {
            None,
            Acquired,
            Unacquired,
            Count
        }

        public enum EntityType
        {
            Item,
            Cargo,
            Creature,
            Resource,
            Building,
            Collectible,
            Placeable,
            Biome
        }

        public enum EntitySize
        {
            Small,
            Medium,
            Large
        }
    }
}