using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ToolDesc
    {
        public static IEnumerable<ToolDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.ToolDesc.Iter();
            }
        }

        public int PrimaryKey => ItemId;

        public static IEnumerable<ToolDesc> Get(int itemId)
        {
            return SpacetimeService.conn.Db.ToolDesc.ItemId.Filter(itemId);
        }

        public static bool TryGet(int id, out ToolDesc tool)
        {
            tool = Get(id).FirstOrDefault();

            return tool != null;
        }

        public static bool IsTool(int itemId)
        {
            return Get(itemId).Any();
        }

        public static int ToolbeltPocketIndex(int itemId)
        {
            return Get(itemId).First().ToolType - 1;
        }

        public static bool TryGetEquippedMallet(out ToolDesc tool)
        {
            var malletType = SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find(0);
            var toolItem = Player.Local.Toolbelt.GetPocketContents(malletType.Id - 1);
            return TryGet(toolItem?.ItemId ?? 0, out tool);
        }
    }
}
