using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnBuffGained : OnboardingEvent
    {
        [SerializeField]
        private Buff buff;

        public override string Description => "Triggers whenever the player has a certain buff on them.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += ActiveBuffsTable_OnUpdate;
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
                if (buff.BuffStartTimestamp.Value > 0 && buff.BuffId == this.buff.id)
                {
                    TriggerEvent();
                    break;
                }
            }
        }
    }
}