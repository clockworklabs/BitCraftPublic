using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class PlayerActionState
    {
        public static PlayerActionState GetBaseLayer(ulong entityId) => GetLayer(entityId, PlayerActionLayer.Base);

        public static PlayerActionState GetUpperBodyLayer(ulong entityId) => GetLayer(entityId, PlayerActionLayer.UpperBody);

        public static PlayerActionState GetLayer(ulong entityId, PlayerActionLayer layer)
        {
            //While logging out and logging back in conn is null
            //and players may still trigger the input system which 
            //in some cases lands here.
            if (SpacetimeService.conn == null)
            {
                return null;
            }

            return SpacetimeService.conn.Db.PlayerActionState.EntityId.Filter(entityId).FirstOrDefault(x => x.Layer == layer);
        }

        public static bool TryGetBase(ulong entityId, out PlayerActionState result)
        {
            result = GetBaseLayer(entityId);
            return result != null;
        }

        public float DurationFloat => Duration / 1000f;
    }
}