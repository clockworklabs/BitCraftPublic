using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.DeveloperTools
{
    public class PathfindingChunkGraphTool : IDeveloperTool
    {
        public bool IsEnabled { get; private set; }
        string IDeveloperTool.Name => nameof(PathfindingChunkGraphTool);
        KeyCode IDeveloperTool.Hotkey => KeyCode.F4;

        private readonly Material _material;
        private GameObject _gameObject;

        public PathfindingChunkGraphTool(Material material)
        {
            _material = material;
        }

        void IDeveloperTool.OnToggle()
        {
            IsEnabled = !IsEnabled;
            if (IsEnabled)
            {
                OnEnable();
            }
            else
            {
                OnDisable();
            }
        }

        public void DoGUI() { }
        public void DoUpdate() { }

        void OnEnable()
        {
            if (_gameObject == null)
            {
                GeneratePathfindingChunkCellGraphMesh();
            }

            _gameObject.SetActive(true);
        }

        void OnDisable()
        {
            _gameObject.SetActive(false);
        }

        private void GeneratePathfindingChunkCellGraphMesh()
        {
#if DEBUG
            const float NODE_SIZE = 40;
            const float EDGE_WIDTH = 10;

            List<Vector3> ver = new List<Vector3>(2000);
            List<int> ind = new List<int>(ver.Count * 2);

            float cw = TerrainChunkState.Width * HexMetrics.TerrainInnerRadius * 2f;
            float ch = TerrainChunkState.Height * HexMetrics.TerrainOuterRadius * 1.5f;

            #region Nodes

            int nodesCount = 0;
            foreach (var chunk in WorldPathFinder.PathfindingChunks.Values)
            {
                float chunkXOff = chunk.Coordinates.X * cw;
                float ChunkYOff = chunk.Coordinates.Z * ch;
                for (int i = 1; i < chunk.LandMasses.Count; i++)
                {
                    var landMass = chunk.LandMasses[i];
                    var cx = chunkXOff + HexMetrics.TerrainInnerRadius * 2f * landMass.LandMassCenter.X;
                    var cy = ChunkYOff + HexMetrics.TerrainOuterRadius * 1.5f * landMass.LandMassCenter.Z;
                    int curInd = ver.Count;
                    ver.Add(new Vector3(cx - NODE_SIZE / 2, 0, cy - NODE_SIZE / 2));
                    ver.Add(new Vector3(cx + NODE_SIZE / 2, 0, cy - NODE_SIZE / 2));
                    ver.Add(new Vector3(cx + NODE_SIZE / 2, 0, cy + NODE_SIZE / 2));
                    ver.Add(new Vector3(cx - NODE_SIZE / 2, 0, cy + NODE_SIZE / 2));
                    ind.Add(curInd + 0);
                    ind.Add(curInd + 2);
                    ind.Add(curInd + 1);
                    ind.Add(curInd + 0);
                    ind.Add(curInd + 3);
                    ind.Add(curInd + 2);
                    nodesCount++;
                }
            }

            #endregion

            #region Edges

            //Each edge is generated twice, but that doesn't really matter
            int edgesCount = 0;
            foreach (var chunk in WorldPathFinder.PathfindingChunks.Values)
            {
                float chunk1XOff = chunk.Coordinates.X * cw;
                float Chunk1YOff = chunk.Coordinates.Z * ch;
                for (int i = 1; i < chunk.LandMasses.Count; i++)
                {
                    var landMass = chunk.LandMasses[i];
                    var c1x = chunk1XOff + HexMetrics.TerrainInnerRadius * 2f * landMass.LandMassCenter.X;
                    var c1y = Chunk1YOff + HexMetrics.TerrainOuterRadius * 1.5f * landMass.LandMassCenter.Z;
                    foreach (var neighbor in landMass.Edges)
                    {
                        float chunk2XOff = neighbor.Parent.Coordinates.X * cw;
                        float Chunk2YOff = neighbor.Parent.Coordinates.Z * ch;
                        var c2x = chunk2XOff + HexMetrics.TerrainInnerRadius * 2f * neighbor.LandMassCenter.X;
                        var c2y = Chunk2YOff + HexMetrics.TerrainOuterRadius * 1.5f * neighbor.LandMassCenter.Z;

                        Vector2 dir = new Vector2(c2x, c2y) - new Vector2(c1x, c1y);
                        Vector2 offset = new Vector2(dir.y, -dir.x).normalized * EDGE_WIDTH / 2;

                        int curInd = ver.Count;
                        ver.Add(new Vector3(c1x + offset.x, 0, c1y + offset.y));
                        ver.Add(new Vector3(c1x - offset.x, 0, c1y - offset.y));
                        ver.Add(new Vector3(c2x + offset.x, 0, c2y + offset.y));
                        ver.Add(new Vector3(c2x - offset.x, 0, c2y - offset.y));
                        ind.Add(curInd + 0);
                        ind.Add(curInd + 2);
                        ind.Add(curInd + 1);
                        ind.Add(curInd + 0);
                        ind.Add(curInd + 3);
                        ind.Add(curInd + 2);
                        edgesCount++;
                    }
                }
            }

            #endregion

            Mesh m = new Mesh();
            m.SetVertices(ver);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            GameObject go = new GameObject("PathfindingChunkGraph");
            go.transform.localPosition = new Vector3(0, 60, 0);
            go.layer = LayerMask.NameToLayer("Map");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            _gameObject = go;

            Debug.Log($"Pathfinding chunk graph: {nodesCount} nodes, {edgesCount / 2} edges");
#endif
        }

        private void GeneratePathfindingTileOutputMesh()
        {
#if DEBUG
            const float NODE_SIZE = 6;

            List<Vector3> ver = new List<Vector3>(2000);
            List<int> ind = new List<int>(ver.Count * 2);

            #region Nodes

            int nodesCount = 0;
            foreach (var node in WorldPathFinder.LastPath)
            {
                var nodeCur = node.Coordinates.ToCenterPosition();
                var c1x = nodeCur.x;
                var c1y = nodeCur.z;


                int curInd = ver.Count;
                ver.Add(new Vector3(c1x - NODE_SIZE / 2f, 0, c1y - NODE_SIZE / 2f));
                ver.Add(new Vector3(c1x + NODE_SIZE / 2f, 0, c1y - NODE_SIZE / 2f));
                ver.Add(new Vector3(c1x + NODE_SIZE / 2f, 0, c1y + NODE_SIZE / 2f));
                ver.Add(new Vector3(c1x - NODE_SIZE / 2f, 0, c1y + NODE_SIZE / 2f));
                ind.Add(curInd + 0);
                ind.Add(curInd + 2);
                ind.Add(curInd + 1);
                ind.Add(curInd + 0);
                ind.Add(curInd + 3);
                ind.Add(curInd + 2);
                nodesCount++;
            }

            #endregion

            Mesh m = new Mesh();
            m.SetVertices(ver);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            GameObject go = new GameObject("PathfindingTilesOutput");
            go.transform.localPosition = new Vector3(0, 55, 0);
            go.layer = LayerMask.NameToLayer("Map");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            _gameObject = go;
#endif
        }

        private void GeneratePathfindingChunkCellOutputMesh(Dictionary<LargeHexTile, PathFinder<LargeHexTile>.Node> closedDict)
        {
#if DEBUG
            const float NODE_SIZE = 6;
            const float EDGE_WIDTH_MAX = 4;
            const float EDGE_WIDTH_MIN = 1;

            List<Vector3> ver = new List<Vector3>(2000);
            List<int> ind = new List<int>(ver.Count * 2);

            #region Nodes

            int nodesCount = 0;
            foreach (var node in closedDict.Values)
            {
                var nodeCur = node.Coord.Coordinates.ToCenterPosition();
                //var c1x = HexMetrics.TerrainInnerRadius * 2f * nodeCur.x;
                //var c1y = HexMetrics.TerrainOuterRadius * 1.5f * nodeCur.z;
                var c1x = nodeCur.x * 3;
                var c1y = nodeCur.z * 3;


                int curInd = ver.Count;
                float nodeSize = NODE_SIZE / 2f;
                //float nodeSize = node.GScore / 20f;
                //float nodeSize = node.HScore / 30f;
                //float nodeSize = node.FScore / 50f;
                ver.Add(new Vector3(c1x - nodeSize, 0, c1y - nodeSize));
                ver.Add(new Vector3(c1x + nodeSize, 0, c1y - nodeSize));
                ver.Add(new Vector3(c1x + nodeSize, 0, c1y + nodeSize));
                ver.Add(new Vector3(c1x - nodeSize, 0, c1y + nodeSize));
                ind.Add(curInd + 0);
                ind.Add(curInd + 2);
                ind.Add(curInd + 1);
                ind.Add(curInd + 0);
                ind.Add(curInd + 3);
                ind.Add(curInd + 2);
                nodesCount++;


                var nodeParent = node.ParentCoord.Coordinates.ToCenterPosition();
                //var c2x = HexMetrics.TerrainInnerRadius * 2f * nodeParent.x;
                //var c2y = HexMetrics.TerrainOuterRadius * 1.5f * nodeParent.z;
                var c2x = nodeParent.x * 3;
                var c2y = nodeParent.z * 3;
                if (c2x == 0 && c2y == 0)
                {
                    continue;
                }

                Vector2 dir = new Vector2(c2x, c2y) - new Vector2(c1x, c1y);
                Vector2 offsetMax = new Vector2(dir.y, -dir.x).normalized * EDGE_WIDTH_MAX / 2;
                Vector2 offsetMin = new Vector2(dir.y, -dir.x).normalized * EDGE_WIDTH_MIN / 2;

                curInd = ver.Count;
                ver.Add(new Vector3(c1x + offsetMin.x, 0, c1y + offsetMin.y));
                ver.Add(new Vector3(c1x - offsetMin.x, 0, c1y - offsetMin.y));
                ver.Add(new Vector3(c2x + offsetMax.x, 0, c2y + offsetMax.y));
                ver.Add(new Vector3(c2x - offsetMax.x, 0, c2y - offsetMax.y));
                ind.Add(curInd + 0);
                ind.Add(curInd + 2);
                ind.Add(curInd + 1);
                ind.Add(curInd + 0);
                ind.Add(curInd + 3);
                ind.Add(curInd + 2);
            }

            #endregion

            Mesh m = new Mesh();
            m.SetVertices(ver);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            GameObject go = new GameObject("PathfindingChunkCellsOutput");
            go.transform.localPosition = new Vector3(0, 60, 0);
            go.layer = LayerMask.NameToLayer("Map");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            _gameObject = go;
#endif
        }

        private void GeneratePathfindingChunkCellOutputMesh(Dictionary<SmallHexTile, PathFinder<SmallHexTile>.Node> closedDict)
        {
            const float NODE_SIZE = 3;
            const float EDGE_WIDTH_MAX = 2;
            const float EDGE_WIDTH_MIN = 1;

            List<Vector3> ver = new List<Vector3>(2000);
            List<int> ind = new List<int>(ver.Count * 2);

            #region Nodes

            int nodesCount = 0;
            foreach (var node in closedDict.Values)
            {
                var nodeCur = node.Coord.Coordinates.ToCenterPosition();
                //var c1x = HexMetrics.TerrainInnerRadius * 2f * nodeCur.x;
                //var c1y = HexMetrics.TerrainOuterRadius * 1.5f * nodeCur.z;
                var c1x = nodeCur.x; // * 3;
                var c1y = nodeCur.z; // * 3;


                int curInd = ver.Count;
                float nodeSize = NODE_SIZE / 2f;
                //float nodeSize = node.GScore / 20f;
                //float nodeSize = node.HScore / 10f;
                //float nodeSize = node.FScore / 50f;
                ver.Add(new Vector3(c1x - nodeSize, 0, c1y - nodeSize));
                ver.Add(new Vector3(c1x + nodeSize, 0, c1y - nodeSize));
                ver.Add(new Vector3(c1x + nodeSize, 0, c1y + nodeSize));
                ver.Add(new Vector3(c1x - nodeSize, 0, c1y + nodeSize));
                ind.Add(curInd + 0);
                ind.Add(curInd + 2);
                ind.Add(curInd + 1);
                ind.Add(curInd + 0);
                ind.Add(curInd + 3);
                ind.Add(curInd + 2);
                nodesCount++;


                var nodeParent = node.ParentCoord.Coordinates.ToCenterPosition();
                //var c2x = HexMetrics.TerrainInnerRadius * 2f * nodeParent.x;
                //var c2y = HexMetrics.TerrainOuterRadius * 1.5f * nodeParent.z;
                var c2x = nodeParent.x; // * 3;
                var c2y = nodeParent.z; // * 3;
                if (c2x == 0 && c2y == 0)
                {
                    continue;
                }

                Vector2 dir = new Vector2(c2x, c2y) - new Vector2(c1x, c1y);
                Vector2 offsetMax = new Vector2(dir.y, -dir.x).normalized * EDGE_WIDTH_MAX / 2;
                Vector2 offsetMin = new Vector2(dir.y, -dir.x).normalized * EDGE_WIDTH_MIN / 2;

                curInd = ver.Count;
                ver.Add(new Vector3(c1x + offsetMin.x, 0, c1y + offsetMin.y));
                ver.Add(new Vector3(c1x - offsetMin.x, 0, c1y - offsetMin.y));
                ver.Add(new Vector3(c2x + offsetMax.x, 0, c2y + offsetMax.y));
                ver.Add(new Vector3(c2x - offsetMax.x, 0, c2y - offsetMax.y));
                ind.Add(curInd + 0);
                ind.Add(curInd + 2);
                ind.Add(curInd + 1);
                ind.Add(curInd + 0);
                ind.Add(curInd + 3);
                ind.Add(curInd + 2);
            }

            #endregion

            Mesh m = new Mesh();
            m.SetVertices(ver);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            GameObject go = new GameObject("PathfindingChunkCellsOutput");
            go.transform.localPosition = new Vector3(0, 60, 0);
            go.layer = LayerMask.NameToLayer("Map");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            _gameObject = go;
        }
    }
}