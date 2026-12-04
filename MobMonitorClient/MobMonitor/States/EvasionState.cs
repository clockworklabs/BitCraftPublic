namespace BitCraft.MobMonitor
{
    // Evasion is a state where the entity is returning to a safe position, either because it turned idle outside its herd
    // (after running away to safety) or because none of the targets around it are reachable.
    internal class EvasionState : AIState
    {
        public EvasionState(StateMachine sm) : base(sm) { }

        public override (Transition?, float?) Tick(bool act)
        {
            // In dungeons, you can leave Evasion state by detecting something
            if (entity.localTile.Dimension != Dimensions.OVERWORLD)
            {
                // Something entered my personal space. I don't like that. Probably.
                if (entity.awareness.Any(kvp => kvp.Value.interestScore > 0))
                {
                    return (Transition.Awareness, null);
                }
            }

            if (act)
            {
                MobMonitor.TrackingLog(entity.entityId, $"returning to its last safe position ({entity.lastIdlePosition.DistanceTo(entity.position)} distance left)");
                if (!entity.InHerdRadius(entity.lastIdlePosition))
                {
                    Log.Verbose($"For some reason the mob was idling outside its herd. Reset its destination to the center of the herd.");
                    entity.lastIdlePosition = entity.herdLocation;
                }

                // Move towards the idle position
                if (entity.lastIdlePosition.DistanceTo(entity.position) > 30)
                {
                    // Find a point towards the last idle position
                    var start = entity.position.ToCenterPositionVector2();
                    var end = entity.lastIdlePosition.ToCenterPositionVector2();
                    var d = (end - start).normalized;
                    var p = start + d * RandomUtil.Range(30, 50) * HexMetrics.InnerRadius;   // Add some variance in case a distance of exactly 30 is blocked
                    if (!entity.StartMove(FloatHexTile.FromPosition(p, entity.lastIdlePosition.Dimension), entity.maxSpeed, 0, false))
                    {
                        return (Transition.Idle, null);
                    }
                }
                else
                {
                    if (entity.lastIdlePosition.DistanceTo(entity.localTile) <= 1f)
                    {
                        return (Transition.Idle, null);
                    }

                    if (!entity.StartMove(entity.lastIdlePosition, entity.maxSpeed, 0, false))
                    {
                        return (Transition.Idle, null);
                    }
                }

                if (!entity.IsMoving)
                {
                    return (Transition.Idle, null);
                }

                return (null, Time.RealtimeSinceStartup + 5f);
            }

            // Simply return towards origin no matter what.
            return (null, null);
        }
    }
}