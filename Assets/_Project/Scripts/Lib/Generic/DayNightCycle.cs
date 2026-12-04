using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [SerializeField]
    private Light _sun;
    public Light Sun => _sun;

    [SerializeField]
    [Range(0.0f, 1.0f)]
    private float _offset;
    private float Offset => _offset;

#if UNITY_EDITOR
    [SerializeField]
    private long _debugTimeOfDay = -1;
#endif

    private static DayNightCycle _instance;
    private static DayNightCycle Instance => _instance;

    public static float TimeOfDay
    {
        get
        {
            if (Dimensions.CurrentDimensionId != Dimensions.OVERWORLD)
            {
                return Parameters.Daytime / 2;
            }
            var lengthOfDay = (Parameters.Daytime + Parameters.Nighttime);
            var delta = (int)(Mathf.Clamp01(Instance?.Offset ?? 0f) * lengthOfDay * 1000);
#if UNITY_EDITOR
            return (float)((((_instance?._debugTimeOfDay ?? -1) >= 0 ? _instance._debugTimeOfDay : ServerTime.CurrentTime) + delta) * 0.001 % lengthOfDay);
#else
            return (float)((ServerTime.CurrentTime + delta) * 0.001 % lengthOfDay);
#endif
        }
    }

    public static float NormalizedTimeOfDay
    {
        get
        {
            var lengthOfDay = (Parameters.Daytime + Parameters.Nighttime);
            return TimeOfDay / lengthOfDay;
        }
    }

    public static float NormalizedDayTime
    {
        get
        {
            if (!IsDay)
            {
                return -1f;
            }
            return TimeOfDay / Parameters.Daytime;
        }
    }

    public static float NormalizedNightTime
    {
        get
        {
            if (IsDay)
            {
                return -1f;
            }
            return (TimeOfDay - Parameters.Daytime) / Parameters.Nighttime;
        }
    }

    public static bool IsDay
    {
        get
        {
            return TimeOfDay < Parameters.Daytime;
        }
    }

    //Parameters can be null when switching regions, this silences some meaningless errors
    private static ParametersDesc Parameters => ParametersDesc.Values ?? new ParametersDesc() { Daytime = 5700, Nighttime = 1200 };

    [Header("Sunrise (Midnight to Noon)")]
    [SerializeField]
    private Gradient _sunriseSkyboxGradient;
    [SerializeField]
    private Gradient _sunriseDirectionalLightGradient;
    [SerializeField]
    private Gradient _sunriseAmbientLightGradient; // New ambient light gradient
    [SerializeField]
    private AnimationCurve _sunriseSunIntensity;
    [Header("Sunset (Noon to Midnight)")]
    [SerializeField]
    private Gradient _sunsetSkyboxGradient;
    [SerializeField]
    private Gradient _sunsetDirectionalLightGradient;
    [SerializeField]
    private Gradient _sunsetAmbientLightGradient; // New ambient light gradient
    [SerializeField]
    private AnimationCurve _sunsetSunIntensity;
    [SerializeField] private float _angleAtNoon = 30f;

    private float TimeOfDayToGradient(out Gradient lightGradient, out Gradient skyboxGradient, out Gradient ambientLightGradient, out AnimationCurve sunIntensity)
    {
        float t = TimeOfDay;
        if (t > BitCraft.Spacetime.ParametersDesc.Values.Daytime)
        {
            if (t <= BitCraft.Spacetime.ParametersDesc.Values.Daytime + BitCraft.Spacetime.ParametersDesc.Values.Nighttime * 0.5f)
            {
                // 0.5 - 1.0 on sunset gradient
                lightGradient = _sunsetDirectionalLightGradient;
                skyboxGradient = _sunsetSkyboxGradient;
                ambientLightGradient = _sunsetAmbientLightGradient; // Set ambient light gradient for sunset
                sunIntensity = _sunsetSunIntensity;
                return 0.5f + (t - BitCraft.Spacetime.ParametersDesc.Values.Daytime) / BitCraft.Spacetime.ParametersDesc.Values.Nighttime;
            }
            else
            {
                // 0.0 - 0.5 on sunrise gradient
                lightGradient = _sunriseDirectionalLightGradient;
                skyboxGradient = _sunriseSkyboxGradient;
                ambientLightGradient = _sunriseAmbientLightGradient; // Set ambient light gradient for sunrise
                sunIntensity = _sunriseSunIntensity;
                return (t - BitCraft.Spacetime.ParametersDesc.Values.Daytime - BitCraft.Spacetime.ParametersDesc.Values.Nighttime * 0.5f) / BitCraft.Spacetime.ParametersDesc.Values.Nighttime;
            }
        }

        if (t <= BitCraft.Spacetime.ParametersDesc.Values.Daytime * 0.5f)
        {
            // 0.5 - 1.0 on sunrise gradient
            lightGradient = _sunriseDirectionalLightGradient;
            skyboxGradient = _sunriseSkyboxGradient;
            ambientLightGradient = _sunriseAmbientLightGradient; // Set ambient light gradient for sunrise
            sunIntensity = _sunriseSunIntensity;
            return 0.5f + t / BitCraft.Spacetime.ParametersDesc.Values.Daytime;
        }
        else
        {
            // 0.0 - 0.5 on sunset gradient
            lightGradient = _sunsetDirectionalLightGradient;
            skyboxGradient = _sunsetSkyboxGradient;
            ambientLightGradient = _sunsetAmbientLightGradient; // Set ambient light gradient for sunset
            sunIntensity = _sunsetSunIntensity;
            return (t - BitCraft.Spacetime.ParametersDesc.Values.Daytime * 0.5f) / BitCraft.Spacetime.ParametersDesc.Values.Daytime;
        }
    }

    public Color UpdateSunlight(Color atmospheric, bool forceUpdate)
    {
        float pct = TimeOfDayToGradient(out Gradient lightGradient, out Gradient skyboxGradient, out Gradient ambientLightGradient, out AnimationCurve intensity);

        Color c = Color.Lerp(atmospheric, lightGradient.Evaluate(pct), intensity.Evaluate(pct));
        c.a = 1f;
        Sun.color = c;
        Sun.intensity = intensity.Evaluate(pct);

        Shader.SetGlobalColor("_SkyboxColor", skyboxGradient.Evaluate(pct));
        Shader.SetGlobalFloat("_SkyboxSunIntensity", intensity.Evaluate(pct));
        Shader.SetGlobalColor("_SkyboxLightColor", lightGradient.Evaluate(pct));
        Color originalColor = skyboxGradient.Evaluate(pct);
        Color.RGBToHSV(originalColor, out float h, out float s, out float v);
        s *= 0.5f; // Reduce saturation by 50%
        Color newColor = Color.HSVToRGB(h, s, v);
        RenderSettings.fogColor = newColor;

        // Set ambient light color based on the ambient light gradient
        RenderSettings.ambientLight = ambientLightGradient.Evaluate(pct);

        // Calculate directional light rotation based on time of day
        float minAngle = 35f; // Minimum angle (30 degrees)
        float maxAngle = 145f; // Maximum angle (150 degrees)

        var dayTime = BitCraft.Spacetime.ParametersDesc.Values.Daytime;
        var nightTime = BitCraft.Spacetime.ParametersDesc.Values.Nighttime;

        // Calculate the current sun height angle based on the time of day
        var sunHeightAngle = IsDay
            ? Mathf.Lerp(minAngle, maxAngle, TimeOfDay / dayTime)
            : Mathf.Lerp(maxAngle, minAngle, (TimeOfDay - dayTime) / nightTime);

        // Azimuth angle: apply the -90 offset to start the sun rising in the east
        var azimuthAngle = -90f;

        // the tilt of the orbital plane
        var dir = new Vector3(
            Mathf.Cos(Mathf.Deg2Rad * _angleAtNoon),
            Mathf.Sin(Mathf.Deg2Rad * _angleAtNoon),
            0f
        ).normalized;

        // Calculate the sun's rotation, combining azimuth and elevation
        var azimuthRotation = Quaternion.AngleAxis(azimuthAngle, Vector3.up);   // Azimuth rotation (horizontal)
        var orbitTiltRotation = Quaternion.AngleAxis(sunHeightAngle, dir);     // Elevation rotation (vertical)

        // Combine both rotations for the final directional light orientation
        var finalRotation = azimuthRotation * orbitTiltRotation;

        // Apply the calculated rotation to the directional light
        Sun.transform.rotation = finalRotation;

        return c;
    }

    public void Awake()
    {
        _instance = this;
        _offset = 0f;
    }
}