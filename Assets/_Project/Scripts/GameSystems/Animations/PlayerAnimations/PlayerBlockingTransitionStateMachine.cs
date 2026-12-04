using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    public class PlayerBlockingTransitionStateMachine : StateMachineBehaviour
    {
        public bool BlockOnStart = true;
        public bool UnblockOnEnd = true;

        private PlayerTraversalAnimator TraversalAnimator;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (BlockOnStart)
            {
                EnsureTraversalAnimator(animator);
                TraversalAnimator.StartBlockingTransition();
            }
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (UnblockOnEnd)
            {
                EnsureTraversalAnimator(animator);
                TraversalAnimator.EndBlockingTransition();
            }
        }

        private void EnsureTraversalAnimator(Animator animator)
        {
            TraversalAnimator ??= animator.GetComponent<PlayerTraversalAnimator>();
        }
    }
}
