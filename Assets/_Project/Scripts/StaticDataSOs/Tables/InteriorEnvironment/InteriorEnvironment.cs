using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Rendering;

namespace BitCraft.StaticData
{
    public class InteriorEnvironment : StaticDataScriptableObject<InteriorEnvironmentDesc>
    {
        [Serializable]
        public class EnvironmentLightingSkyboxStruct
        {
            [MinMaxSlider(0f, 8f)]
            public float IntensityMultiplier = 0.6f;
        }

        [Serializable]
        public class EnvironmentLightingGradientStruct
        {
            [ColorUsage(false, true)]
            public Color SkyColor = new Color32(107, 122, 153, 255);
            [ColorUsage(false, true)]
            public Color EquatorColor = new Color32(29, 32, 34, 255);
            [ColorUsage(false, true)]
            public Color GroundColor = new Color32(12, 11, 9, 255);
        }

        [Serializable]
        public class EnvironmentLightingColorStruct
        {
            [ColorUsage(false, true)]
            public Color AmbientColor = new Color32(107, 122, 153, 255);
        }



        [StaticDataFilterable, RenameAssetField]
        public string environmentName;

        [StaticDataFilterable]
        public string SkyboxMaterial;
        public Color RealtimeShadowColor = new Color32(107, 122, 160, 255);

        public AmbientMode EnvironmentLightingSource = AmbientMode.Flat;
        public EnvironmentLightingSkyboxStruct EnvironmentLightingSkybox = new EnvironmentLightingSkyboxStruct();
        public EnvironmentLightingGradientStruct EnvironmentLightingGradient = new EnvironmentLightingGradientStruct();
        public EnvironmentLightingColorStruct EnvironmentLightingColor = new EnvironmentLightingColorStruct();


        public bool FogEnable = true;
        public Color FogColor = new Color32(177, 235, 251, 255);
        public FogMode FogMode = FogMode.ExponentialSquared;
        public float FogDensity = 0.0025f;
        public float FogStartDistance = 0f;
        public float FogEndDistance = 300f;

        public override string DisplayName => environmentName;

        protected override InteriorEnvironmentDesc ToSats()
        {
            return new InteriorEnvironmentDesc
            {
                Id = id,
                Name = environmentName,

                SkyboxMaterial = SkyboxMaterial,
                RealtimeShadowColor = RealtimeShadowColor.ToUintARGB(),

                LightingSource = (byte)EnvironmentLightingSource,
                LightingSkyboxIntensity = EnvironmentLightingSkybox.IntensityMultiplier,
                LightingGradientSkyColor = EnvironmentLightingGradient.SkyColor.ToUintARGB(),
                LightingGradientEquatorColor = EnvironmentLightingGradient.EquatorColor.ToUintARGB(),
                LightingGradientGroundColor = EnvironmentLightingGradient.GroundColor.ToUintARGB(),
                LightingColorAmbientColor = EnvironmentLightingColor.AmbientColor.ToUintARGB(),

                FogEnable = FogEnable,
                FogColor = FogColor.ToUintARGB(),
                FogMode = (byte)FogMode,
                FogDensity = FogDensity,
                FogStartDistance = FogStartDistance,
                FogEndDistance = FogEndDistance,
            };
        }

        public override Action<List<InteriorEnvironmentDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorEnvironmentDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_environment_desc";
        }

        public override object GetPrimaryKey(InteriorEnvironmentDesc sat)
        {
            return sat.Id;
        }

    }
}