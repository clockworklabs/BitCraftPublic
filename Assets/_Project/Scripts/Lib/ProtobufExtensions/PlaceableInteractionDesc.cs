using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class PlaceableInteractionDesc
    {
        public static IEnumerable<PlaceableInteractionDesc> Enumerator => SpacetimeService.conn.Db.PlaceableInteractionDesc.Iter();

        public static PlaceableInteractionDesc Get(int id) => SpacetimeService.conn.Db.PlaceableInteractionDesc.Id.Find(id);

        public static bool TryGet(int id, out PlaceableInteractionDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static IEnumerable<PlaceableInteractionDesc> GetByPlaceable(int placeableId) => SpacetimeService.conn.Db.PlaceableInteractionDesc.PlaceableId.Filter(placeableId).OrderBy(x => x.Id);
    }
}