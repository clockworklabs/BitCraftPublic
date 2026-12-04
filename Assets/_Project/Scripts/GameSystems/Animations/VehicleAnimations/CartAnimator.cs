using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

[RequireComponent(typeof(MobileEntityBehavior))]
[DefaultExecutionOrder(-100)] //To avoid jittering this script needs to run AFTER MobileEntityBehavior coroutine moves the deployable, but BEFORE Player.LateUpdate
public class CartAnimator : DeployableAnimator
{
    const float ANIMATION_DURATION_AFTER_DISMOUNT = 0.5f;

    public float RaycastDistance = 10f;
    public LayerMask RaycastLayers;

    [Space]
    public float WheelRadius;
    [Tooltip("Can be used to elevate cart handles if a player is pulling the cart")]
    public float OccupiedPitchOffset;
    [Tooltip("Can be used to lower cart handles when nobody is pulling the cart")]
    public float VacantPitchOffset;

    [Header("Suspension")]
    [Tooltip("Max distance a wheel can rise above its rest height to follow the ground. Bigger steps are ignored so the cart doesn't tilt to awkward angles")]
    public float MaxWheelRise = 0.8f;
    [Tooltip("Max distance a wheel can drop below its rest height to follow the ground")]
    public float MaxWheelDrop = 0.4f;
    [Tooltip("Max distance the handles can be pulled up/down by the ground under them. Keeps the player's arms at a sane angle")]
    public float MaxHandleOffset = 0.15f;
    [Tooltip("How fast wheels react to bumps (Hz)")]
    public float WheelSpringFrequency = 4;
    [Tooltip("1 = no overshoot. Lower values make the wheel overshoot and rebound a little after a bump")]
    [Range(0.1f, 1f)]
    public float WheelSpringDamping = 0.25f;
    [Tooltip("How fast the handles react to the ground under them (Hz)")]
    public float HandleSpringFrequency = 2.5f;
    [Range(0.1f, 1f)]
    public float HandleSpringDamping = 0.7f;

    [Header("Interpolation")]
    public float PlayerElevationInterpolationSpeed = 20f;

    [Header("General transforms")]
    [Tooltip("Root of the cart MODEL (not prefab root)")]
    public Transform CartRoot;
    [Tooltip("Cart body mesh")]
    public Transform CartBody;
    [Tooltip("Transform that player gets parented to")]
    public Transform DriverSlotTransform;

    [Header("Wheels")]
    [Tooltip("Left wheel mesh")]
    public Transform LeftWheel;
    [Tooltip("Center of left wheel. This will be used for raycasts")]
    public Transform LeftWheelCenter;
    [Tooltip("Right wheel mesh")]
    public Transform RightWheel;
    [Tooltip("Center of right wheel. This will be used for raycasts")]
    public Transform RightWheelCenter;

    [Header("Handles")]
    [Tooltip("Cart's left handle. This will be used for raycasts")]
    public Transform LeftHandle;
    [Tooltip("Left handle target for player arm IK. Needs to be slightly above actual handle. Rotation affects hand rotation")]
    public Transform LeftHandleIKTarget;
    [Tooltip("Cart's right handle. This will be used for raycasts")]
    public Transform RightHandle;
    [Tooltip("Right handle target for player arm IK. Needs to be slightly above actual handle. Rotation affects hand rotation")]
    public Transform RightHandleIKTarget;

    //Private fields are sorted in order they're accessed for better data locality
    private bool IsOccupied;
    private float AnimationTimeLeft; //Animate cart for a while after driver dismounts

    private Vector3 CartRootOriginalOffset;
    private Quaternion CartRootOriginalRotation;
    private Vector3 CartBodyOriginalOffset;
    private Quaternion CartBodyOriginalRotation;
    private Vector3 DriverSlotOriginalPosition;

    private Vector3 RaycastVectorUp;
    private float RaycastDistance2;

