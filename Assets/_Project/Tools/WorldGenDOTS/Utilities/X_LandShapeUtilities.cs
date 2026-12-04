using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using Unity.Collections;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_LandShapeUtilities
    {
        /// <summary>
        /// Get max noise value of all land shapes.
        /// </summary>
        /// <param name="terrainNode"></param>
        /// <param name="landShapes"></param>
        /// <param name="landShapeWaterMaps"></param>
        /// <param name="landShapeNoiseMaps"></param>
        /// <param name="step"></param>
        /// <param name="position"></param>
        /// <param name="landShapeAreaSum"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetNoise(X_TerrainNode terrainNode, NativeArray<X_LandShapeDefinition> landShapes,
            NativeArray<bool> landShapeWaterMaps, NativeArray<float> landShapeNoiseMaps,
                int step, float2 position, int landShapeAreaSum)
        {
            //note: if terrain node is water, we know the world position is water, right?
            var worldIsWater = terrainNode.Water;//IsWater(landShapes, landShapeWaterMaps, position, landShapeAreaSum, step);

            return GetNoise(landShapes, landShapeWaterMaps, landShapeNoiseMaps, step, position, landShapeAreaSum, worldIsWater);
        }

        /// <summary>
        /// Get max noise value of all land shapes.
        /// </summary>
        /// <param name="landShapes"></param>
        /// <param name="landShapeWaterMaps"></param>
        /// <param name="landShapeNoiseMaps"></param>
        /// <param name="step"></param>
        /// <param name="position"></param>
        /// <param name="landShapeAreaSum"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetNoise(NativeArray<X_LandShapeDefinition> landShapes,
            NativeArray<bool> landShapeWaterMaps, NativeArray<float> landShapeNoiseMaps,
            int step, float2 position, int landShapeAreaSum)
        {
            var worldIsWater = IsWater(landShapes, landShapeWaterMaps, position, landShapeAreaSum, step);
            return GetNoise(landShapes, landShapeWaterMaps, landShapeNoiseMaps, step, position, landShapeAreaSum, worldIsWater);
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="landShapes"></param>
        /// <param name="landShapeWaterMaps"></param>
        /// <param name="landShapeNoiseMaps"></param>
        /// <param name="step"></param>
        /// <param name="position"></param>
        /// <param name="landShapeAreaSum"></param>
        /// <param name="worldIsWater"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetNoise(NativeArray<X_LandShapeDefinition> landShapes, NativeArray<bool> landShapeWaterMaps,
            NativeArray<float> landShapeNoiseMaps, int step, float2 position, int landShapeAreaSum, bool worldIsWater)
        {
            var noise = 0f;
            for (int i = 0; i < landShapes.Length; i++)
            {
                var landShape = landShapes[i];

                //ignore if not water on shape
                if (worldIsWater != IsWater(landShapeWaterMaps, landShape, position, landShapeAreaSum, step))
                {
                    continue;
                }

                if (!GetPositionIndexInLandShape(landShape, step, position, out var shapeIndex)) continue;

                var indexStart = landShape.AreaStartIndex;
                var noiseIndex = indexStart + shapeIndex;

                //ignore if out of range
                if (noiseIndex < 0 ||
                    noiseIndex >= landShapeAreaSum) continue;

                var shapeNoise = landShapeNoiseMaps[indexStart + shapeIndex];
                noise = math.max(noise, shapeNoise);
            }

            return noise;
        }


        /// <summary>
        /// Get is water of world.
        /// </summary>
        /// <param name="landShapeDefinitions"></param>
        /// <param name="landShapeWaterMaps"></param>
        /// <param name="position"></param>
        /// <param name="landShapeAreaSum"></param>
        /// <param name="step"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsWater(NativeArray<X_LandShapeDefinition> landShapeDefinitions, NativeArray<bool> landShapeWaterMaps,
            float2 position, int landShapeAreaSum, int step)
        {
            for (int i = 0; i < landShapeDefinitions.Length; i++)
            {
                var landShape = landShapeDefinitions[i];
                if (!IsWater(landShapeWaterMaps, landShape, position, landShapeAreaSum, step))
                {
                    return false;
                }
            }

            return true;
        }


        /// <summary>
        /// Get is water of land shape
        /// </summary>
        /// <param name="landShapeWaterMaps"></param>
        /// <param name="shape"></param>
        /// <param name="position"></param>
        /// <param name="landShapeAreaSum"></param>
        /// <param name="step"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsWater(NativeArray<bool> landShapeWaterMaps, X_LandShapeDefinition shape,
            float2 position, int landShapeAreaSum, int step)
        {
            if (!GetPositionIndexInLandShape(shape, step, position, out var xyi)) return true;

            var startIndex = shape.AreaStartIndex;

            //increase the index to get global index
            var isWaterIndex = startIndex + xyi;

            //make sure index is inside array bounds
            if (isWaterIndex < 0 ||
                isWaterIndex >= landShapeAreaSum)
            {
                return true;
            }

            return landShapeWaterMaps[isWaterIndex];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="shape"></param>
        /// <param name="step"></param>
        /// <param name="position"></param>
        /// <param name="xyi"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool GetPositionIndexInLandShape(X_LandShapeDefinition shape, int step, float2 position, out int xyi)
        {
            var x = (int)math.round(position.x - shape.Bounds.xMin) / step;
            var y = (int)math.round(position.y - shape.Bounds.yMin) / step;

            if (x < 0 ||
                y < 0 ||
                x >= shape.WidthStep ||
                y >= shape.HeightStep)
            {
                xyi = -1;
                return false;
            }

            //get index within shape map
            xyi = X_MathUtils.ConvertTo1D(x, y, shape.WidthStep);

            //outside land shape area
            if (xyi < 0 ||
                xyi >= shape.AreaStep)
            {
                return false;
            }

            return true;
        }
    }
}