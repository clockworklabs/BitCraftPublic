using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class TravelerTaskDesc
    {
        public static IEnumerable<TravelerTaskDesc> Enumerator => SpacetimeService.conn.Db.TravelerTaskDesc.Iter();

        public int PrimaryKey => Id;

        public static TravelerTaskDesc Get(int id) => SpacetimeService.conn.Db.TravelerTaskDesc.Id.Find(id);
        public static bool TryGet(int id, out TravelerTaskDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }
    }
}