    private float AxleLength;
    private Vector3 HandlesCenterOffset;
    private Vector3 AxleOffsetFromCartBody;
    private Vector3 AxleOffsetFromCartRoot;
    private Vector3 LeftHandleOffsetFromCartBody;
    private Vector3 RightHandleOffsetFromCartBody;
    private Vector3 WheelPlaneNormal;
    private Vector3 AxleToHandleVector;
    private float HandleToAxleDistance;
    private float DriverSlotDistanceFromHandles;
    private float WheelCircumference;

    private Vector3 PrevLeftWheelPosition;
    private Vector3 PrevRightWheelPosition;
    private float LeftWheelRotation;
    private float RightWheelRotation;

    private SuspensionSpring LeftWheelSpring;
    private SuspensionSpring RightWheelSpring;
    private SuspensionSpring HandlesSpring;
    private bool SuspensionSettled;



    public void Start()
    {
        if (WheelRadius <= 0)
        {
            Debug.LogError("Cart wheen radius needs to be >0");
        }
        if (RaycastDistance <= WheelRadius)
        {
            Debug.LogError("Raycast distance must be greater than wheel radius");
        }

        RaycastVectorUp = Vector3.up * RaycastDistance;
        RaycastDistance2 = RaycastDistance + RaycastDistance;

        CartRootOriginalOffset = CartRoot.localPosition;
        CartRootOriginalRotation = CartRoot.localRotation;
        CartBodyOriginalOffset = CartBody.localPosition;
        CartBodyOriginalRotation = CartBody.localRotation;
        DriverSlotOriginalPosition = DriverSlotTransform.localPosition;

        AxleLength = (LeftWheelCenter.position - RightWheelCenter.position).magnitude;
        var axleCenterWorld = (LeftWheelCenter.position + RightWheelCenter.position) / 2;
        var handlesCenterWorld = (LeftHandle.position + RightHandle.position) / 2;
        handlesCenterWorld.y = axleCenterWorld.y;
        HandlesCenterOffset = transform.InverseTransformPoint(handlesCenterWorld);
        AxleToHandleVector = transform.InverseTransformDirection(handlesCenterWorld - axleCenterWorld);
        HandleToAxleDistance = AxleToHandleVector.magnitude;
        AxleOffsetFromCartRoot = CartRoot.InverseTransformPoint(axleCenterWorld);
        AxleOffsetFromCartBody = CartBody.InverseTransformPoint(axleCenterWorld);
        RightHandleOffsetFromCartBody = RightHandleIKTarget.position - CartBody.position;
        LeftHandleOffsetFromCartBody = CartBody.InverseTransformPoint(LeftHandleIKTarget.position);
        RightHandleOffsetFromCartBody = CartBody.InverseTransformPoint(RightHandleIKTarget.position);
        WheelPlaneNormal = RightWheelCenter.localPosition - LeftWheelCenter.localPosition;
        WheelCircumference = 2 * Mathf.PI * WheelRadius;
        DriverSlotDistanceFromHandles = (handlesCenterWorld - DriverSlotTransform.position).y;

        PrevLeftWheelPosition = LeftWheelCenter.position;
        PrevRightWheelPosition = RightWheelCenter.position;

        UpdateProceduralAnimations(false);

        TerrainChunkState.ElevationChanged += TerrainChunk_ElevationChanged;
    }

    private void OnDestroy()
    {
        TerrainChunkState.ElevationChanged -= TerrainChunk_ElevationChanged;
    }

    private void LateUpdate()
    {
        if (!IsOccupied)
        {
            //Keep animating after dismount until the suspension has settled
            if (AnimationTimeLeft <= 0 && SuspensionSettled)
            {
                return;
            }
            AnimationTimeLeft -= Time.deltaTime;
        }
        UpdateProceduralAnimations(true);
    }

