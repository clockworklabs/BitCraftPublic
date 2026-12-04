#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    [CustomEditor(typeof(NoiseSettings))]
    public class NoiseSettingsEditor : Editor
    {
        SerializedProperty NoiseFunction;
        SerializedProperty NoiseScale, NoiseOffset, NoiseThresholdBottom, NoiseThresholdTop, Seed;

        // FBM core
        SerializedProperty NoiseOctaves, NoisePersistence, NoiseLacunarity;

        // Worley / F2-F1
        SerializedProperty WorleyJitter, WorleyMetric, WorleyInvert, WorleyEdgesInvert;

        // Ridged / Turbulence
        SerializedProperty RidgeSharpness;

        // Domain warp
        SerializedProperty WarpStrength, WarpStrength2, WarpOctaves;

        // Sinusoidal
        SerializedProperty StripeDir, StripeFrequency, StripeNoiseMix;

        // Anisotropic
        SerializedProperty AnisoAngleDeg, AnisoFrequency, AnisoOctaves;

        // Curl
        SerializedProperty CurlEpsilon;

        // Checker
        SerializedProperty CheckerCellSize, CheckerOnValue, CheckerOffValue;

        // Natural Placement
        SerializedProperty NP_HabitatFreq, NP_Patchiness, NP_EdgeBias, NP_WarpStrength, NP_Gamma, NP_MicroVar;

        void OnEnable()
        {
            // Core
            NoiseFunction = serializedObject.FindProperty("NoiseFunction");
            NoiseScale = serializedObject.FindProperty("NoiseScale");
            NoiseOffset = serializedObject.FindProperty("NoiseOffset");
            NoiseThresholdBottom = serializedObject.FindProperty("NoiseThresholdBottom");
            NoiseThresholdTop = serializedObject.FindProperty("NoiseThresholdTop");
            Seed = serializedObject.FindProperty("Seed");

            // FBM-like
            NoiseOctaves = serializedObject.FindProperty("NoiseOctaves");
            NoisePersistence = serializedObject.FindProperty("NoisePersistence");
            NoiseLacunarity = serializedObject.FindProperty("NoiseLacunarity");

            // Worley
            WorleyJitter = serializedObject.FindProperty("WorleyJitter");
            WorleyMetric = serializedObject.FindProperty("WorleyMetric");
            WorleyInvert = serializedObject.FindProperty("WorleyInvert");

            // Ridged / Turbulence
            RidgeSharpness = serializedObject.FindProperty("RidgeSharpness");

            // Domain warp
            WarpStrength = serializedObject.FindProperty("WarpStrength");
            WarpStrength2 = serializedObject.FindProperty("WarpStrength2");
            WarpOctaves = serializedObject.FindProperty("WarpOctaves");

            // Sinusoidal
            StripeDir = serializedObject.FindProperty("StripeDir");
            StripeFrequency = serializedObject.FindProperty("StripeFrequency");
            StripeNoiseMix = serializedObject.FindProperty("StripeNoiseMix");

            // Aniso
            AnisoAngleDeg = serializedObject.FindProperty("AnisoAngleDeg");
            AnisoFrequency = serializedObject.FindProperty("AnisoFrequency");
            AnisoOctaves = serializedObject.FindProperty("AnisoOctaves");

            // Curl
            CurlEpsilon = serializedObject.FindProperty("CurlEpsilon");

            // Worley F2-F1
            WorleyEdgesInvert = serializedObject.FindProperty("WorleyEdgesInvert");

            // Checker
            CheckerCellSize = serializedObject.FindProperty("CheckerCellSize");
            CheckerOnValue = serializedObject.FindProperty("CheckerOnValue");
            CheckerOffValue = serializedObject.FindProperty("CheckerOffValue");

            // Natural Placement
            NP_HabitatFreq = serializedObject.FindProperty("NP_HabitatFreq");
            NP_Patchiness = serializedObject.FindProperty("NP_Patchiness");
            NP_EdgeBias = serializedObject.FindProperty("NP_EdgeBias");
            NP_WarpStrength = serializedObject.FindProperty("NP_WarpStrength");
            NP_Gamma = serializedObject.FindProperty("NP_Gamma");
            NP_MicroVar = serializedObject.FindProperty("NP_MicroVar");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // --- Core (always visible) ---
            EditorGUILayout.LabelField("Core", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(NoiseFunction);
            EditorGUILayout.PropertyField(NoiseScale);
            EditorGUILayout.PropertyField(NoiseOffset);

            // Thresholds as a min/max slider with fields
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(new GUIContent("Thresholds (Bottom–Top)"));
                float min = NoiseThresholdBottom.floatValue;
                float max = NoiseThresholdTop.floatValue;
                EditorGUILayout.MinMaxSlider(ref min, ref max, 0f, 1f);
                NoiseThresholdBottom.floatValue = Mathf.Clamp01(min);
                NoiseThresholdTop.floatValue = Mathf.Clamp01(max);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                NoiseThresholdBottom.floatValue = EditorGUILayout.FloatField("Bottom", NoiseThresholdBottom.floatValue);
                NoiseThresholdTop.floatValue = EditorGUILayout.FloatField("Top", NoiseThresholdTop.floatValue);
            }

            EditorGUILayout.PropertyField(Seed);

            EditorGUILayout.Space(6);
            DrawSeparator();

            // --- Conditional blocks by function ---
            var fn = (NoiseFunctionTypeCode)NoiseFunction.enumValueIndex;

            switch (fn)
            {
                case NoiseFunctionTypeCode.Perlin:
                case NoiseFunctionTypeCode.Value:
                case NoiseFunctionTypeCode.White:
                    // No special params beyond Core (Perlin/Value/White share core scale/offset/seed).
                    EditorGUILayout.HelpBox("No extra parameters for this noise type.", MessageType.None);
                    break;

                case NoiseFunctionTypeCode.FBM:
                case NoiseFunctionTypeCode.Simplex:
                    EditorGUILayout.LabelField("FBM / Simplex Options", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(NoiseOctaves);
                    EditorGUILayout.PropertyField(NoisePersistence);
                    EditorGUILayout.PropertyField(NoiseLacunarity);
                    break;

                case NoiseFunctionTypeCode.RidgedFBM:
                    EditorGUILayout.LabelField("Ridged FBM Options", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(NoiseOctaves);
                    EditorGUILayout.PropertyField(NoisePersistence);
                    EditorGUILayout.PropertyField(NoiseLacunarity);
                    EditorGUILayout.PropertyField(RidgeSharpness);
                    break;

                case NoiseFunctionTypeCode.TurbulenceFBM:
                    EditorGUILayout.LabelField("Turbulence FBM Options", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(NoiseOctaves);
                    EditorGUILayout.PropertyField(NoisePersistence);
                    EditorGUILayout.PropertyField(NoiseLacunarity);
                    break;

                case NoiseFunctionTypeCode.DomainWarpedSimplex:
                    EditorGUILayout.LabelField("Domain Warp", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(WarpStrength);
                    EditorGUILayout.PropertyField(WarpStrength2);
                    EditorGUILayout.PropertyField(WarpOctaves);
                    break;

                case NoiseFunctionTypeCode.Worley:
                    EditorGUILayout.LabelField("Worley", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(WorleyMetric);
                    EditorGUILayout.PropertyField(WorleyJitter);
                    EditorGUILayout.PropertyField(WorleyInvert);
                    break;

                case NoiseFunctionTypeCode.WorleyF2MinusF1:
                    EditorGUILayout.LabelField("Worley F2 - F1", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(WorleyMetric);
                    EditorGUILayout.PropertyField(WorleyJitter);
                    EditorGUILayout.PropertyField(WorleyEdgesInvert);
                    break;

                case NoiseFunctionTypeCode.Sinusoidal:
                    EditorGUILayout.LabelField("Sinusoidal Pattern", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(StripeDir);
                    EditorGUILayout.PropertyField(StripeFrequency);
                    EditorGUILayout.PropertyField(StripeNoiseMix);
                    break;

                case NoiseFunctionTypeCode.CurlMagnitude:
                    EditorGUILayout.LabelField("Curl Noise", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(CurlEpsilon);
                    break;

                case NoiseFunctionTypeCode.AnisoFBM:
                    EditorGUILayout.LabelField("Anisotropic FBM", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(AnisoAngleDeg);
                    EditorGUILayout.PropertyField(AnisoFrequency);
                    EditorGUILayout.PropertyField(AnisoOctaves);
                    break;

                case NoiseFunctionTypeCode.NaturalPlacement:
                    EditorGUILayout.LabelField("Natural Placement", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(NP_HabitatFreq);
                    EditorGUILayout.PropertyField(NP_Patchiness);
                    EditorGUILayout.PropertyField(NP_EdgeBias);
                    EditorGUILayout.PropertyField(NP_WarpStrength);
                    EditorGUILayout.PropertyField(NP_Gamma);
                    EditorGUILayout.PropertyField(NP_MicroVar);

                    EditorGUILayout.Space(4);
                    EditorGUILayout.HelpBox(
                        "Uses Worley F2-F1 internally for edge biasing and Simplex for warp/micro-variation.",
                        MessageType.Info);
                    break;
            }

            serializedObject.ApplyModifiedProperties();
        }

        static void DrawSeparator()
        {
            var rect = EditorGUILayout.GetControlRect(false, 1);
            rect.height = 1;
            EditorGUI.DrawRect(rect, new Color(0, 0, 0, 0.2f));
        }
    }
}
#endif