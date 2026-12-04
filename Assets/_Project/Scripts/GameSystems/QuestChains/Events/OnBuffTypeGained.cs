using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnBuffTypeGained : OnboardingEvent
    {
        [SerializeField]
        private BuffCategory buffType;

        public override string Description => "Triggers when a certain buff type appears on the player.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate +=  ActiveBuffsTable_OnUpdate;
            CheckBuffs(Player.Local.ActiveBuffState);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= ActiveBuffsTable_OnUpdate;
        }

        private void ActiveBuffsTable_OnUpdate(EventContext dbEvent, ActiveBuffState oldValue, ActiveBuffState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            CheckBuffs(newValue);
        }

        private void CheckBuffs(ActiveBuffState buffState)
        {
            foreach (var buff in buffState.ActiveBuffs)
            {
                if (buff.BuffStartTimestamp.Value > 0 && BuffDesc.Get(buff.BuffId)?.BuffTypeId == (int)buffType)
                {
                    TriggerEvent();
                    break;
                }
            }
        }
    }
}
