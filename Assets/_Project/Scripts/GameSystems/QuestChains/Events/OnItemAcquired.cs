using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Onboarding.New
{
    public class OnItemAcquired : OnboardingEvent
    {
        public override string Description => "Triggers when the player has ever acquired all the listed items in the past.";
        
        [SerializeField, FormerlySerializedAs("possibleItems")]
        private List<Item> items;

        public override void Activate()
        {
            base.Activate();
            CheckItems();

            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate +=  OnKnowledgeUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnKnowledgeUpdate;
        }

        private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeItemState oldvalue, KnowledgeItemState newvalue)
        {
            if (newvalue.EntityId == Player.LocalEntityId)
            {
                CheckItems();
            }
        }

        private void CheckItems()
        {
            if (items == null)
            {
                Debug.LogError($"Checking an OnItemAcquired event with a null list of items!");
                return;
            }

            foreach (var item in items)
            {
                if (!Discovery.AcquiredItem(item.id))
                {
                    return;
                }
            }

            TriggerEvent();
        }
    }
}
