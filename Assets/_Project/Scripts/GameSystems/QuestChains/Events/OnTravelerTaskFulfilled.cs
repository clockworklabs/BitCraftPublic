using BitCraft.Spacetime;
using UnityEngine;
using BitCraft.StaticData;
using SpacetimeDB;

namespace BitCraft.Onboarding.New
{
    public class OnTravelerTaskFulfilled : OnboardingEvent
    {
        [SerializeField]
        private NpcType npc;

        public override string Description => "Triggers when the player fulfills a traveler's task. Set to None for " +
                                              "any traveler.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.TravelerTaskState.OnUpdate += TravelerTaskStateOnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.TravelerTaskState.OnUpdate -= TravelerTaskStateOnUpdate;
        }

        private void TravelerTaskStateOnUpdate(EventContext context, TravelerTaskState oldrow, TravelerTaskState newrow)
        {
            if (newrow.PlayerEntityId != Player.LocalEntityId)
            {
                return;
            }

            if (npc != NpcType.None && newrow.TravelerId != (int)npc)
            {
                return;
            }

            if (context is { Event: Event<Reducer>.Reducer { ReducerEvent: { Reducer: Reducer.PlayerCompleteTask } } })
            {
                TriggerEvent();
            }
        }
    }
}