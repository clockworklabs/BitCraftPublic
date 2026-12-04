using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Assertions;

namespace BitCraft.StaticData
{
    public class InteriorInstance : StaticDataScriptableObject<InteriorInstanceDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        [InlineButton(nameof(OpenInteriorToolScene), SdfIconType.Pencil, "Edit Footprint")]
        public string instanceName;

        [StaticDataFilterable, Required]
        public InteriorShape shape;

        [StaticDataFilterable]
        public InteriorEnvironment environment;

        [StaticDataFilterable]
        public Biome biome;

        [StaticDataFilterable]
        public int tier;

        [StaticDataFilterable]
        public bool rentable;

        [StaticDataFilterable]
        public bool generateWallsMesh;

        [StaticDataFilterable]
        public bool generateFloorMesh;

        [StaticDataFilterable]
        public bool defaultLighting;

        [StaticDataFilterable]
        public string interiorModel;

        [StaticDataFilterable]
        public string wallMaterial;

        [StaticDataFilterable]
        public string floorMaterial;

        [MinMaxSlider(0f, 1f)]
        public Vector2 zoom;
        [MinMaxSlider(0f, 89f)]
        public Vector2 cameraAngle;

        public override string DisplayName => instanceName;

        protected override InteriorInstanceDesc ToSats()
        {
            return new InteriorInstanceDesc
            {
                Id = id,
                InteriorShapeId = shape.id,
                Tier = tier,
                Biome = biome == null ? (byte)Spacetime.Biome.Dev : (byte)biome.biomeType,
                Rentable = rentable,
                GenerateWallsMesh = generateWallsMesh,
                GenerateFloorMesh = generateFloorMesh,
                DefaultLighting = defaultLighting,
                InteriorModel = interiorModel,
                WallMaterial = wallMaterial,
                FloorMaterial = floorMaterial,
                MinZoom = zoom.x,
                MaxZoom = zoom.y,
                MinAngle = cameraAngle.x,
                MaxAngle = cameraAngle.y,
                IntertiorEnvironmentId = environment?.id,
            };
        }

        public override Action<List<InteriorInstanceDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorInstanceDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_instance_desc";
        }

        private void OpenInteriorToolScene()
        {
#if UNITY_EDITOR
            Debug.Log($"OpenInteriorToolScene for {this.DisplayName} : {this.id}");

            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.InteriorInstance, this.id);

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Assets/_Project/Tools/HexGridUtil/Scenes/InteriorTool.unity");
            }
            else
            {
                StaticDataHelper.RequestRunScene("Assets/_Project/Tools/HexGridUtil/Scenes/InteriorTool.unity");
            }
#endif
        }

        public override object GetPrimaryKey(InteriorInstanceDesc sat)
        {
            return sat.Id;
        }

    }
}