using BitCraft.Spacetime;

namespace BitCraft.MobMonitor
{
    // Evasion is a state where the entity is returning to a safe position, either because it turned idle outside its herd
    // (after running away to safety) or because none of the targets around it are reachable.
    internal class AvoidingLightState : AIState
    {
        public AvoidingLightState(StateMachine sm) : base(sm) { }

        public override (Transition?, float?) Tick(bool act)
        {
            if (act)
            {
                // for now, enemy settings and passive enemy settings have the same traversal options.
                var escapeTiles = LightCache.ClosestUnlitGroundTiles(entity.position.ParentSmallTile, SpacetimeRegionService.Conn.Db.PathfindingDesc.Id.Find(entity.pathfindingId), 10);
                if (escapeTiles.Count == 0)
                {
                    return (Transition.Idle, null);
                }

                foreach (var escapeTile in escapeTiles)
                {
                    if (entity.StartMove((FloatHexTile)escapeTile, entity.maxSpeed, 0, false))
                    {
                        return (null, Time.RealtimeSinceStartup + 1f);
                    }
                }
                Log.Error($"Mob {entity.entityId} is stuck in a light source without any reachable escape route");
                return (null, Time.RealtimeSinceStartup + 1f);
            }

            // Simply run out of the lights no matter what.
            return (null, null);
        }
    }
}

