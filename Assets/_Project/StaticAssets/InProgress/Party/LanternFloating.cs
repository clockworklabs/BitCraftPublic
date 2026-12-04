using UnityEngine;

public class LanternFloating : MonoBehaviour
{
    [System.Serializable]
    public class LanternData
    {
        public Transform transform;
        [Tooltip("Degrees per second on the Z axis")]
        public float rotationSpeed = 45f;
        [Tooltip("How high/low it bobs")]
        public float floatAmplitude = 0.5f;
        [Tooltip("How fast it bobs")]
        public float floatFrequency = 1f;

        [HideInInspector] public Vector3 startLocalPosition;
        [HideInInspector] public float phaseOffset;
    }

    public LanternData[] lanterns;

    void Start()
    {
        for (int i = 0; i < lanterns.Length; i++)
        {
            if (lanterns[i].transform != null)
            {
                // We store the LOCAL position to keep them relative to this script's object
                lanterns[i].startLocalPosition = lanterns[i].transform.localPosition;

                // Randomize the starting point of the sine wave
                lanterns[i].phaseOffset = Random.Range(0f, 10f);
            }
        }
    }

    void Update()
    {
        float time = Time.time;

        for (int i = 0; i < lanterns.Length; i++)
        {
            LanternData data = lanterns[i];
            if (data.transform == null) continue;

            // 1. Rotation on Z (Time.deltaTime ensures smooth frame-independent rotation)
            data.transform.Rotate(Vector3.forward, data.rotationSpeed * Time.deltaTime);

            // 2. Bobbing Math
            float movement = Mathf.Sin(time * data.floatFrequency + data.phaseOffset) * data.floatAmplitude;

            // 3. Update position relative to its starting local anchor
            // This prevents X and Z drift and allows the lanterns to move WITH a parent object
            Vector3 newPos = data.startLocalPosition;
            newPos.y += movement;
            data.transform.localPosition = newPos;
        }
    }
}