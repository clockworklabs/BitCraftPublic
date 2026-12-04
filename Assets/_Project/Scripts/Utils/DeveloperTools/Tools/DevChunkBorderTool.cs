using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.DeveloperTools
{
    public class DevChunkBorderTool : IDeveloperTool
    {
        enum StateEnum
        {
            Disabled,
            Map,
            MapAndInWorld,

            COUNT
        }

        public bool IsEnabled => CurState != StateEnum.Disabled;
        string IDeveloperTool.Name => nameof(DevChunkBorderTool);
        KeyCode IDeveloperTool.Hotkey => KeyCode.F3;
        bool IDeveloperTool.MustEnableInSettings => true;
        StateEnum CurState;

        private readonly Material _mapMaterial;
        private readonly Material _mapRegionMaterial;
        private List<Mesh> _mapMeshes;
        private GameObject _mapGameObject;
        private Mesh _worldMesh;
        private GameObject _worldGameObject;
        private List<uint> _worldObjects = new List<uint>();

        public DevChunkBorderTool(Material chunkMaterial, Material regionMaterial)
        {
            _mapMaterial = chunkMaterial;
            _mapRegionMaterial = regionMaterial;
        }

        void IDeveloperTool.OnToggle()
        {
            CurState = (StateEnum)(((int)CurState + 1) % (int)StateEnum.COUNT);
            switch (CurState)
            {
                case StateEnum.Disabled:
                    OnDisable();
                    break;

                case StateEnum.Map:
                    OnEnableMapOverlay();
                    break;

                case StateEnum.MapAndInWorld:
                    OnEnableWorldObjects();
                    break;

                default:
                    throw new System.NotImplementedException(CurState.ToString());
            }
        }

        public void DoGUI() { }
        public void DoUpdate() { }

        void OnEnableMapOverlay()
        {
            if (_mapGameObject == null)
            {
                GenerateChunkBorderMeshes();
                _mapGameObject = new GameObject("ChunkBorders");
                for (int i = 0; i < _mapMeshes.Count; i++)
                {
                    var go = new GameObject("ChunkBorder" + i);
                    go.transform.localPosition = new Vector3(0, 50, 0);
                    go.transform.parent = _mapGameObject.transform;
                    go.layer = LayerMask.NameToLayer("Map");
                    go.AddComponent<MeshFilter>().sharedMesh = _mapMeshes[i];
                    go.AddComponent<MeshRenderer>().sharedMaterial = _mapMaterial;
                }

                var go2 = new GameObject("RegionBorder");
                go2.transform.localPosition = new Vector3(0, 51, 0);
                go2.transform.parent = _mapGameObject.transform;
                go2.layer = LayerMask.NameToLayer("Map");
                go2.AddComponent<MeshFilter>().sharedMesh = GenerateRegionBorderMesh();
                go2.AddComponent<MeshRenderer>().sharedMaterial = _mapRegionMaterial;
            }

            _mapGameObject.transform.position = FloatingOriginManager.Offset.Data + Vector3.up * 50f;
            _mapGameObject.SetActive(true);
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        void OnEnableWorldObjects()
        {
            if (_worldGameObject == null)
            {
                var mat = Resources.Load<DebugConfigScriptableObject>("Tools/DebugConfig").ChunkBorderMaterial;

                GenerateWorldObject();
                var go = _worldGameObject = new GameObject("WorldChunkBorder");
                go.transform.parent = _worldGameObject.transform;
                go.AddComponent<MeshFilter>().sharedMesh = _worldMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }

            _worldGameObject.transform.localPosition = Player.Local.LocalFloatCoordinates.ChunkCoordinates.CenterLargeTile().ToCenterPosition();
            _worldGameObject.SetActive(true);
            Player.Local.OnPlayerLargeTileChanged += Player_OnPlayerLargeTileChanged;
        }

        void OnDisable()
        {
            _mapGameObject.SetActive(false);
            _worldGameObject.SetActive(false);
            Player.Local.OnPlayerLargeTileChanged -= Player_OnPlayerLargeTileChanged;
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
        }

        private void Player_OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            if (prevTile.ChunkCoordinates != newTile.ChunkCoordinates)
            {
                _worldGameObject.transform.localPosition = newTile.ChunkCoordinates.CenterLargeTile().ToCenterPosition();
            }
        }

        private void GenerateChunkBorderMeshes()
        {
            const float LINE_WIDTH = 6;
            const float LINE_WIDTH_2 = LINE_WIDTH / 2;

            var worldWidth = WorldRegionState.Region?.WorldWidthChunks ?? TerrainChunkState.MaxNumChunkWidth;
            var worldHeight = WorldRegionState.Region?.WorldHeightChunks ?? TerrainChunkState.MaxNumChunkHeight;

            _mapMeshes = new List<Mesh>();
            List<Vector3> vec = new List<Vector3>(ushort.MaxValue);
            List<int> ind = new List<int>(ushort.MaxValue * 2);
            float cw = TerrainChunkState.Width * HexMetrics.TerrainInnerRadius * 2f;
            float ch = TerrainChunkState.Height * HexMetrics.TerrainOuterRadius * 1.5f;
            for (int chunkx = 0; chunkx < worldWidth; chunkx++)
            {
                for (int chunky = 0; chunky < worldHeight; chunky++)
                {
                    if (vec.Count + TerrainChunkState.Width * 6 + TerrainChunkState.Height * 8 >= ushort.MaxValue) //Unity only supports 65k verts in meshes o_O
                    {
                        var mesh = new Mesh();
                        mesh.SetVertices(vec);
                        mesh.SetIndices(ind, MeshTopology.Triangles, 0, true);
                        _mapMeshes.Add(mesh);
                        vec.Clear();
                        ind.Clear();
                    }

                    float chunkXOff = chunkx * cw;
                    float ChunkYOff = chunky * ch;
                    //Only generate 2 borders for each chunk to avoid generating same border twice
                    #region Bottom
                    for (int cx = 0; cx < TerrainChunkState.Width; cx++)
                    {
                        // Bottom boundary of the chunk. Each cell has 3 points (6 verts)
                        // NOTE: Verts 0, 3 and 4 are NOT ALIGNED, i.e. y11 != y22
                        // vertIndex (x, y)
                        //
                        // 1 (x1, y12) +    3 (x2, y22)    + 5 (x3, y12)
                        //             + \       |       / +
                        //             +   \    \|/    /   +
                        //             +     \   *   /     +
                        //             +       \   /       +
                        // 0 (x1, y11) +---------+---------+ 4 (x3, y11)
                        //               \       +       /
                        //                 \     +     /
                        //                   \   +   /
                        //                     \ + /
                        //                       + 2 (x2, y21)

                        float x1 = HexMetrics.TerrainInnerRadius * 2f * cx - HexMetrics.TerrainInnerRadius;
                        float x2 = HexMetrics.TerrainInnerRadius * 2f * cx;
                        float x3 = HexMetrics.TerrainInnerRadius * 2f * cx + HexMetrics.TerrainInnerRadius;
                        float y11 = -HexMetrics.TerrainOuterRadius / 2 - LINE_WIDTH_2;
                        float y12 = -HexMetrics.TerrainOuterRadius / 2 + LINE_WIDTH_2;
                        float y21 = -HexMetrics.TerrainOuterRadius - LINE_WIDTH_2;
                        float y22 = -HexMetrics.TerrainOuterRadius + LINE_WIDTH_2;
                        int cind = vec.Count;

                        //Verts. Some of them will be duplicated, but mesh optimization should take care of those
                        vec.Add(new Vector3(chunkXOff + x1, 0, ChunkYOff + y11));
                        vec.Add(new Vector3(chunkXOff + x1, 0, ChunkYOff + y12));
                        vec.Add(new Vector3(chunkXOff + x2, 0, ChunkYOff + y21));
                        vec.Add(new Vector3(chunkXOff + x2, 0, ChunkYOff + y22));
                        vec.Add(new Vector3(chunkXOff + x3, 0, ChunkYOff + y11));
                        vec.Add(new Vector3(chunkXOff + x3, 0, ChunkYOff + y12));

                        //Indices
                        //0-1-3
                        ind.Add(cind + 0);
                        ind.Add(cind + 1);
                        ind.Add(cind + 3);
                        //0-3-2
                        ind.Add(cind + 0);
                        ind.Add(cind + 3);
                        ind.Add(cind + 2);
                        //3-5-4
                        ind.Add(cind + 3);
                        ind.Add(cind + 5);
                        ind.Add(cind + 4);
                        //3-4-2
                        ind.Add(cind + 3);
                        ind.Add(cind + 4);
                        ind.Add(cind + 2);
                    }
                    #endregion

                    #region Left
                    for (int cy = 0; cy < TerrainChunkState.Height; cy += 2)
                    {
                        // Left boundary of the chunk. Cells are processed in pairs and have 5 points (10 verts)
                        // NOTE: Verts 0, 2, 5, 6 and 8 are NOT ALIGNED, i.e. x21 != x12
                        // vertIndex (x, y)
                        //
                        //
                        //           0 (x21, y5) +---------+ 1 (x22, y5)
                        //                       |        /|
                        //                       |      /  |
                        //                       |    /    |
                        //                       |  /      |
                        //                       |/        |
                        //           2 (x21, y4) +---------+ 3 (x22, y4)
                        //                      /|        /
                        //                    /  |      /
                        //                  /    |    /
                        //                /      |  /
                        //              /        |/
                        // 4 (x11, y3) +---------+ 5 (x12, y3)
                        //             |        /|
                        //             |      /  |
                        //             |    /    |
                        //             |  /      |
                        //             |/        |
                        // 6 (x11, y2) +---------+ 7 (x12, y2)
                        //              \        |\
                        //                \      |  \
                        //                  \    |    \
                        //                    \  |      \
                        //                      \|        \
                        //           8 (x21, y1) +---------+ 9 (x22, y1)

                        float x11 = -HexMetrics.TerrainInnerRadius - LINE_WIDTH_2;
                        float x12 = -HexMetrics.TerrainInnerRadius + LINE_WIDTH_2;
                        float x21 = -LINE_WIDTH_2;
                        float x22 = LINE_WIDTH_2;
                        float y1 = HexMetrics.TerrainOuterRadius * 1.5f * cy - HexMetrics.TerrainOuterRadius;
                        float y2 = HexMetrics.TerrainOuterRadius * 1.5f * cy - HexMetrics.TerrainOuterRadius / 2;
                        float y3 = HexMetrics.TerrainOuterRadius * 1.5f * cy + HexMetrics.TerrainOuterRadius / 2;
                        float y4 = HexMetrics.TerrainOuterRadius * 1.5f * cy + HexMetrics.TerrainOuterRadius;
                        float y5 = HexMetrics.TerrainOuterRadius * 1.5f * cy + HexMetrics.TerrainOuterRadius + HexMetrics.TerrainOuterRadius;
                        int cind = vec.Count;

                        //Verts. Some of them will be duplicated, but mesh optimization should take care of those
                        vec.Add(new Vector3(chunkXOff + x21, 0, ChunkYOff + y5));
                        vec.Add(new Vector3(chunkXOff + x22, 0, ChunkYOff + y5));
                        vec.Add(new Vector3(chunkXOff + x21, 0, ChunkYOff + y4));
                        vec.Add(new Vector3(chunkXOff + x22, 0, ChunkYOff + y4));
                        vec.Add(new Vector3(chunkXOff + x11, 0, ChunkYOff + y3));
                        vec.Add(new Vector3(chunkXOff + x12, 0, ChunkYOff + y3));
                        vec.Add(new Vector3(chunkXOff + x11, 0, ChunkYOff + y2));
                        vec.Add(new Vector3(chunkXOff + x12, 0, ChunkYOff + y2));
                        vec.Add(new Vector3(chunkXOff + x21, 0, ChunkYOff + y1));
                        vec.Add(new Vector3(chunkXOff + x22, 0, ChunkYOff + y1));

                        //Indices
                        //0-1-2
                        ind.Add(cind + 0);
                        ind.Add(cind + 1);
                        ind.Add(cind + 2);
                        //2-1-3
                        ind.Add(cind + 2);
                        ind.Add(cind + 1);
                        ind.Add(cind + 3);
                        //2-3-5
                        ind.Add(cind + 2);
                        ind.Add(cind + 3);
                        ind.Add(cind + 5);
                        //2-5-4
                        ind.Add(cind + 2);
                        ind.Add(cind + 5);
                        ind.Add(cind + 4);
                        //4-5-6
                        ind.Add(cind + 4);
                        ind.Add(cind + 5);
                        ind.Add(cind + 6);
                        //6-5-7
                        ind.Add(cind + 6);
                        ind.Add(cind + 5);
                        ind.Add(cind + 7);
                        //6-7-8
                        ind.Add(cind + 6);
                        ind.Add(cind + 7);
                        ind.Add(cind + 8);
                        //7-9-8
                        ind.Add(cind + 7);
                        ind.Add(cind + 9);
                        ind.Add(cind + 8);
                    }
                    #endregion
                }
            }

            if (vec.Count != 0)
            {
                var mesh = new Mesh();
                mesh.SetVertices(vec);
                mesh.SetIndices(ind, MeshTopology.Triangles, 0, true);
                _mapMeshes.Add(mesh);
            }

            foreach (var mesh in _mapMeshes)
            {
                //Does this actually do anything?
                mesh.Optimize();
                mesh.OptimizeReorderVertexBuffer();
                mesh.OptimizeIndexBuffers();
            }
        }

        private Mesh GenerateRegionBorderMesh()
        {
            const float LINE_WIDTH = 16;
            const float LINE_WIDTH_2 = LINE_WIDTH / 2;

            var region = WorldRegionState.Region;
            if (region == null)
            {
                return null;
            }
            var worldWidth = region.WorldWidthChunks;
            var worldHeight = region.WorldHeightChunks;

            _mapMeshes = new List<Mesh>();
            List<Vector3> vec = new List<Vector3>(ushort.MaxValue);
            List<int> ind = new List<int>(ushort.MaxValue * 2);
            float cw = TerrainChunkState.Width * HexMetrics.TerrainInnerRadius * 2f;
            float ch = TerrainChunkState.Height * HexMetrics.TerrainOuterRadius * 1.5f;
            //Horizontal
            for (int z = 1; z < region.RegionCountSqrt; z++)
            {
                float x1 = 0;
                float x2 = cw * region.WorldWidthChunks;
                float y1 = z * region.RegionHeightChunks * ch - HexMetrics.TerrainOuterRadius * 3 / 4 - LINE_WIDTH_2;
                float y2 = y1 + LINE_WIDTH;
                int cind = vec.Count;

                vec.Add(new Vector3(x1, 0, y1));
                vec.Add(new Vector3(x1, 0, y2));
                vec.Add(new Vector3(x2, 0, y1));
                vec.Add(new Vector3(x2, 0, y2));

                //Indices
                //0-1-3
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
                //0-3-2
                ind.Add(cind + 0);
                ind.Add(cind + 3);
                ind.Add(cind + 2);
            }

            //Vertical
            for (int x = 1; x < region.RegionCountSqrt; x++)
            {
                float x1 = x * region.RegionHeightChunks * cw - HexMetrics.TerrainInnerRadius / 2 - LINE_WIDTH_2;
                float x2 = x1 + LINE_WIDTH;
                float y1 = 0;
                float y2 = ch * region.WorldHeightChunks;
                int cind = vec.Count;

                vec.Add(new Vector3(x1, 0, y2));
                vec.Add(new Vector3(x2, 0, y2));
                vec.Add(new Vector3(x1, 0, y1));
                vec.Add(new Vector3(x2, 0, y1));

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
            mesh.SetIndices(ind, MeshTopology.Triangles, 0, true);
            mesh.Optimize();
            mesh.OptimizeReorderVertexBuffer();
            mesh.OptimizeIndexBuffers();
            return mesh;
        }

        private void GenerateWorldObject()
        {
            const float TOP_ELEVATION = 5000;
            const float BOTTOM_ELEVATION = 0;

            List<Vector3> vec = new List<Vector3>(ushort.MaxValue);
            List<int> ind = new List<int>(ushort.MaxValue * 2);
            float cw = (TerrainChunkState.Width) * HexMetrics.TerrainInnerRadius * 2f;
            float ch = (TerrainChunkState.Height - 1) * HexMetrics.TerrainOuterRadius * 1.5f;
            var meshOffset = -new ChunkCoordinates().CenterLargeTile().ToCenterPosition(addFloatingOriginOffset: false);

            #region Top + Bottom
            Vector3 topOffset = meshOffset + new Vector3(HexMetrics.TerrainInnerRadius, 0f, ch);
            for (int cx = 0; cx < TerrainChunkState.Width; cx++)
            {
                // Bottom boundary of the chunk. Each cell has 3 points (6 verts)
                // NOTE: Verts 0, 3 and 4 are NOT ALIGNED, i.e. z1 != z2
                // vertIndex (x, z)
                //
                // 1 (x1, y1, z1) +  3 (x2, y1, z2)   + 5 (x3, y1, z1)
                //                + \       |       / +
                //                +   \    \|/    /   +
                //                +     \   *   /     +
                //                +       \   /       +
                // 0 (x1, y2, z1) +---------+---------+ 4 (x3, y2, z2)
                //                  \       +       /
                //                    \     +     /
                //                      \   +   /
                //                        \ + /
                //                          + 2 (x2, y2, z2)

                float x1 = HexMetrics.TerrainInnerRadius * 2f * cx - HexMetrics.TerrainInnerRadius;
                float x2 = HexMetrics.TerrainInnerRadius * 2f * cx;
                float x3 = HexMetrics.TerrainInnerRadius * 2f * cx + HexMetrics.TerrainInnerRadius;
                float y1 = TOP_ELEVATION;
                float y2 = BOTTOM_ELEVATION;
                float z1 = -HexMetrics.TerrainOuterRadius / 2;
                float z2 = -HexMetrics.TerrainOuterRadius;
                int cind = vec.Count;

                #region Bottom
                //Verts. Some of them will be duplicated, but mesh optimization should take care of those
                vec.Add(meshOffset + new Vector3(x1, y1, z1));
                vec.Add(meshOffset + new Vector3(x1, y2, z1));
                vec.Add(meshOffset + new Vector3(x2, y1, z2));
                vec.Add(meshOffset + new Vector3(x2, y2, z2));
                vec.Add(meshOffset + new Vector3(x3, y1, z1));
                vec.Add(meshOffset + new Vector3(x3, y2, z1));

                //Indices
                //0-1-3
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
                //0-3-2
                ind.Add(cind + 0);
                ind.Add(cind + 3);
                ind.Add(cind + 2);
                //3-5-4
                ind.Add(cind + 3);
                ind.Add(cind + 5);
                ind.Add(cind + 4);
                //3-4-2
                ind.Add(cind + 3);
                ind.Add(cind + 4);
                ind.Add(cind + 2);
                #endregion

                #region Top
                cind = vec.Count;
                z1 = -z1;
                z2 = -z2;
                //Verts. Some of them will be duplicated, but mesh optimization should take care of those
                vec.Add(topOffset + new Vector3(x1, y1, z1));
                vec.Add(topOffset + new Vector3(x1, y2, z1));
                vec.Add(topOffset + new Vector3(x2, y1, z2));
                vec.Add(topOffset + new Vector3(x2, y2, z2));
                vec.Add(topOffset + new Vector3(x3, y1, z1));
                vec.Add(topOffset + new Vector3(x3, y2, z1));

                //Indices
                //0-1-3
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
                //0-3-2
                ind.Add(cind + 0);
                ind.Add(cind + 3);
                ind.Add(cind + 2);
                //3-5-4
                ind.Add(cind + 3);
                ind.Add(cind + 5);
                ind.Add(cind + 4);
                //3-4-2
                ind.Add(cind + 3);
                ind.Add(cind + 4);
                ind.Add(cind + 2);
                #endregion
            }
            #endregion

            #region Left + Right
            Vector3 rightOffset = meshOffset + new Vector3(cw - HexMetrics.TerrainInnerRadius, 0f, ch);
            for (int cy = 0; cy < TerrainChunkState.Height; cy += 2)
            {
                // Left boundary of the chunk. Cells are processed in pairs and have 5 points (10 verts)
                // NOTE: Verts 0, 2, 5, 6 and 8 are NOT ALIGNED, i.e. x21 != x12
                // vertIndex (x, y)
                //
                //
                //           0 (x21, y5) +---------+ 1 (x22, y5)
                //                       |        /|
                //                       |      /  |
                //                       |    /    |
                //                       |  /      |
                //                       |/        |
                //           2 (x21, y4) +---------+ 3 (x22, y4)
                //                      /|        /
                //                    /  |      /
                //                  /    |    /
                //                /      |  /
                //              /        |/
                // 4 (x11, y3) +---------+ 5 (x12, y3)
                //             |        /|
                //             |      /  |
                //             |    /    |
                //             |  /      |
                //             |/        |
                // 6 (x11, y2) +---------+ 7 (x12, y2)
                //              \        |\
                //                \      |  \
                //                  \    |    \
                //                    \  |      \
                //                      \|        \
                //           8 (x21, y1) +---------+ 9 (x22, y1)

                float x1 = -HexMetrics.TerrainInnerRadius;
                float x2 = 0f;
                float y1 = TOP_ELEVATION;
                float y2 = BOTTOM_ELEVATION;
                float z1 = HexMetrics.TerrainOuterRadius * 1.5f * cy - HexMetrics.TerrainOuterRadius;
                float z2 = HexMetrics.TerrainOuterRadius * 1.5f * cy - HexMetrics.TerrainOuterRadius / 2;
                float z3 = HexMetrics.TerrainOuterRadius * 1.5f * cy + HexMetrics.TerrainOuterRadius / 2;
                float z4 = HexMetrics.TerrainOuterRadius * 1.5f * cy + HexMetrics.TerrainOuterRadius;
                float z5 = HexMetrics.TerrainOuterRadius * 1.5f * cy + HexMetrics.TerrainOuterRadius + HexMetrics.TerrainOuterRadius;
                int cind = vec.Count;

                #region Left
                //Verts. Some of them will be duplicated, but mesh optimization should take care of those
                vec.Add(meshOffset + new Vector3(x2, y1, z5));
                vec.Add(meshOffset + new Vector3(x2, y2, z5));
                vec.Add(meshOffset + new Vector3(x2, y1, z4));
                vec.Add(meshOffset + new Vector3(x2, y2, z4));
                vec.Add(meshOffset + new Vector3(x1, y1, z3));
                vec.Add(meshOffset + new Vector3(x1, y2, z3));
                vec.Add(meshOffset + new Vector3(x1, y1, z2));
                vec.Add(meshOffset + new Vector3(x1, y2, z2));
                vec.Add(meshOffset + new Vector3(x2, y1, z1));
                vec.Add(meshOffset + new Vector3(x2, y2, z1));

                //Indices
                //0-1-2
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 2);
                //2-1-3
                ind.Add(cind + 2);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
                //2-3-5
                ind.Add(cind + 2);
                ind.Add(cind + 3);
                ind.Add(cind + 5);
                //2-5-4
                ind.Add(cind + 2);
                ind.Add(cind + 5);
                ind.Add(cind + 4);
                //4-5-6
                ind.Add(cind + 4);
                ind.Add(cind + 5);
                ind.Add(cind + 6);
                //6-5-7
                ind.Add(cind + 6);
                ind.Add(cind + 5);
                ind.Add(cind + 7);
                //6-7-8
                ind.Add(cind + 6);
                ind.Add(cind + 7);
                ind.Add(cind + 8);
                //7-9-8
                ind.Add(cind + 7);
                ind.Add(cind + 9);
                ind.Add(cind + 8);
                #endregion

                #region Right
                cind = vec.Count;
                x1 = -x1;
                x2 = -x2;

                //Verts. Some of them will be duplicated, but mesh optimization should take care of those
                vec.Add(rightOffset + new Vector3(x2, y1, -z5));
                vec.Add(rightOffset + new Vector3(x2, y2, -z5));
                vec.Add(rightOffset + new Vector3(x2, y1, -z4));
                vec.Add(rightOffset + new Vector3(x2, y2, -z4));
                vec.Add(rightOffset + new Vector3(x1, y1, -z3));
                vec.Add(rightOffset + new Vector3(x1, y2, -z3));
                vec.Add(rightOffset + new Vector3(x1, y1, -z2));
                vec.Add(rightOffset + new Vector3(x1, y2, -z2));
                vec.Add(rightOffset + new Vector3(x2, y1, -z1));
                vec.Add(rightOffset + new Vector3(x2, y2, -z1));

                //Indices
                //0-1-2
                ind.Add(cind + 0);
                ind.Add(cind + 1);
                ind.Add(cind + 2);
                //2-1-3
                ind.Add(cind + 2);
                ind.Add(cind + 1);
                ind.Add(cind + 3);
                //2-3-5
                ind.Add(cind + 2);
                ind.Add(cind + 3);
                ind.Add(cind + 5);
                //2-5-4
                ind.Add(cind + 2);
                ind.Add(cind + 5);
                ind.Add(cind + 4);
                //4-5-6
                ind.Add(cind + 4);
                ind.Add(cind + 5);
                ind.Add(cind + 6);
                //6-5-7
                ind.Add(cind + 6);
                ind.Add(cind + 5);
                ind.Add(cind + 7);
                //6-7-8
                ind.Add(cind + 6);
                ind.Add(cind + 7);
                ind.Add(cind + 8);
                //7-9-8
                ind.Add(cind + 7);
                ind.Add(cind + 9);
                ind.Add(cind + 8);
                #endregion
            }
            #endregion

            var mesh = new Mesh();
            mesh.SetVertices(vec);
            mesh.SetIndices(ind, MeshTopology.Triangles, 0, true);
            //Does this actually do anything?
            mesh.Optimize();
            mesh.OptimizeReorderVertexBuffer();
            mesh.OptimizeIndexBuffers();
            _worldMesh = mesh;
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            _mapGameObject.transform.position += offsetDelta;
            if (_worldGameObject != null)
            {
                _worldGameObject.transform.position += offsetDelta;
            }
        }
    }
}