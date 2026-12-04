using UnityEngine;

public class EmissionBlink : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField, Min(0)] private int materialIndex;

    [Header("Emission")]
    [SerializeField, ColorUsage(false, true)] private Color emissionColor = Color.red;
    [SerializeField, Min(0f)] private float intensityX = 0f;
    [SerializeField, Min(0f)] private float intensityY = 5f;
    [SerializeField, Min(0.01f)] private float seconds = 1f;

    private static readonly int EmissionId =
        Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock properties;
    private float elapsed;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        properties = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        ApplyIntensity(intensityX);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        float t = Mathf.PingPong(
            elapsed / Mathf.Max(seconds, 0.01f), 1f);

        ApplyIntensity(Mathf.Lerp(intensityX, intensityY, t));
    }

    private void OnDisable()
    {
        ApplyIntensity(intensityX);
    }

    private void ApplyIntensity(float intensity)
    {
        if (targetRenderer == null || properties == null)
            return;

        targetRenderer.GetPropertyBlock(properties, materialIndex);

        Color emission = emissionColor.linear * intensity;
        properties.SetVector(EmissionId,
            new Vector4(emission.r, emission.g, emission.b, 1f));

        targetRenderer.SetPropertyBlock(properties, materialIndex);
    }
}