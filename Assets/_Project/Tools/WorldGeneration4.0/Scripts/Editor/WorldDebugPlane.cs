using System.Collections.Generic;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldDebugPlane
    {
        private GameObject GameObject { get; }
        private Material Material { get; }
        private int BaseMapId { get; }

        private WorldDefinition WorldDefinition { get; }
        private WorldPreview WorldPreview { get; }

        private Vector2Int Size { get; set; }

        public WorldDebugPlane(WorldDefinition worldDefinition, int step, Shader landshapeShader)
        {
            WorldDefinition = worldDefinition;

            WorldPreview = new WorldPreview(worldDefinition, step);
            WorldPreview.OnNewTexture += AssignTexture;

            Material = new Material(landshapeShader);

            BaseMapId = landshapeShader.GetPropertyNameId(landshapeShader.FindPropertyIndex("_BaseMap"));

            GameObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
            GameObject.transform.localEulerAngles = new Vector3(0, 180, 0);
            GameObject.hideFlags = HideFlags.DontSave;

            var renderer = GameObject.GetComponent<MeshRenderer>();
            renderer.material = Material;

            AssignTexture(WorldPreview.Texture);
        }

        public void Destroy()
        {
            WorldPreview.OnNewTexture -= AssignTexture;
            WorldPreview.Destroy();
            Object.DestroyImmediate(Material);
            Object.DestroyImmediate(GameObject);
        }

        private void AssignTexture(Texture2D texture)
        {
            Material.SetTexture(BaseMapId, texture);
        }

        private void SetSize(Vector2Int size)
        {
            if (Size == size)
            {
                return;
            }

            var worldSize = WorldDefinition.GetWorldSize(size);

            GameObject.transform.localPosition = worldSize.sX0Y() * 0.5f;
            GameObject.transform.localScale = worldSize.sX0Y() / 10;

            Size = size;
        }

        public void SetStep(int step)
        {
            WorldPreview.SetStep(step);
        }

        public void Update(WorldPreview.PlotType plotType, bool showSpawn, bool debugStep, bool showBiomes,
            bool colorize, float waterAlpha, int extra, bool fullUpdate)
        {
            SetSize(WorldDefinition.Size);

            WorldPreview.Update(plotType, showSpawn, debugStep, showBiomes, colorize, waterAlpha, extra, fullUpdate);
            RepaintSceneView();
        }

        public void UpdateChunks(WorldPreview.PlotType plotType, bool showSpawn, bool debugStep, bool showBiomes, bool colorize, float waterAlpha, int extra, HashSet<int> changedChunkIndices)
        {
            SetSize(WorldDefinition.Size);

            WorldPreview.UpdateChunks(plotType, showSpawn, debugStep, showBiomes, colorize, waterAlpha, extra, changedChunkIndices);
            RepaintSceneView();
        }

        private static void RepaintSceneView() => SceneView.RepaintAll();
    }
}