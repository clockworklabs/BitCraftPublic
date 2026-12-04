using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;
using BitCraft;
using BitCraft.Combat;
using SpacetimeDB;

public static class TargetManager
{
    public static ulong TargetEntityId => UIState.PlayerTarget;

    public static void Init()
    {
        SpacetimeService.conn.Db.HealthState.OnUpdate += HealthState_OnUpdate;
        SpacetimeService.conn.Db.AttackEvent.OnInsert += AttackEvent_OnInsert;
        // If an enemy is threatened by the player and that player has no target, auto-target it
        SpacetimeService.conn.Db.ThreatState.OnInsert += ThreatState_OnInsert;
        SpacetimeService.conn.Db.ThreatState.OnUpdate += ThreatState_OnUpdate;
    }

    private static void ThreatState_OnUpdate(EventContext context, ThreatState oldRow, ThreatState newRow)
    {
        if (newRow.TargetEntityId == Player.LocalEntityId)
        {
            PassiveTargetChange(newRow.OwnerEntityId);
        }
    }

    private static void ThreatState_OnInsert(EventContext context, ThreatState row)
    {
        if (row.TargetEntityId == Player.LocalEntityId)
        {
            PassiveTargetChange(row.OwnerEntityId);
        }
    }

    private static void HealthState_OnUpdate(EventContext context, HealthState oldRow, HealthState newRow)
    {
        if (newRow.EntityId == TargetEntityId && newRow.Health <= 0f)
        {
            LocalTargetChange(0);
        }
    }

    private static void AttackEvent_OnInsert(EventContext _, AttackEvent outcome)
    {
        if (UserPrefs.RetaliateWhenAttacked &&
            outcome.DefenderEntityId == Player.LocalEntityId &&
            outcome.Damage > 0 && !outcome.IsDodge &&
            (Player.Local.Deployable != null ? !Player.Local.Deployable.IsMoving : !Player.Local.IsMoving))
        {
            Retaliate(outcome.AttackerEntityId);
        }
    }

    private static bool CanTarget(ulong entityId) => (HealthState.TryGet(entityId, out var healthState) && healthState.Health > 0f) ||
                                                     (ResourceHealthState.TryGet(entityId, out var resourceHealthState) && resourceHealthState.Health > 0f);

    public static void LocalTargetChange(ulong entityId)
    {
        if (entityId == 0 || CanTarget(entityId))
        {
            if (IAttackableEntity.TryGet(TargetEntityId, out var attackable))
            {
                attackable.SetTargetedMarker(false);
            }

            if (IAttackableEntity.TryGet(entityId, out attackable))
            {
                attackable.SetTargetedMarker(true);
            }

            UIState.SetPlayerTarget(entityId);
        }
    }

    public static void ServerTargetChange(ulong entityId)
    {
        LocalTargetChange(entityId);

        if (TargetState.TryGet(Player.LocalEntityId, out var target))
        {
            if (target.TargetEntityId == entityId)
            {
                // Same target, ignore.
                return;
            }
        }

        // New target
        RequestManager.Shared.UpdateTarget(Player.LocalEntityId, entityId);
    }

    private static void PassiveTargetChange(ulong entityId)
    {
        if (TargetEntityId == 0)
        {
            UIState.SetPlayerTarget(entityId);
        }
    }

    public static void RefreshTarget()
    {
        LocalTargetChange(TargetEntityId);
        UIState.SetPlayerTarget(TargetEntityId);
    }

    public static void CycleTarget(bool cycleNeutral, float maxDistance)
    {
        var enemyDistance = MainSceneController.Shared.VisibleEntityManager.Enemies
            .Where(x => HealthState.TryGet(x.Key, out var healthState) && healthState.Health > 0f)
            .Select(kvp => (kvp.Value, kvp.Value.LocalFloatCoordinates.DistanceTo(Player.Local.LocalFloatCoordinates)))
            .ToList();
        var duel = DuelState.Get();
        var hasNonHuntable = enemyDistance.Any(e => !e.Value.State.Description.Huntable && e.Item2 <= maxDistance);
        if (enemyDistance.Count == 0 || !hasNonHuntable)
        {
            if (duel != null)
            {
                var target = duel.GetOpponent();
                ServerTargetChange(target);
            }

            if (enemyDistance.Count == 0 || !cycleNeutral)
            {
                return;
            }
        }

        if (hasNonHuntable)
        {
            cycleNeutral = false;
        }

        enemyDistance.Sort((a, b) => (int)(a.Item2 * 1000f - b.Item2 * 1000f));

        for (int i = 0; i < enemyDistance.Count; i++)
        {
            if (enemyDistance[i].Value.EntityId == TargetEntityId)
            {
                int j = (i + 1) % enemyDistance.Count;
                var next = enemyDistance[j].Value;
                while (j != i && ((next.State.Description.Huntable && !cycleNeutral) || (enemyDistance[j].Item2 > maxDistance)))
                {
                    j = (j + 1) % enemyDistance.Count;
                    next = enemyDistance[j].Value;
                }

                ServerTargetChange(next.EntityId);
                return;
            }
        }

        ServerTargetChange(enemyDistance[0].Value.EntityId);
    }

    private static void Retaliate(ulong attackerEntityId)
    {
        if (TargetEntityId == 0 || !EnemyState.TryGet(TargetEntityId, out _))
        {
            LocalTargetChange(attackerEntityId);
        }

        CombatManager.Start();
    }
}