    private void UpdateProceduralAnimations(bool interpolate)
    {
        var driverSlotPositionY = DriverSlotTransform.localPosition.y;
        var dt = Time.deltaTime;

        //Reset all values to avoid glitches
        CartBody.localPosition = CartBodyOriginalOffset;
        CartBody.localRotation = CartBodyOriginalRotation;
        CartRoot.localPosition = CartRootOriginalOffset;
        CartRoot.localRotation = CartRootOriginalRotation;
        DriverSlotTransform.localPosition = DriverSlotOriginalPosition;

        float distance;

        #region Roll cart
        //Raycast wheels to ground
        //The wheel rests on the ground when its distance off ground equals WheelRadius. Only follow the ground within a small range
        //(a "bump"), then let a spring ease the wheel there with a little rebound instead of snapping.
        float leftWheelTarget = WheelTarget(RaycastToGround(LeftWheelCenter.position, out distance) ? distance : RaycastDistance);
        float rightWheelTarget = WheelTarget(RaycastToGround(RightWheelCenter.position, out distance) ? distance : RaycastDistance);
        float leftWheelDistanceOffGround = interpolate
            ? LeftWheelSpring.Step(leftWheelTarget, WheelSpringFrequency, WheelSpringDamping, dt)
            : LeftWheelSpring.Reset(leftWheelTarget);
        float rightWheelDistanceOffGround = interpolate
            ? RightWheelSpring.Step(rightWheelTarget, WheelSpringFrequency, WheelSpringDamping, dt)
            : RightWheelSpring.Reset(rightWheelTarget);

        //Roll root of cart model based on elevation difference
        float cartRoll = Mathf.Atan2(rightWheelDistanceOffGround - leftWheelDistanceOffGround, AxleLength) * 180f / Mathf.PI;
        var r = CartRoot.localRotation.eulerAngles;
        r.x = cartRoll;
        CartRoot.localRotation = Quaternion.Euler(r);
        //Offset cart position to compensate for roll
        float axleCenterDistanceOffGround = (leftWheelDistanceOffGround + rightWheelDistanceOffGround) / 2;
        float axleCenterOffset = axleCenterDistanceOffGround - WheelRadius;
        float y = CartRootOriginalOffset.y - axleCenterOffset;
        CartRoot.transform.localPosition = new Vector3(CartRootOriginalOffset.x, y, CartRootOriginalOffset.z);
        #endregion

        #region Pitch cart
        //Raycast handles to ground
        var handleCenterPosition = transform.TransformPoint(HandlesCenterOffset);
        //The handle reference point sits at axle height, so on flat ground it is WheelRadius off the ground
        float handlesRaw = RaycastToGround(handleCenterPosition, out distance) ? distance : WheelRadius;
        float handlesTarget = WheelRadius + Mathf.Clamp(handlesRaw - WheelRadius, -MaxHandleOffset, MaxHandleOffset);
        float handlesDistanceOffGround = interpolate
            ? HandlesSpring.Step(handlesTarget, HandleSpringFrequency, HandleSpringDamping, dt)
            : HandlesSpring.Reset(handlesTarget);

        SuspensionSettled = LeftWheelSpring.IsSettled(leftWheelTarget) && RightWheelSpring.IsSettled(rightWheelTarget) && HandlesSpring.IsSettled(handlesTarget);

        //Pitch root of cart model based on elevation difference
        float cartPitch = Mathf.Atan2(handlesDistanceOffGround - axleCenterDistanceOffGround, HandleToAxleDistance) * 180f / Mathf.PI;
        r = CartBody.localRotation.eulerAngles;
        r.z = cartPitch + (IsOccupied ? OccupiedPitchOffset : VacantPitchOffset);
        CartBody.localRotation = Quaternion.Euler(r);
        //Offset cart body position in case where its origin is not on axle. Don't interpolate here - cart should always be attached to the axle
        var bodyCurAxlePos = CartBody.TransformPoint(AxleOffsetFromCartBody);
        var actualAxlePosition = CartRoot.TransformPoint(AxleOffsetFromCartRoot);
        var bodyOffset = actualAxlePosition.y - bodyCurAxlePos.y;
        CartBody.localPosition = new Vector3(CartBodyOriginalOffset.x, CartBodyOriginalOffset.y + bodyOffset, CartBodyOriginalOffset.z);

        //Move driver slot up or down for better foot IK
        if (IsOccupied)
        {
            var pos = DriverSlotOriginalPosition;
            pos.y = Mathf.MoveTowards(driverSlotPositionY, DriverSlotDistanceFromHandles - handlesDistanceOffGround, PlayerElevationInterpolationSpeed * Time.deltaTime);
            DriverSlotTransform.localPosition = pos;
        }

        //Update IK targets
        LeftHandleIKTarget.position = CartBody.TransformPoint(LeftHandleOffsetFromCartBody);
        RightHandleIKTarget.position = CartBody.TransformPoint(RightHandleOffsetFromCartBody);
        #endregion

        #region Rotate wheels
        var leftPos = LeftWheelCenter.position;
        var rightPos = RightWheelCenter.position;
        var leftPosDiff = leftPos - PrevLeftWheelPosition;
        var rightPosDiff = rightPos - PrevRightWheelPosition;
        var leftLocal = LeftWheelCenter.InverseTransformDirection(leftPosDiff);
        var rightLocal = RightWheelCenter.InverseTransformDirection(rightPosDiff);
        var leftDistance = Vector3.ProjectOnPlane(leftLocal, WheelPlaneNormal).magnitude;
        var rightDistance = Vector3.ProjectOnPlane(rightLocal, WheelPlaneNormal).magnitude;
        float leftDirection = Mathf.Sign(Vector3.Dot(leftLocal, AxleToHandleVector));
        float rightDirection = Mathf.Sign(Vector3.Dot(rightLocal, AxleToHandleVector));
        LeftWheelRotation = (LeftWheelRotation + leftDistance * leftDirection * 360 / WheelCircumference) % 360f;
        RightWheelRotation = (RightWheelRotation + rightDistance * rightDirection * 360 / WheelCircumference) % 360f;
        LeftWheel.localRotation = Quaternion.Euler(0, 0, LeftWheelRotation);
        RightWheel.localRotation = Quaternion.Euler(0, 0, RightWheelRotation);
        PrevLeftWheelPosition = leftPos;
        PrevRightWheelPosition = rightPos;
        #endregion
    }

