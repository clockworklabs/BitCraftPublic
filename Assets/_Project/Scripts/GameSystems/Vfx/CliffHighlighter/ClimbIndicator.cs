using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.IconsTool;
using UnityEngine;

namespace BitCraft.VFX
{
    public static class ClimbIndicator
    {
        public enum IndicatorType
        {
            ClimbUp,
            ClimbDown,
            NoClimbUp,
            NoClimbDown
        }

        public static VfxInstance SpawnIndicator(IndicatorType type)
        {
            string key = Enum.GetName(typeof(IndicatorType), type);
            return Vfx.CreateInstance(key, null);
        }

        public static void SetIndicatorTransformForCliff(VfxInstance indicator, IndicatorType type, LargeHexTile tile, HexDirection side)
        {
            const float offset = 1.0f;

            var neighbour = tile.Neighbor(side);
            Vector3 normal = side.Forward();

            Vector3 pos = TerrainChunks.Position(tile);
            pos += (HexMetrics.TerrainInnerRadius + offset) * normal;

            float yAnchor = pos.y, yOffset = 0;
            switch (type)
            {
                case IndicatorType.ClimbUp:
                    yAnchor = TerrainChunks.Position(neighbour).y;
                    yOffset = 2.0f;
                    break;
                case IndicatorType.ClimbDown:
                    yAnchor = pos.y;
                    yOffset = -1.0f;
                    break;
                case IndicatorType.NoClimbUp:
                    yAnchor = TerrainChunks.Position(neighbour).y;
                    yOffset = 3.0f;
                    break;
                case IndicatorType.NoClimbDown:
                    yAnchor = pos.y;
                    yOffset = -2.0f;
                    break;
                default:
                    break;
            }

            pos.y = yAnchor + yOffset;

            Quaternion rot = Quaternion.LookRotation(normal, Vector3.up);

            var t = indicator.transform;
            t.position = pos;
            t.rotation = rot;
        }
    }
}