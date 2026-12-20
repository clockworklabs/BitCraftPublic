using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if BITCRAFT_FINALIK
using RootMotion.FinalIK;
#endif

// Hand IK via Final IK (RootMotion). Without Final IK (BITCRAFT_FINALIK undefined) the IK pass is skipped:
// animations still play, hands just don't snap to IK targets.
#if BITCRAFT_FINALIK
[RequireComponent(typeof(FullBodyBipedIK))]
#endif
public class PlayerIKManager : MonoBehaviour
{
    private static Transform IkTargetsParent;

    private Animator animator;
#if BITCRAFT_FINALIK
    private FullBodyBipedIK fbik;
    private IKEffector armLeft;
    private IKEffector armRight;
    private GrounderFBBIK grounder;
#endif
    private Player player;

    private Transform LeftHandTarget;
    private Transform RightHandTarget;
    private Transform LeftHandTargetInternalObject;
    private Transform RightHandTargetInternalObject;
    private bool HandOverride;
    private bool DisableHandIK;



    void Awake()
    {
#if BITCRAFT_FINALIK
        fbik = GetComponent<FullBodyBipedIK>();
        var solver = fbik.solver;
        armLeft = solver.leftHandEffector;
        armRight = solver.rightHandEffector;
        grounder = GetComponent<GrounderFBBIK>();
#endif
        animator = GetComponent<Animator>();
        player = GetComponentInParent<Player>();
        if (player != null)
        {
            player.OnDeployableChanged += Player_OnDeployableChanged;
            Player_OnDeployableChanged(player, player.Deployable);
        }
    }

    public void EnableHandIK(bool enabled)
    {
        DisableHandIK = !enabled;
    }

    private void Player_OnDeployableChanged(Player player, DeployableEntity deployable)
    {
        if (deployable != null && deployable.EnablePlayerIK)
        {
            enabled = true;
            SetFullBodyIKEnabled(true);
            return;
        }

        enabled = false;
        SetFullBodyIKEnabled(false);
        animator.Rebind(); // Force the animator to reset the pose
        // Rebinding resets triggers and parameters, therefore we need to set them *here*
        player.Animator.SetDeployableAnimatorValues(player, deployable);
    }

    private void SetFullBodyIKEnabled(bool value)
    {
#if BITCRAFT_FINALIK
        fbik.enabled = value;
#endif
    }

    private void InitIKTargets()
    {
        if (IkTargetsParent == null)
        {
            IkTargetsParent = new GameObject("IK Targets").transform;
        }

        if (LeftHandTargetInternalObject == null)
        {
            var entityId = GetComponent<Player>().EntityId;
            LeftHandTargetInternalObject = new GameObject($"Player_{entityId}_HandLeft").transform;
            RightHandTargetInternalObject = new GameObject($"Player_{entityId}_HandRight").transform;
        }
    }

    private void OnDestroy()
    {
        player.OnDeployableChanged -= Player_OnDeployableChanged;

        if (LeftHandTargetInternalObject != null)
        {
            Object.Destroy(LeftHandTargetInternalObject.gameObject);
            Object.Destroy(RightHandTargetInternalObject.gameObject);
        }
    }

    public void SetHandIKTargets(Vector3 leftHandPosition, Quaternion leftHandRotation, Vector3 rightHandPosition, Quaternion rightHandRotation)
    {
        InitIKTargets();
        LeftHandTarget = LeftHandTargetInternalObject;
        RightHandTarget = RightHandTargetInternalObject;
        LeftHandTarget.localPosition = leftHandPosition;
        LeftHandTarget.localRotation = leftHandRotation;
        RightHandTarget.localPosition = rightHandPosition;
        RightHandTarget.localRotation = rightHandRotation;
#if BITCRAFT_FINALIK
        armLeft.target = LeftHandTarget;
        armRight.target = RightHandTarget;
#endif
    }

    public void SetHandIKTargets(Transform leftHandTarget, Transform rightHandTarget)
    {
        LeftHandTarget = leftHandTarget;
        RightHandTarget = rightHandTarget;
#if BITCRAFT_FINALIK
        armLeft.target = LeftHandTarget;
        armRight.target = RightHandTarget;
#endif
        HandOverride = leftHandTarget != null || rightHandTarget != null;
    }

    private void LateUpdate()
    {
#if BITCRAFT_FINALIK
        if (HandOverride && !DisableHandIK)// || animator.IsParameterControlledByCurve("IKWeightHandLeft"))
        {
            var leftWeight = HandOverride ? 1f : animator.GetFloat("IKWeightHandLeft");
            if (leftWeight <= 0.001f)
            {
                armLeft.positionWeight = 0;
                armLeft.rotationWeight = 0;
            }
            else
            {
                armLeft.positionWeight = leftWeight;
                armLeft.rotationWeight = leftWeight;
            }
        }
        else
        {
            armLeft.positionWeight = 0;
            armLeft.rotationWeight = 0;
        }

        if (HandOverride && !DisableHandIK)// || animator.IsParameterControlledByCurve("IKWeightHandRight"))
        {
            var rightWeight = HandOverride ? 1f : animator.GetFloat("IKWeightHandRight");
            if (rightWeight <= 0.001f)
            {
                armRight.positionWeight = 0;
                armRight.rotationWeight = 0;
            }
            else
            {
                armRight.positionWeight = rightWeight;
                armRight.rotationWeight = rightWeight;
            }
        }
        else
        {
            armRight.positionWeight = 0;
            armRight.rotationWeight = 0;
        }

#endif

        //Grounder is disabled for now
        //if (animator.IsParameterControlledByCurve("IKWeightGrounder"))
        //{
        //    var grounderWeight = animator.GetFloat("IKWeightGrounder");
        //    if (grounderWeight <= 0.001f)
        //    {
        //        grounder.enabled = false;
        //    }
        //    else
        //    {
        //        grounder.enabled = true;
        //        grounder.weight = grounderWeight;
        //    }
        //}
        //else
        //{
        //    grounder.enabled = true;
        //}
    }
}