using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class FloatingGhostMotion : MonoBehaviour
{
    public StarStoneFollow follow;
    public float maxLeanAngle = 35f;
    public float speedForFullLean = 4f;
    public float leanResponse = 6f;
    [Range(0f, 0.2f)] public float deformationAmount = 0.15f;

    private MeshFilter meshFilter;
    private Mesh originalMesh;
    private Mesh animatedMesh;
    private Vector3[] restVertices;
    private Vector3[] vertices;
    private float[] weights;
    private Quaternion restRotation;
    private Vector3 previousPosition;
    private float lean;
    private float leanVelocity;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        originalMesh = meshFilter.sharedMesh;
        restRotation = transform.localRotation;
        if (follow == null)
        {
            enabled = false;
            return;
        }

        // Rigid pets can lean without a readable mesh or a runtime mesh copy.
        if (deformationAmount <= 0f || originalMesh == null || !originalMesh.isReadable)
            return;

        animatedMesh = Instantiate(originalMesh);
        animatedMesh.name = originalMesh.name + " (Animated Ghost)";
        animatedMesh.MarkDynamic();
        meshFilter.sharedMesh = animatedMesh;
        restVertices = originalMesh.vertices;
        vertices = new Vector3[restVertices.Length];
        weights = new float[restVertices.Length];
        Bounds bounds = originalMesh.bounds;
        for (int i = 0; i < weights.Length; i++)
        {
            float lowerHalf = Mathf.InverseLerp(bounds.center.y, bounds.min.y, restVertices[i].y);
            weights[i] = Mathf.SmoothStep(0f, 1f, lowerHalf);
        }
    }

    private void OnEnable()
    {
        if (follow != null)
            previousPosition = follow.transform.position;
        lean = 0f;
        leanVelocity = 0f;
    }

    private void LateUpdate()
    {
        Vector3 position = follow.transform.position;
        Vector3 movement = position - previousPosition;
        previousPosition = position;
        movement.y = 0f;
        // Ignore teleports and floating-origin shifts instead of treating them as acceleration.
        float speed = Time.deltaTime > 0f && movement.sqrMagnitude < 100f
            ? Vector3.Dot(movement, follow.bobParent.forward) / Time.deltaTime
            : 0f;
        float targetLean = maxLeanAngle * Mathf.Clamp(speed / Mathf.Max(0.01f, speedForFullLean), -1f, 1f);
        UpdateLean(targetLean, Time.deltaTime);
        // Apply pitch in the facing parent's space, before the imported mesh orientation.
        transform.localRotation = Quaternion.Euler(lean, 0f, 0f) * restRotation;
        if (animatedMesh != null)
            Deform(Time.time * follow.bobSpeed);
    }

    private void UpdateLean(float target, float deltaTime)
    {
        // A lightly underdamped spring gives braking a small recoil before settling.
        float remaining = Mathf.Min(deltaTime, 0.1f);
        float frequency = Mathf.Max(0.01f, leanResponse);
        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, 1f / 120f);
            leanVelocity += ((target - lean) * frequency * frequency
                - 1.3f * frequency * leanVelocity) * step;
            lean += leanVelocity * step;
            remaining -= step;
        }
    }

    private void Deform(float phase)
    {
        Bounds bounds = originalMesh.bounds;
        float amplitude = bounds.size.y * deformationAmount;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertex = restVertices[i];
            float weight = weights[i];
            float wave = phase - weight * 1.2f;
            // Bob height is sin(phase): expand while descending, contract while rising.
            float widthScale = 1f - Mathf.Cos(phase) * deformationAmount * 2f * weight;
            vertex.x = bounds.center.x + (vertex.x - bounds.center.x) * widthScale;
            vertex.z = bounds.center.z + (vertex.z - bounds.center.z) * widthScale;
            vertex.y += Mathf.Sin(wave) * amplitude * weight;
            vertex.x += Mathf.Cos(wave) * amplitude * weight * 0.5f;
            vertex.z += Mathf.Sin(wave + 0.7f) * amplitude * weight * 0.35f;
            vertices[i] = vertex;
        }
        animatedMesh.vertices = vertices;
        animatedMesh.RecalculateNormals();
        animatedMesh.RecalculateBounds();
    }

    private void OnDisable()
    {
        transform.localRotation = restRotation;
        if (animatedMesh == null)
            return;
        animatedMesh.vertices = restVertices;
        animatedMesh.normals = originalMesh.normals;
        animatedMesh.bounds = originalMesh.bounds;
    }

    private void OnDestroy()
    {
        if (animatedMesh != null)
        {
            meshFilter.sharedMesh = originalMesh;
            Destroy(animatedMesh);
        }
    }
}