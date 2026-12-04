using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        [RishValueType]
        public struct KnowledgeInfo
        {
            public int id;
            public RishString name;
            public RishString tag;
        }
    }
}