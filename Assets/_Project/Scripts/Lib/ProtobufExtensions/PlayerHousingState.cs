using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Global
{
    public partial class PlayerHousingState
    {
        public static PlayerHousingState Get(ulong entityId) => SpacetimeService.global.Db.PlayerHousingState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PlayerHousingState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}

namespace BitCraft.Spacetime
{
    public partial class PlayerHousingState
    {
        public static IEnumerable<PlayerHousingState> Enumerator => SpacetimeService.conn.Db.PlayerHousingState.Iter();

        public static PlayerHousingState Get(ulong entityId) => SpacetimeService.conn.Db.PlayerHousingState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PlayerHousingState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PlayerHousingState Current
        {
            get
            {
                var network = DimensionNetworkState.Get(Dimensions.CurrentDimensionId);
                if (network == null)
                {
                    return null;
                }
                var housing = SpacetimeService.conn.Db.PlayerHousingState.Iter().FirstOrDefault(ph => ph.NetworkEntityId == network.EntityId);
                return housing;
            }
        }

        public PlayerHousingCustomizationState Customization => SpacetimeService.conn.Db.PlayerHousingCustomizationState.EntityId.Find(EntityId);

    }
}