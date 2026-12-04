using BitCraft.Spacetime;
using UnityEngine;
using BitCraft.StaticData;
using Sirenix.OdinInspector;

namespace BitCraft.Onboarding.New
{
    public class OnSatiationReached : OnboardingEvent
    {
        [SerializeField, ToggleButtons("Less Than", "Greater Than"), HorizontalGroup, LabelText("Satiation")]
        private bool lessThan;
        
        [SerializeField, HorizontalGroup, HideLabel]
        private float threshold;

        public override string Description => "Triggers when the player's satiation level goes above or below a certain value.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.SatiationState.OnUpdate += OnSatiationUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.SatiationState.OnUpdate -= OnSatiationUpdate;
        }
        
        private void OnSatiationUpdate(EventContext context, SatiationState oldrow, SatiationState newrow)
        {
            if (newrow.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (lessThan && newrow.Satiation < threshold)
            {
                TriggerEvent();
            }

            if (!lessThan && newrow.Satiation > threshold)
            {
                TriggerEvent();
            }
        }
    }
}