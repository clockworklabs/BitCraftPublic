using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class ToolTypeDesc
    {
        public static IEnumerable<ToolTypeDesc> Enumerator => SpacetimeService.conn.Db.ToolTypeDesc.Iter();

        public int PrimaryKey => Id;

        public static ToolTypeDesc Get(int id) => SpacetimeService.conn.Db.ToolTypeDesc.Id.Find(id);
        public static bool TryGet(int id, out ToolTypeDesc value)
        {
            value = Get(id);
            return value != null;
        }
    }
}