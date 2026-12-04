using System.Linq;
using BitCraft.StaticData;

namespace BitCraft.Spacetime
{
    public static class PlayerActionTypeExtension
    {
        public static PlayerActionLayer GetLayer(this PlayerActionType actionType)
        {
#if UNITY_EDITOR
            return StaticDataCache<PlayerAction>.Get()
                .FirstOrDefault(a => a.type == actionType)
                ?.layer ?? PlayerActionLayer.Base;
#else
            return SpacetimeService.conn.Db.PlayerActionDesc.ActionTypeId.Find((int)actionType)?.Layer ??
                   PlayerActionLayer.Base;
#endif
        }
    }
}