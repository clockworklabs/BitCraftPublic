using BitCraft.Spacetime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BitCraft;

public class PlaceAtWaterLevel : MonoBehaviour
{
    public float depth = 1;
    // Start is called before the first frame update
    public void Apply(Feature feature)
    {
        Vector3 rootPos = feature.GetRootPosition();
        LargeHexTile largeHexTile = LargeHexTile.FromPosition(rootPos, Dimensions.CurrentDimensionId);
        var waterLevel = TerrainChunks.GetWaterLevel(largeHexTile);
        var posOffset = waterLevel * HexMetrics.ElevationStep - depth * HexMetrics.ElevationStep - rootPos.y;
        transform.position = new Vector3(rootPos.x, rootPos.y + posOffset, rootPos.z);
    }
}