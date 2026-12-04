using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnProspectingStarted : OnboardingEvent
    {
        [SerializeField]
        private Prospecting prospecting;

        public override string Description =>
            "Triggers when the local player starts or joins the selected prospecting activity.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ProspectingState.OnInsert += ProspectingStateOnInsert;
            SpacetimeService.conn.Db.ProspectingState.OnUpdate += ProspectingStateOnUpdate;

            var current = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
            Check(current);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.ProspectingState.OnInsert -= ProspectingStateOnInsert;
            SpacetimeService.conn.Db.ProspectingState.OnUpdate -= ProspectingStateOnUpdate;
        }

        private void ProspectingStateOnInsert(EventContext context, ProspectingState row)
        {
            Check(row);
        }

        private void ProspectingStateOnUpdate(EventContext context, ProspectingState oldRow, ProspectingState newRow)
        {
            Check(newRow);
        }

        private void Check(ProspectingState row)
        {
            if (row == null || row.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (prospecting == null || row.ProspectingId == prospecting.id)
            {
                TriggerEvent();
            }
        }
    }
}