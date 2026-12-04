using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

// Current assumptions for root rotation:
// - Root rotation is only applied on Y axis
// - No clip requires turning faster than 180* per frame
// - No two states with root rotation can transition into each other
// - Root rotation needs to be exact
// - No transition into a root rotation clip is longer than the clip itself
public class RootMotionManager : MonoBehaviour
{
    private const float CharacterHeightOffset = 0.1f;

    private int _RootRotationYParameterHash;

    public Transform RootNode;

    private Animator animator;
    private Player player;
    private Transform PlayerTransform;
    private Transform PlayerDeployable;

    private float ClimbStartY;
    private float ClimbTargetY;
    private float ClimbHeight = 0f;
    private float ClimbAnimationHeight = 0f;
    private bool IsClimbingEnding;

    private Quaternion PreRootRotationLocalRotation;
    private int RootRotationStateCounter;
    private bool UseRootRotation => RootRotationStateCounter != 0;
    private float PreviousRootRotationY;
    private bool WasUsingRootRotationLastFrame;

    private static readonly Dictionary<AnimatedPlayerAction, float> DynamicVerticalAnimationsBakedHeight = new Dictionary<AnimatedPlayerAction, float>()
        {
            { AnimatedPlayerAction.ClimbStepUp, 3f },
            { AnimatedPlayerAction.ClimbUpHoist1, 3f },
            { AnimatedPlayerAction.ClimbUpHoist2, 10.91f },
            { AnimatedPlayerAction.ClimbDownDrop1, 3.5f },
            { AnimatedPlayerAction.ClimbDownDrop2, 8.21f },
            { AnimatedPlayerAction.WalkSwimTransition, 0f },
            { AnimatedPlayerAction.ClimbHoistSwim, 2.516f },
            { AnimatedPlayerAction.ClimbDownDrop1Swim, 2.39f },
        };

    private void Awake()
    {
        _RootRotationYParameterHash = Animator.StringToHash("RootRotationY");
    }

    private void Start()
    {
        animator = GetComponent<Animator>();
        player = GetComponentInParent<Player>();
        if (player != null)
        {
            PlayerTransform = player.transform;
            PlayerDeployable = player.Deployable?.transform;
            player.OnDeployableChanged += Player_OnDeployableChanged;
        }
    }

    private void Player_OnDeployableChanged(Player player, DeployableEntity deployable)
    {
        PlayerDeployable = deployable?.transform;
    }

    public void StartAnimationWithDynamicVerticalMotion(AnimatedPlayerAction animation, float desiredVerticalMotion)
    {
        ClimbStartY = PlayerTransform.position.y;
        ClimbTargetY = ClimbStartY + desiredVerticalMotion;
        ClimbHeight = Mathf.Abs(desiredVerticalMotion);
        if (DynamicVerticalAnimationsBakedHeight.TryGetValue(animation, out var h))
        {
            ClimbAnimationHeight = h;
        }
        else
        {
            ClimbAnimationHeight = 0f;
        }
    }

    public void OnClimbEnd()
    {
        //Root motion isn't precise. If an AnimationClip defines root motion of 3 units, actual transformation can fall anywhere between 2.7-3.3 units. This trick makes it always consistent
        //OnAnimatorMove is called after StateMachine callbacks, so we can't change player position here
        IsClimbingEnding = true;
        ClimbAnimationHeight = 0f;
    }

    public void OnEnterStateWithRootRotation()
    {
        if (animator == null)
        {
            return;
        }

        if (!UseRootRotation)
        {
            PreRootRotationLocalRotation = RootNode.localRotation;
            PreviousRootRotationY = animator.GetFloat(_RootRotationYParameterHash);
        }
        RootRotationStateCounter++;

        ////Compensate for animator using lerp instead of slerp for direction
        //float turnAngle = Mathf.Abs(animator.GetFloat("Turn"));//TODOn't
        //const float ANIMATION_FREQUENCY = 90f;
        //turnAngle %= ANIMATION_FREQUENCY;
        //turnAngle -= ANIMATION_FREQUENCY / 2;
        //turnAngle /= ANIMATION_FREQUENCY / 2; //-1..1
        //turnAngle = Mathf.Abs(turnAngle);//0..1
        //float px = turnAngle;
        //float py = 1f - turnAngle;
        //InterpolationPositionMultiplier = 1f / Mathf.Sqrt(px * px + py * py);
    }

    public void OnExitStateWithRootRotation()
    {
        if (RootRotationStateCounter == 1)
        {
            RootNode.localRotation = PreRootRotationLocalRotation;
        }
        RootRotationStateCounter = Mathf.Max(0, RootRotationStateCounter - 1);
    }

    public void AnimatorRootRotationStateEnter(float startVal)
    {
        if (UseRootRotation)
        {
            PreviousRootRotationY = startVal;
        }
    }

    public void AnimatorRootRotationStateExit(float endVal)
    {
        if (!WasUsingRootRotationLastFrame)
        {
            float diff = endVal - PreviousRootRotationY;
            if (Mathf.Abs(diff) < 0.01f)
            {
                return;
            }

            if (PlayerDeployable != null)
            {
                PlayerDeployable.localEulerAngles += new Vector3(0, diff, 0f);
            }
            else
            {
                PlayerTransform.localEulerAngles += new Vector3(0, diff, 0f);
            }
            PreviousRootRotationY = endVal;
        }
    }

    private void OnAnimatorMove()
    {
        if (animator == null) //This can happen when player is just being initialized
        {
            return;
        }

        var deltaPos = animator.deltaPosition;
        if (Mathf.Abs(deltaPos.x) + Mathf.Abs(deltaPos.y) + Mathf.Abs(deltaPos.z) == 0)
        {
            return;
        }

        if (PlayerDeployable != null)
        {
            PlayerDeployable.localPosition += deltaPos;
            return;
        }

        if (ClimbAnimationHeight != 0f)
        {
            deltaPos.y = deltaPos.y * ClimbHeight / ClimbAnimationHeight;
        }
        PlayerTransform.localPosition += deltaPos;
        //PlayerTransform.localEulerAngles += animator.deltaRotation.eulerAngles * 4; //TODO WASD

        if (IsClimbingEnding)
        {
            IsClimbingEnding = false;
            var pos = PlayerTransform.localPosition;
            pos.y = ClimbTargetY;
            PlayerTransform.localPosition = pos;
        }
    }

    private void LateUpdate()
    {
        //Otherwise root motion will be applied twice for non-looping animations: once to parent (this script) and once in animation
        RootNode.localPosition = RootNode.parent.InverseTransformVector(Vector3.up * CharacterHeightOffset);

        if (UseRootRotation) //TODO WASD
        {
            RootNode.localRotation = PreRootRotationLocalRotation;

            //We can't rely on animator for root rotation as it works with deltas, and any time there's any transition duration the value would get distorted
            //So instead we bake absolute root rotation values into animation clips (see FbxPlayerRootRotationPostprocessor) and use those values here
            float curRootRotation = animator.GetFloat(_RootRotationYParameterHash);
            float diff = curRootRotation - PreviousRootRotationY;
            if (Mathf.Abs(diff) < 0.01f)
            {
                return;
            }

            if (PlayerDeployable != null)
            {
                PlayerDeployable.localEulerAngles += new Vector3(0, diff, 0f);
            }
            else
            {
                PlayerTransform.localEulerAngles += new Vector3(0, diff, 0f);
            }
            PreviousRootRotationY = curRootRotation;
        }

        WasUsingRootRotationLastFrame = UseRootRotation;
    }
}
