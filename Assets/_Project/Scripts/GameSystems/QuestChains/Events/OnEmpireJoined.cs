using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public class OnEmpireJoined : OnboardingEvent
    {
        public override string Description => "Triggers if the player is already in an empire, or when they join an empire.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataStateOnOnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataStateOnOnUpdate;
            Check();
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataStateOnOnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataStateOnOnUpdate;
        }

        private void EmpirePlayerDataStateOnOnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldrow, Global.EmpirePlayerDataState newrow)
        {
            if (newrow.EntityId == Player.LocalEntityId)
            {
                Check();
            }
        }

        private void EmpirePlayerDataStateOnOnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId == Player.LocalEntityId)
            {
                Check();
            }
        }

        private void Check()
        {
            if ((SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId)?.EmpireEntityId ?? 0) != 0)
            {
                TriggerEvent();
            }
        }
    }
}