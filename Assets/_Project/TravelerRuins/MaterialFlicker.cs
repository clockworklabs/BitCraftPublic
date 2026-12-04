using System.Collections;
using UnityEngine;

public class CinematicLightFlicker : MonoBehaviour
{
    public Renderer targetRenderer;

    [Header("Main Texture Set 1 (Original)")]
    public Texture originalMainTexture;
    public Texture originalEmissionTexture;

    [Header("Main Texture Set 2 (Flicker)")]
    public Texture flickerMainTexture;
    public Texture flickerEmissionTexture;

    [Header("Flicker Timing")]
    public int quickFlickers = 5;
    public float quickFlickerSpeedMin = 0.05f;
    public float quickFlickerSpeedMax = 0.15f;
    public int slowFlickers = 3;
    public float slowFlickerSpeedMin = 0.25f;
    public float slowFlickerSpeedMax = 0.6f;
    public float finalDelay = 1.0f;

    [Header("Control")]
    public bool startFlickeringOnStart = false;

    private Material targetMaterial;
    private bool isFlickering = false;

    void Start()
    {
        if (targetRenderer != null)
        {
            targetMaterial = targetRenderer.material;
            if (startFlickeringOnStart)
            {
                StartCoroutine(FlickerSequence());
            }
        }
        else
        {
            Debug.LogError("Renderer not assigned!");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F) && !isFlickering)
        {
            StartCoroutine(FlickerSequence());
        }
    }

    IEnumerator FlickerSequence()
    {
        isFlickering = true;

        // Quick flickers with varied timing
        for (int i = 0; i < quickFlickers; i++)
        {
            ToggleFlicker(true);
            yield return new WaitForSeconds(Random.Range(quickFlickerSpeedMin, quickFlickerSpeedMax));
            ToggleFlicker(false);
            yield return new WaitForSeconds(Random.Range(quickFlickerSpeedMin, quickFlickerSpeedMax));
        }

        // Slow flickers with different on/off durations
        for (int i = 0; i < slowFlickers; i++)
        {
            ToggleFlicker(true);
            yield return new WaitForSeconds(Random.Range(slowFlickerSpeedMin, slowFlickerSpeedMax));
            ToggleFlicker(false);
            yield return new WaitForSeconds(Random.Range(slowFlickerSpeedMin, slowFlickerSpeedMax));
        }

        // Final delay before staying on
        yield return new WaitForSeconds(finalDelay);

        // Light stays on
        ToggleFlicker(true);
        isFlickering = false;
    }

    private void ToggleFlicker(bool state)
    {
        targetMaterial.SetTexture("_BaseMap", state ? flickerMainTexture : originalMainTexture);
        targetMaterial.SetTexture("_EmissionMap", state ? flickerEmissionTexture : originalEmissionTexture);
    }
}