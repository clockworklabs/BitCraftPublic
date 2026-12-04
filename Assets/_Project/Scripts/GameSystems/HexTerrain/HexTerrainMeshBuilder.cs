using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BitCraft.Spacetime;

namespace BitCraft.Tools
{
    public delegate List<TerrainCell> CellDelegate();

    public struct TerrainVertex
    {
        public Vector3 P; // position
        public Vector4 Ns; // x,z positions of neighboring vertices
    }

    public struct TerrainTriangle
    {
        public TerrainVertex V1;
        public TerrainVertex V2;
        public TerrainVertex V3;

        public void SetPositions(Vector3 p1, Vector3 p2, Vector3 p3)
        {
            V1.P = p1;
            V2.P = p2;
            V3.P = p3;
        }

        public void SetNeighborPositions(Vector4 d1, Vector4 d2, Vector4 d3)
        {
            V1.Ns = d1;
            V2.Ns = d2;
            V3.Ns = d3;
        }
    }

    public struct TerrainQuad
    {
        public TerrainVertex V1;
        public TerrainVertex V2;
        public TerrainVertex V3;
        public TerrainVertex V4;

        public void SetPositions(Vector3 p1, Vector3 p2, Vector3 p3, Vector3 p4)
        {
            V1.P = p1;
            V2.P = p2;
            V3.P = p3;
            V4.P = p4;
        }

        public void SetNeighborPositions(Vector4 d1, Vector4 d2, Vector4 d3, Vector4 d4)
        {
            V1.Ns = d1;
            V2.Ns = d2;
            V3.Ns = d3;
            V4.Ns = d4;
        }
    }

    public class HexTerrainMeshBuilder
    {
        [NonSerialized]
        private List<Vector4> _neighborPositions;
        [NonSerialized]
        private List<int> _triangles; // index buffer
        [NonSerialized]
        private List<Vector3> _vertices;

        private IEnumerator _renderRoutine;
        public int Scale = 1;

        public void CreateMesh(Action<Mesh> onComplete, int radius, HexTerrainData data = null)
        {
            if (_renderRoutine == null)
            {
                _renderRoutine = Zilean.StartAggressiveRoutine(_CreateMesh(onComplete, radius, data));
            }
            else
            {
                Zilean.StopAggressiveRoutine(_renderRoutine);
                _renderRoutine = Zilean.StartAggressiveRoutine(_CreateMesh(onComplete, radius, data));
            }
        }

        private IEnumerator _CreateMesh(Action<Mesh> onComplete, int radius, HexTerrainData data = null)
        {
            var mesh = new Mesh
            {
                indexFormat = IndexFormat.UInt32
            };

            Clear(mesh);
            yield return Triangulate(radius, data);
            Apply(mesh);
            mesh.RecalculateNormals();
            onComplete(mesh);
            _renderRoutine = null;
        }

        private void Clear(Mesh mesh)
        {
            _vertices = ListPool<Vector3>.Get();
            _neighborPositions = ListPool<Vector4>.Get();
            _triangles = ListPool<int>.Get();
        }

        private void Apply(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = _vertices.Count <= ushort.MaxValue ? IndexFormat.UInt16 : IndexFormat.UInt32;

            mesh.SetVertices(_vertices);
            ListPool<Vector3>.Add(_vertices);

            mesh.SetTriangles(_triangles, 0);
            ListPool<int>.Add(_triangles);

            mesh.SetUVs(0, _neighborPositions);
            ListPool<Vector4>.Add(_neighborPositions);
        }

        public void AddQuad(TerrainQuad quad)
        {
            var vertexIndex = _vertices.Count;

            _vertices.Add(quad.V1.P);
            _vertices.Add(quad.V2.P);
            _vertices.Add(quad.V3.P);
            _vertices.Add(quad.V4.P);

            _triangles.Add(vertexIndex);
            _triangles.Add(vertexIndex + 2);
            _triangles.Add(vertexIndex + 1);
            _triangles.Add(vertexIndex + 1);
            _triangles.Add(vertexIndex + 2);
            _triangles.Add(vertexIndex + 3);

            _neighborPositions.Add(quad.V1.Ns);
            _neighborPositions.Add(quad.V2.Ns);
            _neighborPositions.Add(quad.V3.Ns);
            _neighborPositions.Add(quad.V4.Ns);
        }

        public void AddTriangle(TerrainTriangle triangle)
        {
            var vertexIndex = _vertices.Count;

            _vertices.Add(triangle.V1.P);
            _vertices.Add(triangle.V2.P);
            _vertices.Add(triangle.V3.P);

            _triangles.Add(vertexIndex);
            _triangles.Add(vertexIndex + 1);
            _triangles.Add(vertexIndex + 2);

            _neighborPositions.Add(triangle.V1.Ns);
            _neighborPositions.Add(triangle.V2.Ns);
            _neighborPositions.Add(triangle.V3.Ns);
        }

