using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClimbAnimationEndTrigger : StateMachineBehaviour
{
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.GetComponent<RootMotionManager>().OnClimbEnd();
    }
}