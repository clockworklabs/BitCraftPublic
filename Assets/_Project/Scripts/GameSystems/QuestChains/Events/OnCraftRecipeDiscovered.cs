using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCraftRecipeDiscovered : OnboardingEvent
    {
        [SerializeField, Required]
        private Crafting recipe;

        public override string Description => "Triggers when the player discovers a certain crafting recipe.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate +=  KnowledgeCraftStateOnUpdate;
            Check();
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= KnowledgeCraftStateOnUpdate;
        }

        private void KnowledgeCraftStateOnUpdate(EventContext update, KnowledgeCraftState oldvalue, KnowledgeCraftState newvalue)
        {
            if (newvalue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Check();
        }

        private void Check()
        {
            if (Discovery.DiscoveredCrafting(recipe.id))
            {
                TriggerEvent();
            }
        }
    }
}