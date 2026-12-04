using BitCraft.Spacetime;
using UnityEngine;
using BitCraft.StaticData;

namespace BitCraft.Onboarding.New
{
    public class OnFoodEaten : OnboardingEvent
    {
        [SerializeField]
        private Food food;

        private bool AllowAnyFood => food == null;

        public override string Description => "Triggers when the player eats this specific food id. If food is null, triggers when anything is eaten.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Reducers.OnEat += OnEatEvent;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Reducers.OnEat -= OnEatEvent;
        }
        
        private void OnEatEvent(ReducerEventContext reducerEvent, PlayerEatRequest request)
        {
            var entityId = UserState.GetPlayerEntityId(reducerEvent);
            if (entityId != Player.LocalEntityId)
            {
                return;
            }
            
            if (AllowAnyFood)
            {
                TriggerEvent();
                return;
            }
            
            if (Player.Local.Inventory.Pockets[request.PocketIndex].Contents != null &&
                Player.Local.Inventory.Pockets[request.PocketIndex].Contents.ItemType == ItemType.Item &&
                Player.Local.Inventory.Pockets[request.PocketIndex].Contents.ItemId == food.id)
            {
                TriggerEvent();
            }
        }
    }
}