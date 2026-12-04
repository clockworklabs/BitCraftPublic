using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationHandIK : MonoBehaviour
{
    public Animator animator;
    public Transform leftHandGoalPos;

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, animator.GetFloat("IKLeftHandWeight"));
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, animator.GetFloat("IKLeftHandWeight"));
            animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandGoalPos.position);
            animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandGoalPos.rotation);
        }
    }
}