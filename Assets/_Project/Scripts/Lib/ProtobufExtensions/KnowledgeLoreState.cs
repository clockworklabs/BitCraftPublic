using System.Linq;
using BitCraft.UI.Randy;

namespace BitCraft.Spacetime
{
    public partial class KnowledgeLoreState
    {
        public static void RegisterHandlers()
        {
            SpacetimeService.conn.Db.KnowledgeLoreState.OnUpdate += KnowledgeLoreState_OnUpdate;
        }

        private static void KnowledgeLoreState_OnUpdate(EventContext dbEvent, KnowledgeLoreState oldValue, KnowledgeLoreState newValue)
        {
            if (newValue.EntityId == Player.LocalEntityId)
            {
                // Open compendium on newly discovered entry
                foreach (var v in newValue.Entries)
                {
                    if (!oldValue.Entries.Any(e => e.Id == v.Id))
                    {
                        UIState.Open(ModalType.Compendium, new CompendiumModalProps
                        {
                            initialTab = CompendiumModal.Tab.Knowledge,
                            initialSelectedEntityId = v.Id
                        });
                        return;
                    }
                }
                // Open compendium on updated Lore.

            }
        }

        public static KnowledgeLoreState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeLoreState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeLoreState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeLoreState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}