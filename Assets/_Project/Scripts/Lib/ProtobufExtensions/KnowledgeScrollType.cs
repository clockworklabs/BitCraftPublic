using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class KnowledgeScrollTypeDesc
    {
        public static IEnumerable<KnowledgeScrollTypeDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.KnowledgeScrollTypeDesc.Iter();
            }
        }

        public static int LoreScrollType { get; private set; }

        public int PrimaryKey => Id;

        public static KnowledgeScrollTypeDesc Get(int id)
        {
            return SpacetimeService.conn.Db.KnowledgeScrollTypeDesc.Id.Find(id);
        }
    }
}
