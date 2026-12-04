using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sunDirection : MonoBehaviour
{
    private Light directionalLight;
    public float shadowIntensity = 0.5f;

    void Start()
    {
        // Get the directional light attached to this object (if it exists)
        directionalLight = GetComponent<Light>();
        if (directionalLight == null || directionalLight.type != LightType.Directional)
        {
            Debug.LogWarning("sunDirection script requires a directional light attached to this object.");
        }
    }

    void Update()
    {
        Shader.SetGlobalVector("_SunDirectionSkybox", transform.forward);

        if (directionalLight != null)
        {
            float angle = Vector3.Angle(transform.forward, Vector3.up); // get angle between forward and up vectors
            if (angle <= 90)
            {
                shadowIntensity = Mathf.Lerp(1f, 0.5f, angle / 90f); // set value based on angle
            }
            else
            {
                shadowIntensity = Mathf.Lerp(0.5f, 1f, (angle - 90f) / 90f); // set value based on angle
            }

            // Set the directional light's shadow intensity based on the shadowIntensity variable
            directionalLight.shadowStrength = shadowIntensity;
        }
    }
}