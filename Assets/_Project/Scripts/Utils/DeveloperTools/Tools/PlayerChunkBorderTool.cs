using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.DeveloperTools
{
    //Player-facing version of DevChunkBorderTool
    public class PlayerChunkBorderTool : IDeveloperTool
    {
        public bool IsEnabled { get; private set; }
        string IDeveloperTool.Name => nameof(PlayerChunkBorderTool);
        KeyCode IDeveloperTool.Hotkey => KeyCode.F2;

        private readonly Material _mapMaterial;
        private Mesh _mapMesh;
        private GameObject _mapGameObject;

        public PlayerChunkBorderTool(Material material)
        {
            _mapMaterial = material;
        }

        void IDeveloperTool.OnToggle()
        {
            IsEnabled = !IsEnabled;
            if (IsEnabled)
            {
                OnEnableMapOverlay();
            }
            else
            {
                OnDisable();
            }
        }

        public void DoGUI() { }
        public void DoUpdate() { }

        void OnEnableMapOverlay()
        {
            if (_mapGameObject == null)
            {
                GenerateChunkBorderMeshes();
                var go = _mapGameObject = new GameObject("ChunkBorder");
                go.transform.localPosition = new Vector3(0, 50, 0);
                go.layer = LayerMask.NameToLayer("Map");
                go.AddComponent<MeshFilter>().sharedMesh = _mapMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = _mapMaterial;
            }

            _mapGameObject.transform.position = FloatingOriginManager.Offset.Data + Vector3.up * 50f;
            _mapGameObject.SetActive(true);
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        void OnDisable()
        {
            _mapGameObject.SetActive(false);
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
        }

        private void GenerateChunkBorderMeshes()
        {
            const float LINE_WIDTH = 0; //Verts will be offset by shader based on zoom level and normals
            const float LINE_WIDTH_2 = LINE_WIDTH / 2;

            var worldWidth = WorldRegionState.Region?.WorldWidthChunks ?? TerrainChunkState.MaxNumChunkWidth;
            var worldHeight = WorldRegionState.Region?.WorldHeightChunks ?? TerrainChunkState.MaxNumChunkHeight;

            List<Vector3> vec = new List<Vector3>(2048);
            List<Vector3> normals = new List<Vector3>(2048); //Used for offsetting verts in shader
            List<int> ind = new List<int>(2048);
            float cw = TerrainChunkState.Width * HexMetrics.TerrainInnerRadius * 2f;
            float ch = TerrainChunkState.Height * HexMetrics.TerrainOuterRadius * 1.5f;
            float worldW = cw * worldWidth;
            float worldH = ch * worldHeight;

            const float OFFSET_X = -HexMetrics.TerrainInnerRadius / 2f;
            const float OFFSET_Y = -HexMetrics.TerrainOuterRadius * 0.75f;

            //Vertical lines
            for (int chunkx = 0; chunkx <= worldWidth; chunkx++)
            {
                float x1 = cw * chunkx - LINE_WIDTH_2 + OFFSET_X;
                float x2 = cw * chunkx + LINE_WIDTH_2 + OFFSET_X;
                float y1 = OFFSET_Y;
                float y2 = worldH + OFFSET_Y;
                int cind = vec.Count;

                vec.Add(new Vector3(x1, 0, y2));
                vec.Add(new Vector3(x2, 0, y2));
                vec.Add(new Vector3(x1, 0, y1));
                vec.Add(new Vector3(x2, 0, y1));
                normals.Add(Vector3.left);
                normals.Add(Vector3.right);
                normals.Add(Vector3.left);
                normals.Add(Vector3.right);

                //Indices
                //0-1-2
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 2);
                //2-1-3
                ind.Add(cind + 2);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
            }

            //Horizontal lines
            for (int chunky = 0; chunky <= worldHeight; chunky++)
            {
                float x1 = OFFSET_X;
                float x2 = worldW + OFFSET_X;
                float y1 = ch * chunky - LINE_WIDTH_2 + OFFSET_Y;
                float y2 = ch * chunky + LINE_WIDTH_2 + OFFSET_Y;
                int cind = vec.Count;

                vec.Add(new Vector3(x1, 0, y2));
                vec.Add(new Vector3(x2, 0, y2));
                vec.Add(new Vector3(x1, 0, y1));
                vec.Add(new Vector3(x2, 0, y1));
                normals.Add(Vector3.forward);
                normals.Add(Vector3.forward);
                normals.Add(Vector3.back);
                normals.Add(Vector3.back);

                //Indices
                //0-1-2
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 2);
                //2-1-3
                ind.Add(cind + 2);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
            }

            var mesh = new Mesh();
            mesh.SetVertices(vec);
            mesh.SetNormals(normals);
            mesh.SetIndices(ind, MeshTopology.Triangles, 0, true);
            //Does this actually do anything?
            mesh.Optimize();
            mesh.OptimizeReorderVertexBuffer();
            mesh.OptimizeIndexBuffers();
            _mapMesh = mesh;
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            _mapGameObject.transform.position += offsetDelta;
        }
    }
}