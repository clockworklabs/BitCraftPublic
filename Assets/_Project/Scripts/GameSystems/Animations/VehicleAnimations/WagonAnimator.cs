using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

[RequireComponent(typeof(MobileEntityBehavior))]
[DefaultExecutionOrder(-100)] //To avoid jittering this script needs to run AFTER MobileEntityBehavior coroutine moves the deployable, but BEFORE Player.LateUpdate
public class WagonAnimator : DeployableAnimator
{
    const float ANIMATION_DURATION_AFTER_DISMOUNT = 0.5f;
    //Below this height difference the diagonal wheels are treated as level. Kept tiny so smoothed bumps don't make the tilt pop in
    const float DIAGONAL_TILT_EPSILON = 0.005f;

    public float RaycastDistance = 10f;
    public LayerMask RaycastLayers;

    [Space]
    public float FrontWheelRadius;
    public float BackWheelRadius;
    [Tooltip("Can be used to elevate wegon handles if a player is pulling the wegon")]
    public float OccupiedHandlePitchOffset;
    [Tooltip("Can be used to lower wegon handles when nobody is pulling the wegon")]
    public float VacantHandlePitchOffset;

    [Header("Suspension")]
    [Tooltip("Max distance a wheel can rise above its rest height to follow the ground. Bigger steps are ignored so the wagon doesn't tilt to awkward angles")]
    public float MaxWheelRise = 0.8f;
    [Tooltip("Max distance a wheel can drop below its rest height to follow the ground")]
    public float MaxWheelDrop = 0.4f;
    [Tooltip("Max distance the ground under the driver can move the handles/driver up or down. Keeps the player's arms at a sane angle")]
    public float MaxHandleOffset = 0.15f;
    [Tooltip("How fast wheels react to bumps (Hz)")]
    public float WheelSpringFrequency = 4f;
    [Tooltip("1 = no overshoot. Lower values make the wheel overshoot and rebound a little after a bump")]
    [Range(0.1f, 1f)]
    public float WheelSpringDamping = 0.25f;
    [Tooltip("How fast the handles react to the ground under the driver (Hz)")]
    public float HandleSpringFrequency = 2.5f;
    [Range(0.1f, 1f)]
    public float HandleSpringDamping = 0.7f;

    [Header("Interpolation")]
    public float PlayerElevationInterpolationSpeed = 20f;

    [Header("General transforms")]
    [Tooltip("Root of the wegon MODEL (not prefab root)")]
    public Transform WagonRoot;
    [Tooltip("Wagon body mesh")]
    public Transform WagonBody;
    [Tooltip("Transform that player gets parented to")]
    public Transform DriverSlotTransform;
    [Tooltip("Transform that defines center of mass for the wagon. This will be used to determine which way wagon should tilt when one wheel is higher / lower than the rest")]
    public Transform CenterOfMass;

    [Header("Wheels")]
    [Tooltip("Front left wheel mesh")]
    public Transform FrontLeftWheel;
    [Tooltip("Center of front left wheel. This will be used for raycasts")]
    public Transform FrontLeftWheelCenter;
    [Tooltip("Front right wheel mesh")]
    public Transform FrontRightWheel;
    [Tooltip("Center of front right wheel. This will be used for raycasts")]
    public Transform FrontRightWheelCenter;
    [Tooltip("Back left wheel mesh")]
    public Transform BackLeftWheel;
    [Tooltip("Center of back left wheel. This will be used for raycasts")]
    public Transform BackLeftWheelCenter;
    [Tooltip("Back right wheel mesh")]
    public Transform BackRightWheel;
    [Tooltip("Center of back right wheel. This will be used for raycasts")]
    public Transform BackRightWheelCenter;

    [Header("Handles")]
    public Transform HandlesMesh;
    [Tooltip("Cart's left handle. This will be used for raycasts")]
    public Transform LeftHandle;
    [Tooltip("Left handle target for player arm IK. Needs to be slightly above actual handle. Rotation affects hand rotation")]
    public Transform LeftHandleIKTarget;
    [Tooltip("Cart's right handle. This will be used for raycasts")]
    public Transform RightHandle;
    [Tooltip("Right handle target for player arm IK. Needs to be slightly above actual handle. Rotation affects hand rotation")]
    public Transform RightHandleIKTarget;