        private IEnumerator Triangulate(int radius, HexTerrainData data = null)
        {
            var outDirection = HexDirection.Ne; // direction to move out for every ring
            var coordinates = new HexCoordinates(0, 0, 0);
            Triangulate(coordinates, data);
            yield return new ContinueAggressively();
            for (var i = 1; i <= radius; ++i)
            {
                coordinates = coordinates.Neighbor(outDirection);
                var direction = outDirection.NextFlat().NextFlat();
                for (var j = 0; j != 6; ++j)
                {
                    for (var k = 0; k != i; ++k)
                    {
                        coordinates = coordinates.Neighbor(direction);
                        Triangulate(coordinates, data);
                        yield return new ContinueAggressively();
                    }

                    direction = direction.NextFlat();
                }
            }
        }

        private void Triangulate(HexCoordinates coordinates, HexTerrainData data)
        {
            foreach (var d in HexDirectionExtensions.Flat)
            {
                Triangulate(d, coordinates, data);
            }
        }

        private void Triangulate(HexDirection direction, HexCoordinates coordinates, HexTerrainData data)
        {
            var elevation = data != null ? data.GetElevation(coordinates) : 0;
            var center = coordinates.ToCenterPosition(true, elevation, false);

            if (direction != HexDirection.Se && direction != HexDirection.Nw)
            {
                var v1 = Vector3.zero;
                var v2 = Vector3.zero;
                var v3 = Vector3.zero;

                var v1Idx = (int)direction / 2;
                var v2Idx = (int)direction / 2 + 1;
                var v3Idx = 0;

                // Triangle 2 or 3
                if (direction == HexDirection.Ne || direction == HexDirection.Sw)
                {
                    v1 = center + HexMetrics.GetFirstSolidCorner(direction) * Scale;
                    v2 = center + HexMetrics.GetSecondSolidCorner(direction) * Scale;
                    v3 = center + HexMetrics.GetFirstSolidCorner(direction.Opposite()) * Scale;
                    v3Idx = (v2Idx + 2) % 6;
                }

                // Triangle 1 or 4
                if (direction == HexDirection.E || direction == HexDirection.W)
                {
                    v1 = center + HexMetrics.GetFirstSolidCorner(direction) * Scale;
                    v2 = center + HexMetrics.GetSecondSolidCorner(direction) * Scale;
                    v3 = center + HexMetrics.GetSecondSolidCorner(direction.NextFlat()) * Scale;
                    v3Idx = (v2Idx + 1) % 6;
                }

                var c1 = new Vector2(coordinates.X, coordinates.Z);
                var tri = new TerrainTriangle();
                tri.SetPositions(v1, v2, v3);
                tri.SetNeighborPositions(new Vector4(v2.x, v2.z, v3.x, v3.z), new Vector4(v3.x, v3.z, v1.x, v1.z),
                                         new Vector4(v1.x, v1.z, v2.x, v2.z));
                AddTriangle(tri);
            }

            if (direction <= HexDirection.Se)
            {
                TriangulateConnection(direction, coordinates, center, data);
            }
        }

        private void TriangulateConnection(
            HexDirection direction,
            HexCoordinates coordinates,
            Vector3 center,
            HexTerrainData data
        )
        {
            var c1 = new Vector2(coordinates.X, coordinates.Z);
            var neighbor = coordinates.Neighbor(direction);
            var c2 = new Vector2(neighbor.X, neighbor.Z);
            var v1 = center + HexMetrics.GetFirstSolidCorner(direction) * Scale;
            var v2 = center + HexMetrics.GetSecondSolidCorner(direction) * Scale;

            var bridge = HexMetrics.GetBridge(direction, Scale);
            var elevation = data != null ? data.GetElevation(neighbor) : 0;
            var neighborCenter = neighbor.ToCenterPosition(true, elevation, false);
            var v3 = neighborCenter + HexMetrics.GetSecondSolidCorner(direction.Opposite()) * Scale;
            var v4 = neighborCenter + HexMetrics.GetFirstSolidCorner(direction.Opposite()) * Scale;

            var quad = new TerrainQuad();
            quad.SetPositions(v1, v2, v3, v4);
            quad.SetNeighborPositions(new Vector4(v3.x, v3.z, v2.x, v2.z), new Vector4(v1.x, v1.z, v3.x, v3.z),
                                      new Vector4(v4.x, v4.z, v2.x, v2.z), new Vector4(v2.x, v2.z, v3.x, v3.z));
            AddQuad(quad);

            var nextNeighbor = coordinates.Neighbor(direction.NextFlat());
            if (direction <= HexDirection.E)
            {
                var c3 = new Vector2(nextNeighbor.X, nextNeighbor.Z);
                elevation = data != null ? data.GetElevation(nextNeighbor) : 0;
                var nextNeighborCenter = nextNeighbor.ToCenterPosition(true, elevation, false);
                var v5 = nextNeighborCenter + HexMetrics.GetSecondSolidCorner(direction.NextFlat().Opposite()) * Scale;
                var tri = new TerrainTriangle();
                tri.SetPositions(v2, v4, v5);
                tri.SetNeighborPositions(new Vector4(v4.x, v4.z, v5.x, v5.z), new Vector4(v5.x, v5.z, v2.x, v2.z),
                                         new Vector4(v2.x, v2.z, v4.x, v4.z));
                AddTriangle(tri);
            }
        }
    }
}