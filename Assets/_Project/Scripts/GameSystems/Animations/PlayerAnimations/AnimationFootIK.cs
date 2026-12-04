using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationFootIK : MonoBehaviour
{
    public Animator animator;
    public float boneDistanceToGround = 0f;

    public Transform leftFootForward;
    public Transform rightFootForward;

    private void OnAnimatorIK(int layerIndex)
    {
        if (animator)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, animator.GetFloat("IKLeftFootWeight"));
            animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, animator.GetFloat("IKLeftFootWeight"));
            animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, animator.GetFloat("IKRightFootWeight"));
            animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, animator.GetFloat("IKRightFootWeight"));

            var leftFootPos = animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            leftFootPos.y = transform.position.y + boneDistanceToGround;
            animator.SetIKPosition(AvatarIKGoal.LeftFoot, leftFootPos);
            // TODO we can do some more clever math for this quaternion to get a better result
            animator.SetIKRotation(AvatarIKGoal.LeftFoot, Quaternion.LookRotation(leftFootForward.forward, Vector3.up));

            var rightFootPos = animator.GetIKPosition(AvatarIKGoal.RightFoot);
            rightFootPos.y = transform.position.y + boneDistanceToGround;
            animator.SetIKPosition(AvatarIKGoal.RightFoot, rightFootPos);
            animator.SetIKRotation(AvatarIKGoal.RightFoot, Quaternion.LookRotation(rightFootForward.forward, Vector3.up));
        }
    }
}