using BitCraft.Spacetime;

namespace BitCraft.MobMonitor
{
    // Idle is a state where the entity has no knowledge of any threat or target around it. It will act according to its nature.
    internal class IdleState : AIState
    {
        public IdleState(StateMachine sm) : base(sm) { }

        public override (Transition?, float?) Tick(bool act)
        {
            if (IsMovingOutOfLights)
            {
                return (Transition.AvoidLights, 0f);
            }

            if (Threatened)
            {
                return (Transition.Combat, 0f);
            }

            // Something entered my personal space. I don't like that. Probably.
            if (entity.awareness.Any(kvp => kvp.Value.interestScore > 0))
            {
                return (Transition.Awareness, null);
            }

            if (!entity.InHerdRadius(entity.position))
            {
                if (entity.InHerdRadius(entity.lastIdlePosition))
                {
                    MobMonitor.TrackingLog(entity.entityId, $"became idle outside herd radius. Will evade towards its last safe point");
                    return (Transition.Evasion, 0f);
                }

                // Move back within detection radius
                MobMonitor.TrackingLog(entity.entityId, $"became idle outside herd radius, and last idle point is also outside herd radius. Move randomly towards herd.");
                if (entity.PickRandomDestination(10f, 30f, out var destinationTile))
                {
                    if (entity.StartMove(destinationTile, entity.minSpeed, 0, entity.AvoidsLight()))
                    {
                        return (null, Time.RealtimeSinceStartup + RandomUtil.Range(3f, 5f));
                    }
                }
                return (null, null);
            }

            if (act) 
            { 
                // Moves every now and then.
                entity.StampIdlePosition();
                if (MobMonitor.GetHerd(entity.herdEntityId, out var herd) && herd.playerCount == 0)
                {
                    // Skip this update as there's no player in the herd's vicinity
                    return (null, Time.RealtimeSinceStartup + RandomUtil.Range(10f, 30f));
                }
            }


            return (null, null);
        }
    }
}