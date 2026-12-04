using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;

namespace BitCraft.Onboarding.New
{
    public class CompletionConditionListener
    {
        public bool Complete { get; private set; }
        private List<QuestStageCompletionCondition> _conditions;

        public CompletionConditionListener(List<QuestStageCompletionCondition> conditions)
        {
            _conditions = conditions;
            Complete = AreConditionsMet();

            // todo others.
            SpacetimeService.conn.Db.InventoryState.OnInsert += InventoryStateOnInsert;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryStateOnOnUpdate;
            SpacetimeService.conn.Db.VaultState.OnUpdate += VaultStateOnUpdate;
            SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate += KnowledgeSecondaryStateOnOnUpdate;
        }

        public void Cleanup()
        {
            SpacetimeService.conn.Db.InventoryState.OnInsert -= InventoryStateOnInsert;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryStateOnOnUpdate;
            SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultStateOnUpdate;
            SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate -= KnowledgeSecondaryStateOnOnUpdate;
        }

        private bool AreConditionsMet()
        {
            if (Complete || _conditions == null)
            {
                return true;
            }

            foreach (var cond in _conditions)
            {
                if (!cond.IsMet())
                {
                    return false;
                }
            }
            return true;
        }

        private void InventoryStateOnOnUpdate(EventContext context, InventoryState oldrow, InventoryState newrow)
        {
            InventoryStateOnInsert(context, newrow);
        }

        private void InventoryStateOnInsert(EventContext context, InventoryState inventory)
        {
            if (!inventory.IsOwnedByPlayerOrTheirDeployable(Player.Local))
            {
                return;
            }
            Complete = AreConditionsMet();
        }

        private void VaultStateOnUpdate(EventContext context, VaultState oldrow, VaultState newrow)
        {
            if (newrow.EntityId != Player.LocalEntityId)
            {
                return;
            }
            Complete = AreConditionsMet();
        }

        private void KnowledgeSecondaryStateOnOnUpdate(EventContext context, KnowledgeSecondaryState oldrow, KnowledgeSecondaryState newrow)
        {
            if (newrow.EntityId != Player.LocalEntityId)
            {
                return;
            }
            Complete = AreConditionsMet();
        }
    }
}