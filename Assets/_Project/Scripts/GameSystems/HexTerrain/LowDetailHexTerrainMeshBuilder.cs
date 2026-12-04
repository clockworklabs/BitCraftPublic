using BitCraft.Spacetime;
using System.Collections.Generic;
using UnityEngine;
using BitCraft;

public static class LowDetailHexTerrainMeshBuilder
{
    #region Private Methods

    private static bool IsWithinRadius(HexCoordinates hexCoordinates, int radius)
    {
        if (radius == 0)
        {
            return false;
        }

        return Mathf.Abs(hexCoordinates.X) <= radius &
               Mathf.Abs(hexCoordinates.Y) <= radius &
               Mathf.Abs(hexCoordinates.Z) <= radius;
    }

    #endregion

    #region Public Methods

    public static Mesh BuildMesh(int innerRadius, int outerRadius)
    {
        var origin = HexCoordinates.FromOffsetCoordinates(outerRadius, outerRadius, 0);
        var originPos = origin.ToCenterPosition(true);
        var vertexIndexByHexCoordinates = new Dictionary<HexCoordinates, int>(40_000);
        var vertices = new List<Vector3>(40_000);
        var triangles = new List<int>(220_000);
        var vertexIndex = 0;

        for (var z = 0; z < outerRadius * 2 + 1; z++)
        {
            for (var x = 0; x < outerRadius * 2 + 1; x++)
            {
                var hexCoordinate = HexCoordinates.FromOffsetCoordinates(x, z, 0);

                if (IsWithinRadius(hexCoordinate - origin, innerRadius))
                {
                    continue;
                }

                vertices.Add(hexCoordinate.ToCenterPosition(true) - originPos);
                vertexIndexByHexCoordinates.Add(hexCoordinate, vertexIndex);

                vertexIndex++;
            }
        }

        foreach (var kvp in vertexIndexByHexCoordinates)
        {
            if (!vertexIndexByHexCoordinates.TryGetValue(kvp.Key.Neighbor(HexDirection.E), out var eastIndex))
            {
                continue;
            }

            if (vertexIndexByHexCoordinates.TryGetValue(kvp.Key.Neighbor(HexDirection.Ne), out var northEastIndex))
            {
                triangles.Add(kvp.Value);
                triangles.Add(northEastIndex);
                triangles.Add(eastIndex);
            }
            if (vertexIndexByHexCoordinates.TryGetValue(kvp.Key.Neighbor(HexDirection.Se), out var southEastIndex))
            {
                triangles.Add(kvp.Value);
                triangles.Add(eastIndex);
                triangles.Add(southEastIndex);
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.name = "LowDetailHexTerrain";

        return mesh;
    }

    #endregion
}