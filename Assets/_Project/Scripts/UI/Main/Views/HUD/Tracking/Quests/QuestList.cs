using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class QuestList : RishElement, IMountingListener
        {
            private static readonly HashSet<ulong> TrackedQuestEntityIds = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.QuestChainState.OnInsert += QuestChainState_OnInsert;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainState_OnUpdate;

                Setup();
                Dirty();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.QuestChainState.OnInsert -= QuestChainState_OnInsert;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate -= QuestChainState_OnUpdate;
            }

            protected override Element Render()
            {
                var questItems = new Children();
                foreach (var trackedQuestEntityId in TrackedQuestEntityIds.OrderBy(entityId => entityId))
                {
                    questItems.Add(QuestItem.Create(key: trackedQuestEntityId, entityId: trackedQuestEntityId));
                }

                return VStack.Create(
                    gap: 1,
                    children: questItems);
            }

            private static void Setup()
            {
                TrackedQuestEntityIds.Clear();

                foreach (var chain in SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId).Where(x => x.Tracked && !x.Completed))
                {
                    TrackedQuestEntityIds.Add(chain.EntityId);
                }
            }

            private void QuestChainState_OnUpdate(EventContext context, QuestChainState oldRow, QuestChainState newRow)
            {
                if (oldRow.PlayerEntityId != Player.LocalEntityId)
                {
                    return;
                }

                var wasVisible = oldRow.Tracked && !oldRow.Completed;
                var isVisible = newRow.Tracked && !newRow.Completed;

                if (!wasVisible && isVisible)
                {
                    AddTrackedQuest(newRow.EntityId);
                }
                else if (wasVisible && !isVisible)
                {
                    RemoveTrackedQuest(oldRow.EntityId);
                }
            }

            private void QuestChainState_OnInsert(EventContext context, QuestChainState row)
            {
                if (row.PlayerEntityId == Player.LocalEntityId && row.Tracked && !row.Completed)
                {
                    AddTrackedQuest(row.EntityId);
                }
            }

            private void AddTrackedQuest(ulong entityId)
            {
                if (TrackedQuestEntityIds.Add(entityId))
                {
                    Dirty();
                }
            }

            private void RemoveTrackedQuest(ulong entityId)
            {
                if (TrackedQuestEntityIds.Remove(entityId))
                {
                    Dirty();
                }
            }
        }
    }
}