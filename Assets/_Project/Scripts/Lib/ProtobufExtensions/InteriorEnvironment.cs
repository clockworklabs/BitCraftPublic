using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BitCraft.Spacetime
{
    public partial class InteriorEnvironmentDesc
    {
        public static InteriorEnvironmentDesc Get(int id)
        {
            return SpacetimeService.conn.Db.InteriorEnvironmentDesc.Id.Find(id);
        }



        public struct EnvironmentLightingSkyboxStruct
        {
            public float IntensityMultiplier;
        }

        public struct EnvironmentLightingGradientStruct
        {
            public Color SkyColor;
            public Color EquatorColor;
            public Color GroundColor;
        }

        public struct EnvironmentLightingColorStruct
        {
            public Color AmbientColor;
        }

        private static bool DefaultsSaved;
        private static Material DefaultSkyboxMaterial;
        private static Color DefaultRealtimeShadowColor;

        private static AmbientMode DefaultEnvironmentLightingSource;
        private static EnvironmentLightingSkyboxStruct DefaultEnvironmentLightingSkybox;
        private static EnvironmentLightingGradientStruct DefaultEnvironmentLightingGradient;
        private static EnvironmentLightingColorStruct DefaultEnvironmentLightingColor;

        private static bool DefaultFogEnable;
        private static Color DefaultFogColor;
        private static FogMode DefaultFogMode;
        private static float DefaultFogDensity;



        public static void SaveDefaults()
        {
            if (DefaultsSaved) { return; }

            DefaultsSaved = true;

            DefaultSkyboxMaterial = RenderSettings.skybox;
            DefaultRealtimeShadowColor = RenderSettings.subtractiveShadowColor;

            DefaultEnvironmentLightingSource = RenderSettings.ambientMode;
            DefaultEnvironmentLightingSkybox.IntensityMultiplier = RenderSettings.ambientIntensity;
            DefaultEnvironmentLightingGradient.SkyColor = RenderSettings.ambientSkyColor;
            DefaultEnvironmentLightingGradient.EquatorColor = RenderSettings.ambientEquatorColor;
            DefaultEnvironmentLightingGradient.GroundColor = RenderSettings.ambientGroundColor;
            DefaultEnvironmentLightingColor.AmbientColor = RenderSettings.ambientLight;

            DefaultFogEnable = RenderSettings.fog;
            DefaultFogColor = RenderSettings.fogColor;
            DefaultFogMode = RenderSettings.fogMode;
            DefaultFogDensity = RenderSettings.fogDensity;
        }

        public static void RestoreDefaults()
        {
            if (!DefaultsSaved) { return; }

            RenderSettings.skybox = DefaultSkyboxMaterial;
            RenderSettings.subtractiveShadowColor = DefaultRealtimeShadowColor;

            RenderSettings.ambientMode = DefaultEnvironmentLightingSource;
            RenderSettings.ambientIntensity = DefaultEnvironmentLightingSkybox.IntensityMultiplier;
            RenderSettings.ambientSkyColor = DefaultEnvironmentLightingGradient.SkyColor;
            RenderSettings.ambientEquatorColor = DefaultEnvironmentLightingGradient.EquatorColor;
            RenderSettings.ambientGroundColor = DefaultEnvironmentLightingGradient.GroundColor;
            RenderSettings.ambientLight = DefaultEnvironmentLightingColor.AmbientColor;

            RenderSettings.fog = DefaultFogEnable;
            RenderSettings.fogColor = DefaultFogColor;
            RenderSettings.fogMode = DefaultFogMode;
            RenderSettings.fogDensity = DefaultFogDensity;
        }
    }
}