using System;
using UnityEngine;

namespace BitCraft
{
    public enum WorleyDistance { Euclidean, Manhattan, Chebyshev }

    [CreateAssetMenu(fileName = "NoiseSettings", menuName = "BitCraft/Noise Settings", order = 1)]
    public class NoiseSettings : ScriptableObject, IEquatable<NoiseSettings>
    {
        [Header("Core")] public NoiseFunctionTypeCode NoiseFunction = NoiseFunctionTypeCode.FBM;
        [Range(0.001f, 2f)] public float NoiseScale = 0.08f;
        public Vector2 NoiseOffset = Vector2.zero;
        [Range(0f, 1f)] public float NoiseThresholdBottom = 0.25f;
        [Range(0f, 1f)] public float NoiseThresholdTop = 0.85f;
        public int Seed = 12345;

        [Header("FBM")] [Range(1, 8)] public int NoiseOctaves = 3;
        [Range(0.1f, 1.0f)] public float NoisePersistence = 0.5f;
        [Range(1.5f, 4.0f)] public float NoiseLacunarity = 2.0f;

        [Header("Worley")] [Range(0f, 1f)] public float WorleyJitter = 1f;
        public WorleyDistance WorleyMetric = WorleyDistance.Euclidean;
        public bool WorleyInvert = true;

        [Header("Ridged / Turbulence")]
        [Range(0f, 1f)]
        public float RidgeSharpness = 0.75f;

        [Header("Domain Warp")] public float WarpStrength = 1.25f;
        public float WarpStrength2 = 0.5f;
        [Range(1, 5)] public int WarpOctaves = 2;

        [Header("Sinusoidal Pattern")] public Vector2 StripeDir = new Vector2(1, 0);
        public float StripeFrequency = 0.05f;
        [Range(0f, 1f)] public float StripeNoiseMix = 0.25f;

        [Header("Anisotropic (Gabor-like)")] public float AnisoAngleDeg = 20f;
        public float AnisoFrequency = 2f;
        [Range(1, 8)] public int AnisoOctaves = 3;

        [Header("Curl Noise")] public float CurlEpsilon = 0.02f;

        [Header("Worley F2-F1")] public bool WorleyEdgesInvert = false;

        [Header("Checker")]
        public float CheckerCellSize = 1f;           // in *scaled* domain units
        public float CheckerOnValue = 0.55f;        // inside default [0.25..0.85]
        public float CheckerOffValue = 0.15f;        // outside (so you can gate either)

        [Header("Natural Placement")]
        [Tooltip("Low-freq habitat bias (bigger = broader regions). Multiplies NoiseScale.")]
        [Range(0.05f, 2f)] public float NP_HabitatFreq = 0.4f;

        [Tooltip("How patchy the habitats are (0=smooth, 1=patchy).")]
        [Range(0f, 1f)] public float NP_Patchiness = 0.6f;

        [Tooltip("Bias toward/away from Voronoi edges: -1 = avoid edges, 0 = neutral, +1 = prefer edges.")]
        [Range(-1f, 1f)] public float NP_EdgeBias = -0.2f;

        [Tooltip("Domain warp strength to kill straight lines.")]
        [Range(0f, 2.5f)] public float NP_WarpStrength = 0.9f;

        [Tooltip("Gamma shaping. >1 tightens to dense islands, <1 widens coverage.")]
        [Range(0.4f, 2.5f)] public float NP_Gamma = 1.2f;

        [Tooltip("Small-scale variation amount (0..1).")]
        [Range(0f, 1f)] public float NP_MicroVar = 0.2f;


        // ---- Utility ----
        public NoiseSettings Clone()
        {
            var c = CreateInstance<NoiseSettings>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(this), c);
            return c;
        }

        public bool Equals(NoiseSettings other)
        {
            if (other == null) return false;
            return JsonUtility.ToJson(this) == JsonUtility.ToJson(other);
        }
    }
}