    /// <summary>
    /// Clamps a wheel's measured distance off the ground so it only deviates a little from rest (WheelRadius).
    /// A smaller distance means the ground is higher, so the wheel rises.
    /// </summary>
    private float WheelTarget(float distanceOffGround)
    {
        return WheelRadius + Mathf.Clamp(distanceOffGround - WheelRadius, -MaxWheelRise, MaxWheelDrop);
    }

    private bool RaycastToGround(Vector3 point, out float distance)
    {
        if (Dimensions.CurrentDimensionId != Dimensions.OVERWORLD) //All interiors have the same elevation everywhere
        {
            distance = point.y - 20f;
            return true;
        }

        var hasHit = Physics.Raycast(point + RaycastVectorUp, Vector3.down, out RaycastHit hit, RaycastDistance2, RaycastLayers);

        //Floating platforms have no terrain collider at deck height (the terrain is drawn at the seabed), so rest on the deck instead
        if (FloatingPlatforms.TryGetDeckHeight(point, out var deckY))
        {
            var deckDistance = point.y + RaycastDistance - deckY;
            if (deckDistance >= 0f && deckDistance <= RaycastDistance2 && (!hasHit || deckDistance < hit.distance))
            {
                distance = deckDistance - RaycastDistance;
                return true;
            }
        }

        if (hasHit)
        {
            distance = hit.distance - RaycastDistance;
            return true;
        }

        distance = 0f;
        return false;
    }

    private void TerrainChunk_ElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile)
    {
        var curTile = LargeHexTile.FromPosition(transform.position, changedLargeHexTile.Dimension);
        if (!IsOccupied && changedLargeHexTile.DistanceTo(curTile) <= 1)
        {
            UpdateProceduralAnimations(false);
        }
    }

    public override void OnMount(Player player, DeployableEntity deployable)
    {
        base.OnMount(player, deployable);

        player.IKManager.SetHandIKTargets(LeftHandleIKTarget, RightHandleIKTarget);
        IsOccupied = true;
    }

    public override void OnDismount(Player player, DeployableEntity deployable)
    {
        base.OnDismount(player, deployable);

        player.IKManager.SetHandIKTargets(null, null);
        IsOccupied = false;
        AnimationTimeLeft = ANIMATION_DURATION_AFTER_DISMOUNT;
    }
}