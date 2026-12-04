using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EquipmentPresetState
    {
        public static IEnumerable<EquipmentPresetState> Get(ulong playerEntityId) => SpacetimeService.conn.Db.EquipmentPresetState.PlayerEntityId.Filter(playerEntityId);

        public static EquipmentPresetState Get(ulong playerEntityId, int index) => Get(playerEntityId).FirstOrDefault(x => x.Index == index);

        public static int GetActiveIndex(ulong playerEntityId) => Get(playerEntityId).FirstOrDefault(preset => preset.Active)?.Index ?? 0;
    }
}