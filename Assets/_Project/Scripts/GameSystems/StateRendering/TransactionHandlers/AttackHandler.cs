using System.Collections.Generic;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.VFX;
using UnityEngine;

public class AttackStartHandler : TransactionHandler<EntityAttackRequest>
{
    public static System.Action OnLocalPlayerAttackDenied;

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnAttackStart += Handle;
        SpacetimeService.conn.Db.EntityAttackStartEvent.OnInsert += EntityAttackStartEvent_OnInsert;
    }

    public override void React(ReducerEventContext ev, ulong actorId, EntityAttackRequest request)
    {
        ReactToAttack(request);
    }

    private static void EntityAttackStartEvent_OnInsert(EventContext _, EntityAttackStartEvent attackEvent)
    {
        if (attackEvent.Request.AttackerEntityId != Player.LocalEntityId)
        {
            ReactToAttack(attackEvent.Request);
        }
    }

    private static void ReactToAttack(EntityAttackRequest request)
    {
        var attackerEntityId = request.AttackerEntityId;
        var defenderEntityId = request.DefenderEntityId;

        // Play animation and face victim.
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Enemies.TryGetValue(attackerEntityId, out var enemy))
        {
            enemy.AnimateMeleeAttack(defenderEntityId, request.CombatActionId);
        }

        if (CombatState.TryGet(attackerEntityId, out var combatState))
        {
            combatState.LocalLastAttackTimestamp = ServerTime.CurrentTime;
        }

        VfxEvents.RaiseCombatActionEvent(attackerEntityId, request.CombatActionId, VfxEvents.ActionPhase.LeadUp);
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, EntityAttackRequest request)
    {
        base.Cancel(ev, actorId, request);

        if (request.AttackerEntityId == Player.LocalEntityId)
        {
            OnLocalPlayerAttackDenied?.Invoke();
        }
    }
}

public class AttackHandler : TransactionHandler<EntityAttackRequest>
{
    public static System.Action<EntityAttackRequest> OnPlayerAttackLanded;
    public static System.Action OnLocalPlayerAttackLanded;

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnAttack += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, EntityAttackRequest request)
    {
        OnPlayerAttackLanded?.Invoke(request);

        // Attack was triggered, stop waiting for it in the state machine.
        if (request.AttackerEntityId == Player.LocalEntityId)
        {
            OnLocalPlayerAttackLanded?.Invoke();
        }
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, EntityAttackRequest request)
    {
        base.Cancel(ev, actorId, request);

        if (request.AttackerEntityId == Player.LocalEntityId)
        {
            OnLocalPlayerAttackLanded?.Invoke();
        }
    }
}

public class AttackImpactHandler : TransactionHandler<AttackImpactTimerMigrated>
{
    public delegate void CombatVfxHandler(Vector3 worldPos, int combatActionId);

    public static event CombatVfxHandler OnDamageVfxPlayed;

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnAttackImpactMigrated += Handle;
        SpacetimeService.conn.Db.AttackImpactEvent.OnInsert += AttackImpactEvent_OnInsert;
    }

    public override void React(ReducerEventContext ev, ulong actorId, AttackImpactTimerMigrated request)
    {
        ReactToImpact(request);
    }

    private static void AttackImpactEvent_OnInsert(EventContext _, AttackImpactEvent attackEvent) => ReactToImpact(attackEvent.Timer);

    private static void ReactToImpact(AttackImpactTimerMigrated request)
    {
        var defenderEntityId = request.DefenderEntityId;
        var attackOutcome = SpacetimeService.conn.Db.AttackOutcomeState.EntityId.Find(defenderEntityId);
        var damage = attackOutcome?.Damage ?? 0f;
        var dodged = attackOutcome?.DodgeResult ?? false;

        var vem = MainSceneController.Shared.VisibleEntityManager;
        var defendingEnemy = vem.Enemies.GetValueOrDefault(defenderEntityId);

        // Victim animates and display damage numbers.
        Vector3 vfxPos;
        if (defendingEnemy != null)
        {
            vfxPos = defendingEnemy.TargetTransform != null
                ? defendingEnemy.TargetTransform.position
                : defendingEnemy.transform.position;

            if (HealthState.GetHealth(defenderEntityId) <= 0)
            {
                defendingEnemy.BecomeCorpse();
            }
        }
        else if (vem.Players.TryGetValue(defenderEntityId, out var player))
        {
            vfxPos = player.CharacterTransforms.TargetTransform != null
                ? player.CharacterTransforms.TargetTransform.position
                : player.transform.position;

            if (damage > 0f && !dodged)
            {
                // DAB Note: Maybe trigger dodge animation if dodged? Depends on how anims are built.
                player.Animator.TriggerHit();
            }
        }
        else if (vem.Buildings.TryGetValue(defenderEntityId, out var building))
        {
            vfxPos = building.Model.transform.position;
        }
        else
        {
            return;
        }

        // No vfx on a miss
        if (damage < 1 || dodged)
        {
            return;
        }

        var combatAction = CombatActionDesc.Get(request.CombatActionId);
        var vfxKey = combatAction?.HitVfx;
        if (string.IsNullOrEmpty(vfxKey))
        {
            return;
        }

        Vfx.PlayOneShot(vfxKey, vfxPos, null);
        OnDamageVfxPlayed?.Invoke(vfxPos, request.CombatActionId);
    }
}