    //These are useful for debugging
    //public int offsetFL;
    //public int offsetFR;
    //public int offsetBL;
    //public int offsetBR;

    //Private fields are sorted in order they're accessed for better data locality
    //LateUpdate
    private bool IsOccupied;
    private float AnimationTimeLeft; //Animate wagon for a while after driver dismounts

    //Reset values
    private Vector3 WagonRootOriginalOffset;
    private Quaternion WagonRootOriginalRotation;
    private Vector3 DriverSlotOriginalPosition;
    private Quaternion HandlesOriginalRotation;

    //Raycast
    private Vector3 RaycastVectorUp;
    private float RaycastDistance2;

    //Wagon tilt
    private bool CenterOfMassLeftOfBlFr = false;
    private bool CenterOfMassLeftOfBrFl = true;
    private float DiagonalGroundMagnitudeBlFr;
    private float BrDistanceToBrFlPerpendicular;
    private float BlFrLerpPerpendicularToBr;
    private float DiagonalGroundMagnitudeBrFl;
    private float BrFlLerpPerpendicularToBl;
    private float BlDistanceToBlFrPerpendicular;
    private Matrix4x4 CoordinateSystemBlFr;
    private Matrix4x4 CoordinateSystemBlFrInverse;
    private Matrix4x4 CoordinateSystemBrFl;
    private Matrix4x4 CoordinateSystemBrFlInverse; //Iversing matrix is non-trivial so it's faster to cache it

    //Handles
    private float HandleToFrontAxleDistance;
    private Vector3 LeftHandleOffsetFromHandlesRoot;
    private Vector3 RightHandleOffsetFromHandlesRoot;

    //Wheel rotation
    private Vector3 PrevFrontLeftWheelPosition;
    private Vector3 PrevFrontRightWheelPosition;
    private Vector3 PrevBackLeftWheelPosition;
    private Vector3 PrevBackRightWheelPosition;
    private Vector3 WheelPlaneNormal;
    private Vector3 FrontAxleToHandleVector;
    private float FrontWheelCircumference;
    private float BackWheelCircumference;
    private float FrontLeftWheelRotation;
    private float FrontRightWheelRotation;
    private float BackLeftWheelRotation;
    private float BackRightWheelRotation;

    //Suspension
    private SuspensionSpring FrontLeftWheelSpring;
    private SuspensionSpring FrontRightWheelSpring;
    private SuspensionSpring BackLeftWheelSpring;
    private SuspensionSpring BackRightWheelSpring;
    private SuspensionSpring HandlesSpring;
    private bool SuspensionSettled;



