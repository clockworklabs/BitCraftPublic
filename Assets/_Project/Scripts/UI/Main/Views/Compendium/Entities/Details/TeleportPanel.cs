using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddTeleportPanels()
            {
                var db = connection.Db;
                foreach (var item in db.TeleportItemDesc.Iter())
                {
                    yield return null;
                    Add("Teleport", One(Item(item.Id)), order: 25);
                }
            }
        }
    }
}