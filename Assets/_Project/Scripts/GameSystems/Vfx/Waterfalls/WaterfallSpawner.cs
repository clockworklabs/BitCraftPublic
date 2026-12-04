using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using UnityEngine;

namespace BitCraft
{
    public static class WaterfallSpawner
    {
        private const string VfxKey = "Waterfall";
        private const float ForwardOffset = 0.5f;
        private const float UpOffset = 0.1f;

        public static VfxInstance SpawnWaterfall(LargeHexTile topWaterTile, LargeHexTile bottomWaterTile)
        {
            Vector3 topCenter = TerrainChunks.Position(topWaterTile);
            Vector3 botCenter = TerrainChunks.Position(bottomWaterTile);

            Vector3 topToBot = botCenter - topCenter;
            topToBot.y = 0;
            topToBot = Vector3.Normalize(topToBot);

            Vector3 midPoint = topCenter + topToBot * HexMetrics.TerrainInnerRadius;
            midPoint.y = botCenter.y;

            Vector3 spawnPoint = midPoint + topToBot * ForwardOffset + Vector3.up * UpOffset;

            Quaternion spawnRotation = Quaternion.LookRotation(topToBot);

            var vfx = Vfx.CreateInstance(VfxKey, null);
            var vfxTransform = vfx.transform;
            vfxTransform.position = spawnPoint;
            vfxTransform.rotation = spawnRotation;

            var waterfall = vfx.GetComponent<Waterfall>();
            waterfall.Setup(topCenter.y - botCenter.y);

            return vfx;
        }
    }
}