    public void Start()
    {
        if (FrontWheelRadius <= 0 || BackWheelRadius <= 0)
        {
            Debug.LogError("Cart wheen radius needs to be >0");
        }
        if (RaycastDistance <= Mathf.Max(FrontWheelRadius, BackWheelRadius))
        {
            Debug.LogError("Raycast distance must be greater than wheel radius");
        }

        RaycastVectorUp = Vector3.up * RaycastDistance;
        RaycastDistance2 = RaycastDistance + RaycastDistance;

        WagonRootOriginalOffset = WagonRoot.localPosition;
        WagonRootOriginalRotation = WagonRoot.localRotation;
        DriverSlotOriginalPosition = DriverSlotTransform.localPosition;
        HandlesOriginalRotation = HandlesMesh.localRotation;

        var frontAxleCenterWorld = (FrontLeftWheelCenter.position + FrontRightWheelCenter.position) / 2f;
        var handlesCenterWorld = (LeftHandle.position + RightHandle.position) / 2f;
        handlesCenterWorld.y = frontAxleCenterWorld.y;
        FrontAxleToHandleVector = transform.InverseTransformDirection(handlesCenterWorld - frontAxleCenterWorld);
        HandleToFrontAxleDistance = FrontAxleToHandleVector.magnitude;
        RightHandleOffsetFromHandlesRoot = RightHandleIKTarget.position - WagonBody.position;
        LeftHandleOffsetFromHandlesRoot = HandlesMesh.InverseTransformPoint(LeftHandleIKTarget.position);
        RightHandleOffsetFromHandlesRoot = HandlesMesh.InverseTransformPoint(RightHandleIKTarget.position);
        WheelPlaneNormal = FrontRightWheelCenter.localPosition - FrontLeftWheelCenter.localPosition;
        FrontWheelCircumference = 2 * Mathf.PI * FrontWheelRadius;
        BackWheelCircumference = 2 * Mathf.PI * BackWheelRadius;

        var blGround = BackLeftWheelCenter.position + Vector3.down * BackWheelRadius;
        var brGround = BackRightWheelCenter.position + Vector3.down * BackWheelRadius;
        var flGround = FrontLeftWheelCenter.position + Vector3.down * FrontWheelRadius;
        var frGround = FrontRightWheelCenter.position + Vector3.down * FrontWheelRadius;
        var blToFr = blGround - frGround;
        var brToFl = brGround - flGround;
        var blxz = blGround.xz();
        var brxz = brGround.xz();
        var flxz = flGround.xz();
        var frxz = frGround.xz();

        var blFrXz = blToFr.xz();
        var blFrPerpendicular = new Vector2(blFrXz.y, -blFrXz.x);
        MathUtil.LineSegmentIntersection(blxz, frxz, brxz - blFrPerpendicular, brxz + blFrPerpendicular, out var ip1);
        var ip1xyz = ip1.xyz(blGround.y);
        BlFrLerpPerpendicularToBr = (blxz - ip1).magnitude / blToFr.xz().magnitude;
        BrDistanceToBrFlPerpendicular = (brxz - ip1).magnitude;

        var brFlXz = brToFl.xz();
        var brFlPerpendicular = new Vector2(brFlXz.y, -brFlXz.x);
        MathUtil.LineSegmentIntersection(brxz, flxz, blxz - brFlPerpendicular, blxz + brFlPerpendicular, out var ip2);
        var ip2xyz = ip2.xyz(blGround.y);
        BrFlLerpPerpendicularToBl = (brxz - ip2).magnitude / brToFl.xz().magnitude;
        BlDistanceToBlFrPerpendicular = (blxz - ip2).magnitude;

        var diagonalGroundCenterBrFl = (flGround + brGround) / 2f;
        var diagonalGroundCenterBlFr = (frGround + blGround) / 2f;
        DiagonalGroundMagnitudeBrFl = brToFl.magnitude;
        DiagonalGroundMagnitudeBlFr = blToFr.magnitude;
        CoordinateSystemBrFl = Matrix4x4.Translate(WagonRoot.InverseTransformPoint(ip2xyz)) * //Origin is between BL and FR wheels
                               Matrix4x4.Rotate(Quaternion.FromToRotation(WagonRoot.forward, brToFl)); //Origin forward is facing BL wheel
        CoordinateSystemBlFr = Matrix4x4.Translate(WagonRoot.InverseTransformPoint(ip1xyz)) * //Origin is between BL and FR wheels
                               Matrix4x4.Rotate(Quaternion.FromToRotation(WagonRoot.forward, blToFr)); //Origin forward is facing BL wheel
        CoordinateSystemBrFlInverse = CoordinateSystemBrFl.inverse;
        CoordinateSystemBlFrInverse = CoordinateSystemBlFr.inverse;

        CenterOfMassLeftOfBlFr = Vector3.Cross(blToFr, CenterOfMass.position - diagonalGroundCenterBlFr).y > 0f;
        CenterOfMassLeftOfBrFl = Vector3.Cross(brToFl, CenterOfMass.position - diagonalGroundCenterBrFl).y > 0f;
        if (CenterOfMassLeftOfBlFr || !CenterOfMassLeftOfBrFl)
        {
            Debug.LogError("Wagon animator currently only supports wagons with center of mass in the back. Ask Steve to implement front-heavy wagons and pray he has enough alcohol to get through it");
        }

        PrevFrontLeftWheelPosition = FrontLeftWheelCenter.position;
        PrevFrontRightWheelPosition = FrontRightWheelCenter.position;
        PrevBackLeftWheelPosition = BackLeftWheelCenter.position;
        PrevBackRightWheelPosition = BackRightWheelCenter.position;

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
        WagonRoot.localPosition = WagonRootOriginalOffset;
        WagonRoot.localRotation = WagonRootOriginalRotation;
        DriverSlotTransform.localPosition = DriverSlotOriginalPosition;
        HandlesMesh.localRotation = HandlesOriginalRotation;

        #region Raycasts
        float distance;
        //Offsets from the rest height (0 = wheel touching the ground at rest). Only follow the ground within a small range (a "bump"),
        //then let a spring ease each wheel there with a little rebound instead of snapping.
        float frontLeftTarget = WheelTarget(RaycastToGround(FrontLeftWheelCenter.position, out distance) ? distance - FrontWheelRadius : RaycastDistance);
        float frontRightTarget = WheelTarget(RaycastToGround(FrontRightWheelCenter.position, out distance) ? distance - FrontWheelRadius : RaycastDistance);
        float backLeftTarget = WheelTarget(RaycastToGround(BackLeftWheelCenter.position, out distance) ? distance - BackWheelRadius : RaycastDistance);
        float backRightTarget = WheelTarget(RaycastToGround(BackRightWheelCenter.position, out distance) ? distance - BackWheelRadius : RaycastDistance);
        float frontLeftWheelDistanceOffGround = StepWheel(ref FrontLeftWheelSpring, frontLeftTarget, interpolate, dt);
        float frontRightWheelDistanceOffGround = StepWheel(ref FrontRightWheelSpring, frontRightTarget, interpolate, dt);
        float backLeftWheelDistanceOffGround = StepWheel(ref BackLeftWheelSpring, backLeftTarget, interpolate, dt);
        float backRightWheelDistanceOffGround = StepWheel(ref BackRightWheelSpring, backRightTarget, interpolate, dt);
        //Leaving this as it's useful for debugging
        //frontLeftWheelDistanceOffGround -= offsetFL;
        //frontRightWheelDistanceOffGround -= offsetFR;
        //backLeftWheelDistanceOffGround -= offsetBL;
        //backRightWheelDistanceOffGround -= offsetBR;
        #endregion

        #region Tilt wagon
        var brFlDiff = frontLeftWheelDistanceOffGround - backRightWheelDistanceOffGround;
        var blFrDiff = frontRightWheelDistanceOffGround - backLeftWheelDistanceOffGround;

        #region Determine which wheel to ground
        bool groundBr = false;
        bool groundBl = false;
        //Check bl-br-fl and bl-br-fr triangles and determine which one doesn't clip ground
        var blfrcenter = (backLeftWheelDistanceOffGround + frontRightWheelDistanceOffGround) / 2f;
        var brflcenter = (backRightWheelDistanceOffGround + frontLeftWheelDistanceOffGround) / 2f;
        //TODO diagonal centers aren't the same (see BlFrLerpPerpendicularToBr)
        var brdiagdiff = blfrcenter - backRightWheelDistanceOffGround;
        var bldiagdiff = brflcenter - backLeftWheelDistanceOffGround;
        if (blfrcenter + brdiagdiff < frontLeftWheelDistanceOffGround + 0.1f) //BL-BR-FR and FL isn't clipping if we ground BR
        {
            groundBr = true;
        }
        else if (brflcenter + bldiagdiff < frontRightWheelDistanceOffGround + 0.1f) //BL-BR-FL and FR isn't clipping if we ground BL
        {
            groundBl = true;
        }
        else
        {
            Debug.LogError($"Unexpected terrain: BL {backLeftWheelDistanceOffGround} BR {backRightWheelDistanceOffGround} FL {frontLeftWheelDistanceOffGround} FR {frontRightWheelDistanceOffGround}");
        }
        #endregion

        Matrix4x4 matDiagonal = Matrix4x4.identity; //Matrix to transform to desired coordinate system (for single-wheel-grounding it's matrix to transform root to diagonal center)
        Matrix4x4 matDiagonalInverse = Matrix4x4.identity; //Inverse of the above matrix
        Matrix4x4 matRotation = Matrix4x4.identity; //Wagon root rotation relative to the a bove coordinate system
        float heightOffset = 0f;
        #region Ground back right wheel
        if (groundBr)
        {
            //BL-FR tilt
            var diagonalHeightDiff = frontRightWheelDistanceOffGround - backLeftWheelDistanceOffGround;
            if (Mathf.Abs(diagonalHeightDiff) > DIAGONAL_TILT_EPSILON)
            {
                var angleDiag = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(DiagonalGroundMagnitudeBlFr, Mathf.Abs(diagonalHeightDiff)) * Mathf.Sign(blFrDiff);
                var rotationDiag = Quaternion.AngleAxis(angleDiag, Vector3.left);
                matRotation = Matrix4x4.Rotate(rotationDiag); //Tilt of the diagonal wheels (BL and FR)
            }

            //BR rotation
            var elevationDiffDiagonalCenter = Mathf.Lerp(backLeftWheelDistanceOffGround, frontRightWheelDistanceOffGround, BlFrLerpPerpendicularToBr);
            heightOffset = -elevationDiffDiagonalCenter;
            var heightDiffFromDiagonal = backRightWheelDistanceOffGround - elevationDiffDiagonalCenter; //TODO diagonal centers aren't the same
            //var angleBR = Mathf.Atan2(heightDiffFromDiagonal, DiagonalGroundMagnitudeBlFrDiv2) * Mathf.Rad2Deg; //We can't simply do this because root is scaled or something idk
            var angleBR = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(BrDistanceToBrFlPerpendicular, Mathf.Abs(heightDiffFromDiagonal)) * Mathf.Sign(heightDiffFromDiagonal);
            var rotationBR = Quaternion.AngleAxis(angleBR, Vector3.forward);
            matRotation *= Matrix4x4.Rotate(rotationBR); //Rotation along the diagonal axis to ground BR

            matDiagonal = CoordinateSystemBlFr;
            matDiagonalInverse = CoordinateSystemBlFrInverse;
        }
        #endregion

        #region Ground back left wheel
        else if (groundBl)
        {
            //BR-FL tilt
            var diagonalHeightDiff = frontLeftWheelDistanceOffGround - backRightWheelDistanceOffGround;
            if (Mathf.Abs(diagonalHeightDiff) > DIAGONAL_TILT_EPSILON)
            {
                var angleDiag = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(DiagonalGroundMagnitudeBrFl, Mathf.Abs(diagonalHeightDiff)) * Mathf.Sign(brFlDiff);
                var rotationDiag = Quaternion.AngleAxis(angleDiag, Vector3.left);
                matRotation = Matrix4x4.Rotate(rotationDiag); //Tilt of the diagonal wheels (BR and FL)
            }

            //BL rotation
            var elevationDiffDiagonalCenter = Mathf.Lerp(backRightWheelDistanceOffGround, frontLeftWheelDistanceOffGround, BrFlLerpPerpendicularToBl);
            heightOffset = -elevationDiffDiagonalCenter;
            var heightDiffFromDiagonal = backLeftWheelDistanceOffGround - elevationDiffDiagonalCenter; //TODO diagonal centers aren't the same
            var angleBL = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(BlDistanceToBlFrPerpendicular, Mathf.Abs(heightDiffFromDiagonal)) * Mathf.Sign(heightDiffFromDiagonal);
            var rotationBL = Quaternion.AngleAxis(angleBL, Vector3.back);
            matRotation *= Matrix4x4.Rotate(rotationBL); //Rotation along the diagonal axis to ground BL

            matDiagonal = CoordinateSystemBrFl;
            matDiagonalInverse = CoordinateSystemBrFlInverse;
        }
        #endregion

        #region Front center of mass
        //#region Ground front right wheel
        //else if (!centerOfMassInTheBack & backLeftWheelNotHigherThanFrontRightWheel &
        //    (frontRightWheelNotHigherThanFrontLeftWheel | (frontWheelsOnSameElevation & backLeftWheelNotHigherThanBackRightWheel)))
        //{
        //    //BR-FL tilt
        //    var diagonalHeightDiff = frontLeftWheelDistanceOffGround - backRightWheelDistanceOffGround;
        //    if (Mathf.Abs(diagonalHeightDiff) > 0.1f)
        //    {
        //        var angleDiag = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(DiagonalGroundMagnitudeBrFl, diagonalHeightDiff);
        //        var rotationDiag = Quaternion.AngleAxis(angleDiag, Vector3.left);
        //        matRotation = Matrix4x4.Rotate(rotationDiag); //Tilt of the diagonal wheels (BR and FL)
        //    }
        //
        //    //FR rotation
        //    var elevationDiffDiagonalCenter = (backRightWheelDistanceOffGround + frontLeftWheelDistanceOffGround) / 2;
        //    heightOffset = -elevationDiffDiagonalCenter;
        //    var heightDiffFromDiagonal = frontRightWheelDistanceOffGround - elevationDiffDiagonalCenter;
        //    var angleFR = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(BrFlDistanceToFr, heightDiffFromDiagonal);
        //    var rotationFR = Quaternion.AngleAxis(angleFR, Vector3.forward);
        //    matRotation *= Matrix4x4.Rotate(rotationFR); //Rotation along the diagonal axis to ground FR
        //
        //    matDiagonal = CoordinateSystemBrFl;
        //}
        //#endregion
        //
        //#region Ground front left wheel
        //else if (!centerOfMassInTheBack & backRightWheelNotHigherThanFrontLeftWheel &
        //    (frontLeftWheelNotHigherThanFrontRightWheel | (frontWheelsOnSameElevation & backRightWheelNotHigherThanBackLeftWheel)))
        //{
        //    //BL-FR tilt
        //    var diagonalHeightDiff = frontRightWheelDistanceOffGround - backLeftWheelDistanceOffGround;
        //    if (Mathf.Abs(diagonalHeightDiff) > 0.1f)
        //    {
        //        var angleDiag = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(DiagonalGroundMagnitudeBlFr, diagonalHeightDiff);
        //        var rotationDiag = Quaternion.AngleAxis(angleDiag, Vector3.right);
        //        matRotation = Matrix4x4.Rotate(rotationDiag); //Tilt of the diagonal wheels (BL and FR)
        //    }
        //
        //    //FL rotation
        //    var elevationDiffDiagonalCenter = (backLeftWheelDistanceOffGround + frontRightWheelDistanceOffGround) / 2;
        //    heightOffset = -elevationDiffDiagonalCenter;
        //    var heightDiffFromDiagonal = frontLeftWheelDistanceOffGround - elevationDiffDiagonalCenter;
        //    var angleBR = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(BlFrDistanceToFl, heightDiffFromDiagonal);
        //    var rotationBR = Quaternion.AngleAxis(angleBR, Vector3.back);
        //    matRotation *= Matrix4x4.Rotate(rotationBR); //Rotation along the diagonal axis to ground FL
        //
        //    matDiagonal = CoordinateSystemBlFr;
        //}
        //#endregion
        #endregion

        #region Shouldn't be needed anymore
        //else //Either all wheels are on even surface or both right wheels are higher/lower than left wheels. We simply need to rotate wagon around Z axis
        //{
        //    if (Mathf.Abs(minDistanceFromGround) > 0.1f | Mathf.Abs(maxDistanceFromGround) > 0.1f) //Wagon is tilted to one side
        //    {
        //        if (Mathf.Abs(backLeftWheelDistanceOffGround - backRightWheelDistanceOffGround) < 0.1f && Mathf.Abs(frontLeftWheelDistanceOffGround - frontRightWheelDistanceOffGround) < 0.1f)
        //        {
        //            //Front-back tilt
        //            var elevationDiffSideWheels = backRightWheelDistanceOffGround - frontRightWheelDistanceOffGround;
        //            var angle = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(AxleDistance, Mathf.Abs(elevationDiffSideWheels)) * Mathf.Sign(elevationDiffSideWheels);
        //            //float angle = Mathf.Atan2(elevationDiffSideWheels, AxleDistance) * Mathf.Rad2Deg;
        //            matRotation = WagonRootInverseRotationMatrix * Matrix4x4.Rotate(Quaternion.AngleAxis(angle, Vector3.left)) * WagonRootRotationMatrix;
        //            heightOffset = -(backRightWheelDistanceOffGround + frontRightWheelDistanceOffGround) / 2f;
        //        }
        //        else if (Mathf.Abs(backLeftWheelDistanceOffGround - frontLeftWheelDistanceOffGround) < 0.1f && Mathf.Abs(backRightWheelDistanceOffGround - frontRightWheelDistanceOffGround) < 0.1f)
        //        {
        //            //Left-right tilt
        //            var elevationDiffBackWheels = backLeftWheelDistanceOffGround - backRightWheelDistanceOffGround;
        //            var angle = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(AvgAxleLength, Mathf.Abs(elevationDiffBackWheels)) * Mathf.Sign(elevationDiffBackWheels);
        //            //float angle = Mathf.Atan2(elevationDiffBackWheels, BackAxleLength) * Mathf.Rad2Deg;
        //            matRotation = WagonRootInverseRotationMatrix * Matrix4x4.Rotate(Quaternion.AngleAxis(angle, Vector3.forward)) * WagonRootRotationMatrix;
        //            heightOffset = -(backLeftWheelDistanceOffGround + backRightWheelDistanceOffGround) / 2f;
        //        }
        //        else
        //        {
        //            Debug.LogError($"Unexpected wagon tilt: BL {backLeftWheelDistanceOffGround} BR {backRightWheelDistanceOffGround} FL {frontLeftWheelDistanceOffGround} FR {frontRightWheelDistanceOffGround}");
        //        }
        //
        //        matDiagonal = CoordinateSystemWagonCenter;
        //        matDiagonalInverse = CoordinateSystemWagonCenterInverse;
        //    }
        //    else { } //Otherwise cart is on even surface
        //}
        #endregion

        #region Apply transform
        var matVector = matDiagonal * matRotation * matDiagonalInverse;
        var matRoot = WagonRoot.localToWorldMatrix;
        var matComplete = matRoot * matVector * matRoot.inverse; //local (WagonRoot) -> coordinateSystem -> rotated -> world

        var rootPos = WagonRoot.position;
        var rootNewPosition = matComplete.MultiplyPoint(rootPos) - rootPos;
        var rootNewForward = matVector.MultiplyVector(Vector3.forward);
        var rootNewUp = matVector.MultiplyVector(Vector3.up);
        var newRootPos = WagonRoot.localPosition + rootNewPosition + Vector3.up * heightOffset;
        var newRootRot = WagonRoot.localRotation * Quaternion.LookRotation(rootNewForward, rootNewUp);
        //No extra interpolation needed: the wheel offsets are already smoothed by the suspension springs
        WagonRoot.localPosition = newRootPos;
        WagonRoot.localRotation = newRootRot;
        #endregion
        #endregion

        #region Handles
        //Raycast player to ground (player position is used for handles)
        float driverRaw = RaycastToGround(DriverSlotTransform.position, out distance) ? distance : 0f;
        float driverTarget = Mathf.Clamp(driverRaw, -MaxHandleOffset, MaxHandleOffset);
        float driverOffset = interpolate
            ? HandlesSpring.Step(driverTarget, HandleSpringFrequency, HandleSpringDamping, dt)
            : HandlesSpring.Reset(driverTarget);
        var handleHeightOffset = driverOffset;

        SuspensionSettled = FrontLeftWheelSpring.IsSettled(frontLeftTarget) && FrontRightWheelSpring.IsSettled(frontRightTarget) &&
                            BackLeftWheelSpring.IsSettled(backLeftTarget) && BackRightWheelSpring.IsSettled(backRightTarget) &&
                            HandlesSpring.IsSettled(driverTarget);

        //Pitch root of handle model based on elevation difference
        float handlePitch = MathUtil.IsoscelesTriangle_AngleBetweenSameLengthSides(HandleToFrontAxleDistance, Mathf.Abs(handleHeightOffset)) * Mathf.Sign(handleHeightOffset);
        var r2 = HandlesMesh.localRotation.eulerAngles;
        r2.z = handlePitch + (IsOccupied ? OccupiedHandlePitchOffset : VacantHandlePitchOffset) - WagonRoot.localEulerAngles.z;
        HandlesMesh.localRotation = Quaternion.Euler(r2);

        //Move driver slot up or down for better foot IK
        if (IsOccupied)
        {
            var pos = DriverSlotOriginalPosition;
            var targetY = pos.y - driverOffset;
            pos.y = interpolate ? Mathf.MoveTowards(driverSlotPositionY, targetY, PlayerElevationInterpolationSpeed * Time.deltaTime) : targetY;
            DriverSlotTransform.localPosition = pos;
        }

        //Update IK targets
        LeftHandleIKTarget.position = HandlesMesh.TransformPoint(LeftHandleOffsetFromHandlesRoot);
        RightHandleIKTarget.position = HandlesMesh.TransformPoint(RightHandleOffsetFromHandlesRoot);
        #endregion

        #region Rotate wheels
        var frontLeftPos = FrontLeftWheelCenter.position;
        var frontRightPos = FrontRightWheelCenter.position;
        var backLeftPos = BackLeftWheelCenter.position;
        var backRightPos = BackRightWheelCenter.position;

        var frontLeftPosDiff = frontLeftPos - PrevFrontLeftWheelPosition;
        var frontRightPosDiff = frontRightPos - PrevFrontRightWheelPosition;
        var backLeftPosDiff = backLeftPos - PrevBackLeftWheelPosition;
        var backRightPosDiff = backRightPos - PrevBackRightWheelPosition;

        var frontLeftLocal = FrontLeftWheelCenter.InverseTransformDirection(frontLeftPosDiff);
        var frontRightLocal = FrontRightWheelCenter.InverseTransformDirection(frontRightPosDiff);
        var backLeftLocal = BackLeftWheelCenter.InverseTransformDirection(backLeftPosDiff);
        var backRightLocal = BackRightWheelCenter.InverseTransformDirection(backRightPosDiff);

        var frontLeftDistance = Vector3.ProjectOnPlane(frontLeftLocal, WheelPlaneNormal).magnitude;
        var frontRightDistance = Vector3.ProjectOnPlane(frontRightLocal, WheelPlaneNormal).magnitude;
        var backLeftDistance = Vector3.ProjectOnPlane(backLeftLocal, WheelPlaneNormal).magnitude;
        var backRightDistance = Vector3.ProjectOnPlane(backRightLocal, WheelPlaneNormal).magnitude;

        float leftDirection = Mathf.Sign(Vector3.Dot(frontLeftLocal, FrontAxleToHandleVector));
        float rightDirection = Mathf.Sign(Vector3.Dot(frontRightLocal, FrontAxleToHandleVector));

        FrontLeftWheelRotation = (FrontLeftWheelRotation + frontLeftDistance * leftDirection * 360 / FrontWheelCircumference) % 360f;
        FrontRightWheelRotation = (FrontRightWheelRotation + frontRightDistance * rightDirection * 360 / FrontWheelCircumference) % 360f;
        BackLeftWheelRotation = (BackLeftWheelRotation + backLeftDistance * leftDirection * 360 / BackWheelCircumference) % 360f;
        BackRightWheelRotation = (BackRightWheelRotation + backRightDistance * rightDirection * 360 / BackWheelCircumference) % 360f;

        FrontLeftWheel.localRotation = Quaternion.Euler(0, 0, FrontLeftWheelRotation);
        FrontRightWheel.localRotation = Quaternion.Euler(0, 0, FrontRightWheelRotation);
        BackLeftWheel.localRotation = Quaternion.Euler(0, 0, BackLeftWheelRotation);
        BackRightWheel.localRotation = Quaternion.Euler(0, 0, BackRightWheelRotation);

        PrevFrontLeftWheelPosition = frontLeftPos;
        PrevFrontRightWheelPosition = frontRightPos;
        PrevBackLeftWheelPosition = backLeftPos;
        PrevBackRightWheelPosition = backRightPos;
        #endregion
    }

    /// <summary>
    /// Clamps a wheel's offset from its rest height so it only nudges a little. Negative = ground is higher, so the wheel rises.
    /// </summary>
    private float WheelTarget(float offsetFromRest)
    {
        return Mathf.Clamp(offsetFromRest, -MaxWheelRise, MaxWheelDrop);
    }

    private float StepWheel(ref SuspensionSpring spring, float target, bool interpolate, float dt)
    {
        return interpolate ? spring.Step(target, WheelSpringFrequency, WheelSpringDamping, dt) : spring.Reset(target);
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