using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class PlayerHousingDesc
    {
        public static IEnumerable<PlayerHousingDesc> Enumerator => SpacetimeService.conn.Db.PlayerHousingDesc.Iter();

        public static PlayerHousingDesc Get(int secondaryKnowledgeId) => SpacetimeService.conn.Db.PlayerHousingDesc.SecondaryKnowledgeId.Find(secondaryKnowledgeId);

        public static bool TryGet(int secondaryKnowledgeId, out PlayerHousingDesc result)
        {
            result = Get(secondaryKnowledgeId);
            return result != null;
        }
    }
}