using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationWithRootRotationStateMachine : StateMachineBehaviour
{
    private RootMotionManager RootMotion;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (RootMotion == null)
        {
            RootMotion = animator.GetComponent<RootMotionManager>();
        }
        RootMotion.OnEnterStateWithRootRotation();
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        RootMotion.OnExitStateWithRootRotation();
    }
}