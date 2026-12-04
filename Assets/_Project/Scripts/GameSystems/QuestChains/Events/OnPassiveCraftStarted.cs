using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnPassiveCraftStarted : OnboardingEvent
    {
        [SerializeField]
        private Crafting recipe;

        public override string Description =>
            "Triggers when the player starts a passive craft recipe. Leave the recipe field blank for this to trigger " +
            "for any recipe.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.PassiveCraftState.OnInsert += OnPassiveCraftInsert;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.PassiveCraftState.OnInsert -= OnPassiveCraftInsert;
        }

        private void OnPassiveCraftInsert(EventContext dbEvent, PassiveCraftState insertedValue)
        {
            if (insertedValue.OwnerEntityId != Player.LocalEntityId)
            {
                return;
            }

            if (recipe == null || insertedValue.RecipeId == recipe.id)
            {
                TriggerEvent();
            }
        }
    }
}
