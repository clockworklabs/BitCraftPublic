using UnityEngine;

public class WorldRotationNormalizer : MonoBehaviour
{
    [SerializeField] private float minAngle = 0f;
    [SerializeField] private float maxAngle = 360f;

    private Vector3 _lastPosition;
    private bool _initialized = false;

    void LateUpdate()
    {
        if (!_initialized || transform.hasChanged)
        {
            ApplyRotation();
            transform.hasChanged = false;
        }
    }

    private void ApplyRotation()
    {
        _lastPosition = transform.position;
        _initialized = true;

        // Use a combined hash of position to get a good seed
        int hash = HashPosition(transform.position);
        System.Random prng = new System.Random(hash);

        float t = (float)prng.NextDouble(); // Value between 0 and 1
        float angle = Mathf.Lerp(minAngle, maxAngle, t);

        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    // Generate a better seed using position hashing
    private int HashPosition(Vector3 pos)
    {
        unchecked // Prevent overflow exceptions
        {
            int x = Mathf.RoundToInt(pos.x * 1000f);
            int z = Mathf.RoundToInt(pos.z * 1000f);
            int hash = 17;
            hash = hash * 31 + x;
            hash = hash * 31 + z;
            return hash;
        }
    }
}