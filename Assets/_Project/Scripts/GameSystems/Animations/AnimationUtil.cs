using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class AnimationUtil
{
    public static IEnumerator TurnToFace(Vector3 target, Transform transform, Animator animator, float turnSpeed = 360f)
    {
        var turnAmount = 1f;
        while (Mathf.Abs(turnAmount) > 0.1f)
        {
            var facingVector = (target - transform.position).normalized;
            var move = transform.InverseTransformDirection(facingVector);
            turnAmount = Mathf.Atan2(move.x, move.z);

            // turn faster then animation root motion
            transform.Rotate(0, turnAmount * turnSpeed * Time.deltaTime, 0);

            animator.SetFloat("Turn", turnAmount, 0.1f, Time.deltaTime);

            yield return null;
        }
    }

    public static IEnumerator TurnToFaceLinear(Vector3 target, Transform transform, Animator animator, float turnSpeed = 720f)
    {
        var playerPosition = transform.position;
        target.y = playerPosition.y;
        var targetVector = target - playerPosition;
        var forwardVector = transform.forward;
        var angleDiff = Vector3.SignedAngle(forwardVector, targetVector, Vector3.up);

        var angleDiffAbs = Mathf.Abs(angleDiff);
        var angleDiffSign = Mathf.Sign(angleDiff);
        while (angleDiffAbs > 0.001f)
        {
            var delta = Mathf.Min(angleDiffAbs, turnSpeed * Time.deltaTime);
            angleDiffAbs -= delta;
            transform.Rotate(0, delta * angleDiffSign, 0);
            animator.SetFloat("Turn", delta * angleDiffSign, 0.1f, Time.deltaTime);
            yield return null;
        }
    }

    public static IEnumerator SlideToPosition(Vector3 target, Transform transform, float speed = 10f)
    {
        var startPosition = transform.position;
        var diff = (target - startPosition).magnitude;
        var duration = diff / speed;
        var time = Time.deltaTime;
        while (time < duration - 0.01f)
        {
            transform.position = Vector3.Lerp(startPosition, target, time / duration);
            yield return null;
            time += Time.deltaTime;
        }
        transform.position = target;
    }

    public static IEnumerator AwaitAnimationTransition(Animator animator, string endState)
    {
        var endStateHash = Animator.StringToHash(endState);
        while (true)
        {
            if (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == endStateHash)
            {
                break;
            }

            yield return null;
        }
    }

    // Play animation state in full, await end of animation
    public static IEnumerator PlayAnimation(Animator animator, string state, float fadeTime)
    {
        var stateHash = Animator.StringToHash(state);
        var animationState = animator.GetCurrentAnimatorStateInfo(0);
        if (animationState.shortNameHash == stateHash)
        {
            RebindAnimator(animator);
        }

        animator.CrossFade(state, fadeTime);
        while (true)
        {
            animationState = animator.GetCurrentAnimatorStateInfo(0);
            if (animationState.shortNameHash == stateHash && animationState.normalizedTime >= 1)
            {
                break;
            }

            yield return null;
        }
    }

    private static void RebindAnimator(Animator animator)
    {
        Queue<bool> bools = new Queue<bool>();
        Queue<float> floats = new Queue<float>();
        Queue<int> ints = new Queue<int>();

        // Store parameters values
        for (int i = 0; i < animator.parameterCount; i++)
        {
            if (!animator.IsParameterControlledByCurve(animator.parameters[i].nameHash))
            {
                switch (animator.parameters[i].type)
                {
                    case AnimatorControllerParameterType.Bool: bools.Enqueue(animator.GetBool(animator.parameters[i].nameHash)); break;
                    case AnimatorControllerParameterType.Int: ints.Enqueue(animator.GetInteger(animator.parameters[i].nameHash)); break;
                    case AnimatorControllerParameterType.Float: floats.Enqueue(animator.GetFloat(animator.parameters[i].nameHash)); break;
                }
            }
        }

        animator.Rebind();

        // Restore parameters values
        for (int i = 0; i < animator.parameterCount; i++)
        {
            if (!animator.IsParameterControlledByCurve(animator.parameters[i].nameHash))
            {
                switch (animator.parameters[i].type)
                {
                    case AnimatorControllerParameterType.Bool: animator.SetBool(animator.parameters[i].nameHash, bools.Dequeue()); break;
                    case AnimatorControllerParameterType.Int: animator.SetInteger(animator.parameters[i].nameHash, ints.Dequeue()); break;
                    case AnimatorControllerParameterType.Float: animator.SetFloat(animator.parameters[i].nameHash, floats.Dequeue()); break;
                }
            }
        }
    }

    //TODO there's probably a better place for this method since it isn't player-animation-specific
    /// <summary>
    /// Runs multiple coroutines simultaneously and returns when all of them finish
    /// </summary>
    /// <param name="coroutines"></param>
    /// <returns></returns>
    public static IEnumerator RunSimultaneously(params IEnumerator[] coroutines)
    {
        bool shouldContinue = true;
        while (shouldContinue)
        {
            shouldContinue = false;
            foreach (var c in coroutines)
            {
                shouldContinue |= c.MoveNext();
            }
            yield return null;
        }
    }

}