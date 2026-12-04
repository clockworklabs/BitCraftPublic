using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnActiveCraftProgress : OnboardingEvent
    {
        [SerializeField]
        private Crafting recipe;

        [SerializeField, Range(0,1)]
        private float progressPercent;

        public override string Description =>
            "Triggers when the player's active craft recipe goes over a certain percentage in progress. Use 0 for " +
            "starting a recipe, and 1 for completing. Set recipe to null for any recipe.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += OnProgressiveActionUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= OnProgressiveActionUpdate;
        }
        
        private void OnProgressiveActionUpdate(EventContext context, ProgressiveActionState oldrow, ProgressiveActionState newrow)
        {
            if (newrow.OwnerEntityId != Player.LocalEntityId)
            {
                return;
            }

            var recipeDesc = CraftingRecipeDesc.Get(newrow.RecipeId);
            if (recipeDesc == null)
            {
                return;
            }
            
            var progress = 1.0f * newrow.Progress / (recipeDesc.ActionsRequired * newrow.CraftCount);
            if (progress < progressPercent)
            {
                return;
            }

            if (recipe != null && newrow.RecipeId != recipe.id)
            {
                return;
            }
            
            TriggerEvent();
        }
    }
}
