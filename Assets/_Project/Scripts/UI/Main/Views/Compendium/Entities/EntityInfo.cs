using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        [RishValueType]
        public struct EntityInfo
        {
            public int id;
            public RishString name;
            public bool acquired;
            public Tier tier;
            public Rarity rarity;
        }
    }
}