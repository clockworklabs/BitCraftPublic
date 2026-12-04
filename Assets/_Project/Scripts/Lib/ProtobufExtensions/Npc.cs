using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class NpcDesc
    {
        public static IEnumerable<NpcDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.NpcDesc.Iter();
            }
        }

        public int PrimaryKey => NpcType;

        public static NpcDesc Get(NpcType type) => SpacetimeService.conn.Db.NpcDesc.NpcType.Find((int)type);
        public static bool TryGet(NpcType type, out NpcDesc result)
        {
            result = Get(type);
            return result != null;
        }

        public static NpcDesc FindByNpcType(NpcType type)//DAB Note: remove this when STDB fixes this bug
        {
            var npcIntType = (int)type;
            return SpacetimeService.conn.Db.NpcDesc.Iter().Where(a => a.NpcType == npcIntType).FirstOrDefault();
        }
    }
}