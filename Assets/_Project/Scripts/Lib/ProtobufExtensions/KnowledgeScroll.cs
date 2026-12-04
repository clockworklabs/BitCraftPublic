using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;

namespace BitCraft.Spacetime
{
    public partial class KnowledgeScrollDesc
    {
        public static IEnumerable<KnowledgeScrollDesc> Enumerator => SpacetimeService.conn.Db.KnowledgeScrollDesc.Iter();

        public int PrimaryKey => ItemId;

        private ItemDesc _item;
        public ItemDesc Item => _item ??= ItemDesc.Get(ItemId);

        public static List<KnowledgeScrollDesc> DefaultKnowledge => _defaultKnowledge ??=
            SpacetimeService.conn.Db.KnowledgeScrollDesc.KnownByDefault.Filter(true).ToList();
        private static List<KnowledgeScrollDesc> _defaultKnowledge;

        public static KnowledgeScrollDesc Get(int id)
        {
            return SpacetimeService.conn.Db.KnowledgeScrollDesc.ItemId.Find(id);
        }
        public static bool TryGet(int id, out KnowledgeScrollDesc result)
        {
            result = Get(id);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static KnowledgeScrollDesc GetByTitle(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Title, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByTitle(string name, out KnowledgeScrollDesc result) => TryGetByTitle(name, null, out result);
        public static bool TryGetByTitle(string name, Language language, out KnowledgeScrollDesc result)
        {
            result = GetByTitle(name, language);
            return result != null;
        }

        public static KnowledgeScrollDesc GetBySecondaryKnowledge(int id) => Enumerator.FirstOrDefault(k => k.SecondaryKnowledgeId == id);

        public static bool TryGetBySecondaryKnowledge(int id, out KnowledgeScrollDesc knowledge)
        {
            knowledge = GetBySecondaryKnowledge(id);

            return knowledge != null;
        }
    }
}