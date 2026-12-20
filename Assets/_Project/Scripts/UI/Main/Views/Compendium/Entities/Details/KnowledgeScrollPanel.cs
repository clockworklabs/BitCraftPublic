using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddKnowledgeScrollPanels()
            {
                var db = connection.Db;
                foreach (var scroll in db.KnowledgeScrollDesc.Iter())
                {
                    yield return null;
                    Add("Learn knowledge", One(Item(scroll.ItemId)), order: 30);
                }
            }
        }
    }
}