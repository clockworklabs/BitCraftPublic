using System.Collections;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

public class AttackAnimator : AbstractPlayerActionAnimator
{

    private static readonly int AttackAnimIdHash = Animator.StringToHash("AttackAnimID");
    private static readonly int AttackTriggerHash = Animator.StringToHash("AttackStartTrigger");
    private static readonly int NoneStateHash = Animator.StringToHash("None");
    private static readonly int AttackCancelTriggerId = Animator.StringToHash("AttackCancelTrigger");

    private Coroutine _turnCoroutine;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.Attack;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.AttackStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.Attack.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.Attack);
    }

    public override void EnableToolOverride(EventContext ev, Player player)
    {
        if (ev.Event is Event<Reducer>.Reducer reducer)
        {
            EnableToolOverride(reducer.ReducerEvent.Reducer, player);
        }
    }

    public override void EnableToolOverride(Reducer reducer, Player player)
    {
        if (reducer is Reducer.AttackStart red)
        {
            var attackable = IAttackableEntity.Get(red.Request.DefenderEntityId, true);
            player.EnableWeaponOverride(true, GetLayer(), attackable.Huntable);
        }
    }

    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        if (reducer is Reducer.AttackStart red)
        {
            if (IAttackableEntity.TryGet(red.Request.DefenderEntityId, out var attackable, ignoreDuel: true))
            {
                if (red.Request.DefenderEntityId != Player.LocalEntityId)
                {
                    _turnCoroutine = player.StartCoroutine(TurnToFace(player, attackable.LocalFloatCoordinates.ToCenterPosition(), animator));
                }

                var attackAction = CombatActionDesc.Get(red.Request.CombatActionId);
                var canMoveDuringLeadIn = attackAction?.CanMoveDuringLeadIn == true;

                EnableToolOverride(reducer, player);

                player.Animator.PlayActionAnimation(AnimatedPlayerAction.Combat, Layer);
                if (player.Deployable != null)
                {
                    player.Animator.ForceEnableUpperBodyLayer = true;
                }

                while (animator.IsInTransition(0))
                {
                    yield return null;
                }
                animator.ResetTrigger(AttackCancelTriggerId);
                animator.SetInteger(AttackAnimIdHash, attackAction.PlayerAnimationId);
                animator.SetTrigger(AttackTriggerHash);

                if (!canMoveDuringLeadIn)
                {
                    yield return new WaitForSeconds(attackAction.LeadInTime);
                }
                else
                {
                    var leadInEndTime = Time.time + attackAction.LeadInTime;
                    while (Time.time < leadInEndTime)
                    {
                        var traversalAnimator = player.Animator.TraversalAnimator;
                        if (player.IsMoving && !traversalAnimator.IsMoving && !traversalAnimator.IsClimbing)
                        {
                            traversalAnimator.StartMove(isRunning: true);
                        }

                        yield return null;
                    }
                }
                yield return new WaitUntil(() =>
                    animator.GetCurrentAnimatorStateInfo(PlayerAnimator.UpperBodyWhileMovingLayer).shortNameHash == NoneStateHash);
            }
        }
    }

    private IEnumerator TurnToFace(Player player, Vector3 target, Animator animator)
    {
        yield return AnimationUtil.TurnToFace(target, player.transform, animator);
        _turnCoroutine = null;
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        if (!player.InCombat)
        {
            player.EnableWeaponOverride(false, GetLayer());
        }

        if (_turnCoroutine != null)
        {
            player.StopCoroutine(_turnCoroutine);
            _turnCoroutine = null;
        }

        if (!completed)
        {
            animator.SetTrigger(AttackCancelTriggerId);
        }

        player.Animator.ForceEnableUpperBodyLayer = false;
    }
}