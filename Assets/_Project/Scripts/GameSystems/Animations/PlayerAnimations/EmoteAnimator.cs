using System.Collections;
using BitCraft.Spacetime;
using UnityEngine;
using BitCraft;
using SpacetimeDB;
using System.Collections.Generic;

public abstract class EmoteAnimator : AbstractPlayerActionAnimator
{
    private static int _animatorIsMovingHash = Animator.StringToHash("IsMoving");
    protected abstract PlayerActionType ActionType { get; }

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == ActionType;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.EmoteStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return ActionType.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(ActionType);
    }

    public override void OnEnd(Player player, Animator animator, bool completed)
    {
        base.OnEnd(player, animator, completed);

        // If we're on a boat and emoting, re-enter our deployable animation
        if (player.Deployable != null)
        {
            player.Animator.SetDeployableAnimatorValues(player, player.Deployable);
        }
    }

    public override IEnumerator Animate(Reducer reducer, Player player, Animator animator)
    {
        var request = ((Reducer.EmoteStart)reducer).Request;
        var emote = EmoteDesc.Get(request.EmoteId);
        if (emote != null)
        {
            var animation = emote.Animation;

            // Furniture emotes always face the furniture they're played on
            if (UserPrefs.EmoteAtCursor || FurnitureEmoteDesc.TryGet(emote.Id, out _))
            {
                if (request.Face != null)
                {
                    var face = ((SmallHexTile)request.Face).Coordinates.ToCenterPosition();
                    yield return AnimationUtil.TurnToFace(face, player.transform, animator);
                }
            }

            if (emote.ToolType != 0)
            {
                player.EnableToolOverride(new List<ToolRequirement>() { new ToolRequirement { ToolType = emote.ToolType, Level = 0, Power = 0 } }, emote.ToolMeshIndex, GetLayer());
            }

            // Emotes without an animation (e.g. Throw Snowball, which only carries a target tile) just hold the action slot.
            if (string.IsNullOrEmpty(animation))
            {
                yield return new WaitForSeconds(Mathf.Max(0f, emote.Duration));
                yield break;
            }

            player.Animator.PlayActionAnimation(AnimatedPlayerAction.Emote, Layer);

            if (emote.AllowWhileMoving)
            {
                if (!animator.GetBool(_animatorIsMovingHash))
                {
                    animator.CrossFade(animation, 0.1f, PlayerAnimator.BaseLayer);
                }
                animator.CrossFade(animation, 0.1f, PlayerAnimator.UpperBodyWhileMovingLayer);
            }
            else
            {
                animator.CrossFade(animation, 0.1f, PlayerAnimator.BaseLayer);
            }


            if (emote.Duration <= 0f)
            {
                yield return new WaitForSeconds(float.MaxValue);
            }
            else
            {
                yield return new WaitForSeconds(emote.Duration);
            }
        }
    }
}

public class MobileEmoteAnimator : EmoteAnimator
{
    protected override PlayerActionType ActionType =>
        PlayerActionType.MobileEmote;
}

public class StationaryEmoteAnimator : EmoteAnimator
{
    protected override PlayerActionType ActionType =>
        PlayerActionType.StationaryEmote;
}