using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class FurnitureEmoteDesc
    {
        public static IEnumerable<FurnitureEmoteDesc> Enumerator => SpacetimeService.conn.Db.FurnitureEmoteDesc.Iter();

        public static FurnitureEmoteDesc Get(int emoteId) => SpacetimeService.conn.Db.FurnitureEmoteDesc.EmoteId.Find(emoteId);
        public static bool TryGet(int emoteId, out FurnitureEmoteDesc result)
        {
            result = Get(emoteId);
            return result != null;
        }
    }
}
