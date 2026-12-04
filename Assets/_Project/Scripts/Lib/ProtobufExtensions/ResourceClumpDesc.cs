using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class ResourceClumpDesc
    {
        public static IEnumerable<ResourceClumpDesc> Enumerator => SpacetimeService.conn.Db.ResourceClumpDesc.Iter();

        public static ResourceClumpDesc Get(int id) => SpacetimeService.conn.Db.ResourceClumpDesc.Id.Find(id);
        public static bool TryGet(int id, out ResourceClumpDesc result)
        {
            result = Get(id);
            return result != null;
        }
    }
}