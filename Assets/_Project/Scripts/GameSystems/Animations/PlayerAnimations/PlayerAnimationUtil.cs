using System.Collections;
using UnityEngine;
using BitCraft.Spacetime;

public static class PlayerAnimationUtil
{
    public static IEnumerator AnimateLoopingAction(
        AbstractPlayerActionAnimator actionAnimator,
        Player player,
        AnimatedPlayerAction animation,
        PlayerActionLayer layer,
        Animator animator,
        Vector3? face = null,
        Vector3? vehicleFacing = null
    )
    {
        if (actionAnimator.IsLoopingAnimator)
        {
            player.Animator.StartAnimationLoop(actionAnimator);
        }
        player.Animator.PlayActionAnimation(animation, layer);

        if (animation == AnimatedPlayerAction.None)
        {
            yield break;
        }

        // turn to face the target
        if (vehicleFacing.HasValue)
        {
            yield return AnimationUtil.TurnToFace(face.Value, player.Deployable.transform, animator);
        }

        if (face.HasValue)
        {
            yield return AnimationUtil.TurnToFace(face.Value, player.transform, animator);
        }

        while (player.Animator.IsAnimatorLooping(actionAnimator))
        {
            yield return null;
        }

        player.Animator.TriggerActionEnd(layer);

        if (player.Deployable != null)
        {
            // Turn back towards the slot's heading
            yield return AnimationUtil.TurnToFace(player.transform.position + player.transform.parent.forward, player.transform, animator);
        }
    }

    public static IEnumerator AnimateAction(
        AbstractPlayerActionAnimator actionAnimator,
        Player player,
        AnimatedPlayerAction animation,
        PlayerActionLayer layer,
        float duration,
        Animator animator,
        Vector3? face = null,
        Vector3? vehicleFacing = null
    )
    {
        player.Animator.StartAnimationLoop(actionAnimator);
        player.Animator.PlayActionAnimation(animation, layer);

        if (animation == AnimatedPlayerAction.None)
        {
            yield break;
        }

        // turn to face the target
        if (vehicleFacing.HasValue)
        {
            yield return AnimationUtil.TurnToFace(face.Value, player.Deployable.transform, animator, 180f);
        }

        if (face.HasValue)
        {
            yield return AnimationUtil.TurnToFace(face.Value, player.transform, animator);
        }

        yield return new WaitForSeconds(duration);

        player.Animator.TriggerActionEnd(layer);

        if (player.Deployable != null)
        {
            // Turn back towards the slot's heading
            yield return AnimationUtil.TurnToFace(player.transform.position + player.transform.parent.forward, player.transform, animator);
        }
    }
}