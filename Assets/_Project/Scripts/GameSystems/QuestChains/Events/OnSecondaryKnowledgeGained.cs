using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnSecondaryKnowledgeGained : OnboardingEvent
    {
        [SerializeField, Required]
        private SecondaryKnowledge knowledge;

        public override string Description => "Triggers when the player gains a certain Secondary Knowledge.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate +=  KnowledgeSecondaryStateOnUpdate;

            var state = SpacetimeService.conn.Db.KnowledgeSecondaryState.EntityId.Find(Player.LocalEntityId);
            if (state != null)
            {
                Check(SpacetimeService.conn.Db.KnowledgeSecondaryState.EntityId.Find(Player.LocalEntityId));
            }
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate -= KnowledgeSecondaryStateOnUpdate;
        }

        private void KnowledgeSecondaryStateOnUpdate(EventContext dbEvent, KnowledgeSecondaryState oldvalue, KnowledgeSecondaryState newvalue)
        {
            if (newvalue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Check(newvalue);
        }

        private void Check(KnowledgeSecondaryState state)
        {
            if (state.Entries.Any(e => e.Id == knowledge.id))
            {
                TriggerEvent();
            }
        }
    }
}