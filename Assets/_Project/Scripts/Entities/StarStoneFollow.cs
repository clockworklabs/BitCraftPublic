using UnityEngine;
using System.Collections.Generic;

public class StarStoneFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    public float followSpeed = 5f;
    public float maxDistance = 10f;
    public float targetHeightOffset = 1.8f;

    [Header("Floating Child Settings")]
    public Transform bobParent;
    public float bobHeight = 0.5f;
    public float bobSpeed = 2f;
    public Vector3 rotationSpeed = new Vector3(30f, 45f, 15f);
    public bool faceOwner;
    public bool useFollowMomentum;
    private Vector3 followVelocity;

    // Hardcoded avoidance values
    private const float AVOIDANCE_RADIUS = 3f;
    private const float AVOIDANCE_STRENGTH = 3f;
    private const float MAX_AVOIDANCE_MAGNITUDE = 1.5f; // Prevent overcorrection
    private const float AVOIDANCE_SMOOTH_TIME = 0.1f;

    private Vector3 currentAvoidanceOffset = Vector3.zero;
    private Vector3 avoidanceVelocity = Vector3.zero;
    private PetEntity _petEntity;
    private Player _owner;

    private void Awake()
    {
        _petEntity = GetComponent<PetEntity>();
    }

    private void OnEnable()
    {
        _petEntity.OnInit += Init;
    }

    private void OnDisable()
    {
        _petEntity.OnInit -= Init;
    }

    private void Init(Player owner)
    {
        _owner = owner;
        followVelocity = Vector3.zero;
        BobAnimation();
    }


    void Update()
    {
        if (_owner == null)
        {
            return;
        }

        FollowTarget();
        BobAnimation();
    }

    void FollowTarget()
    {
        Vector3 targetCenter = _owner.transform.position;

        Vector3 flatSelfPos = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatTargetPos = new Vector3(targetCenter.x, 0f, targetCenter.z);
        Vector3 flatAvoidance = Vector3.zero;

        // Avoid the player
        Vector3 toTarget = flatSelfPos - flatTargetPos;
        float distanceToTarget = toTarget.magnitude;

        if (distanceToTarget < AVOIDANCE_RADIUS && distanceToTarget > 0f)
        {
            float strength = Mathf.Clamp01((AVOIDANCE_RADIUS - distanceToTarget) / AVOIDANCE_RADIUS);
            flatAvoidance += toTarget.normalized * strength;
        }

        flatAvoidance *= AVOIDANCE_STRENGTH;

        // Smooth the avoidance offset (dampening jitter)
        flatAvoidance = Vector3.ClampMagnitude(flatAvoidance, MAX_AVOIDANCE_MAGNITUDE);
        currentAvoidanceOffset = Vector3.SmoothDamp(currentAvoidanceOffset, flatAvoidance, ref avoidanceVelocity, AVOIDANCE_SMOOTH_TIME);

        // Desired flat position
        Vector3 desiredFlatPos = flatSelfPos + currentAvoidanceOffset;

        // Clamp to maxDistance from target
        Vector3 directionToTarget = (flatTargetPos - desiredFlatPos).normalized;
        float flatDistance = Vector3.Distance(desiredFlatPos, flatTargetPos);
        if (flatDistance > maxDistance || (useFollowMomentum && directionToTarget.sqrMagnitude > 0f))
        {
            desiredFlatPos = flatTargetPos - directionToTarget * maxDistance;
        }

        // Final 3D position with target-relative height
        Vector3 desiredWorldPos = new Vector3(desiredFlatPos.x, _owner.transform.position.y, desiredFlatPos.z);

        // Lerp into place
        if (useFollowMomentum)
        {
            // Carry a little momentum through the stopping distance, then settle back.
            Vector3 position = transform.position;
            float remaining = Mathf.Min(Time.deltaTime, 0.1f);
            float frequency = Mathf.Max(0.01f, followSpeed);
            while (remaining > 0f)
            {
                float step = Mathf.Min(remaining, 1f / 120f);
                followVelocity += ((desiredWorldPos - position) * frequency * frequency
                    - 1.3f * frequency * followVelocity) * step;
                position += followVelocity * step;
                remaining -= step;
            }
            transform.position = position;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, desiredWorldPos, followSpeed * Time.deltaTime);
        }
    }

    void BobAnimation()
    {
        float bobOffset = targetHeightOffset + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        bobParent.localPosition = Vector3.up * bobOffset;
        if (faceOwner)
        {
            Vector3 direction = _owner.transform.position - bobParent.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                bobParent.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }
        else
        {
            bobParent.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
        }
    }
}