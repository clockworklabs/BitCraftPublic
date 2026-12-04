using BitCraft.Spacetime;
using System.Numerics;

namespace BitCraft
{
    public struct HexRaycastResult
    {
        public bool DidHit;
        public float DistanceToHit;
        public float DistanceToHitSeabed;
        public Vector3 HitPoint;
        public LargeHexTile HitTile;
        public HexDirection? SideHit;
        public bool HitWater;
        public float WaterLevel;
    }

    public static class HexTerrain
    {
        public static bool RaycastOnGrid(Vector2 start, Vector2 end, uint dimension, System.Func<SmallHexTile, SmallHexTile, bool> canTransition)
        {
            //For SmallHexTiles
            //Assumes tiles are circles (outer hex radius) and runs ray-circle intersection on rays that always originate inside circles
            if (start == end)
            {
                return true;
            }

            var startTile = SmallHexTile.FromPosition(start, dimension);
            var orig = start;
            var diff = end - start;
            var magnitude = diff.magnitude;
            var dir = diff / magnitude;
            double radius2 = HexMetrics.OuterRadius * HexMetrics.OuterRadius;
            double processedMagnitude = 0;
            var dimensionDesc = DimensionDescriptionState.Get(dimension);

            int i = 0;
            while (true)
            {
                if (i > 1000) //TODOn't Infinite loop safeguard
                {
                    throw new System.Exception("Infinite loop in raycast");
                }
                var center = startTile.ToCenterPositionVector2();

                //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
                // geometric solution
                var L = center - orig;
                var tca = Vector2.Dot(L, dir);
                // if (tca < 0) return false;
                var d = L.sqrMagnitude - tca * tca;
                // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
                var thc = Math.Sqrt(radius2 - d);

                //Solutions
                //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
                //float t0 = tca - thc; //This is always behind ray in our case
                var t1 = tca + thc;
                var max = t1 + 0.01f; //Ensure we're getting next tile

                SmallHexTile nextTile;
                var prevProcessedMagniture = processedMagnitude;
                processedMagnitude += max;
                if (processedMagnitude > magnitude)
                {
                    //There's a chance raycast ended on a different tile, but not far enough to be outside of the circle that we assumed this tile to be
                    if (TileRayIntersection(orig, orig + dir * HexMetrics.OuterRadius * 2, startTile, out var intersection) &&
                        prevProcessedMagniture + (intersection - orig).magnitude <= magnitude)
                    {
                        intersection += dir * 0.1f; //Ensure we're getting next tile
                        nextTile = SmallHexTile.FromPosition(intersection, dimension);
                        if (!Dimensions.IsInBounds(dimensionDesc, nextTile) ||
                            !canTransition(startTile, nextTile))
                        {
                            return false;
                        }
                    }
                    break;
                }

                orig = start + dir * processedMagnitude;
                nextTile = SmallHexTile.FromPosition(orig, dimension);

                if (!Dimensions.IsInBounds(dimensionDesc, nextTile))
                {
                    return false;
                }

                if (!canTransition(startTile, nextTile))
                {
                    return false;
                }
                startTile = nextTile;
                i++;
            }

            return true;
        }

        public static bool RaycastOnGrid(Vector2 start, Vector2 end, uint dimension, RaycastOnGridDelegate<SmallHexTile> canTransition)
        {
            //For SmallHexTiles
            //Assumes tiles are circles (outer hex radius) and runs ray-circle intersection on rays that always originate inside circles
            if (start == end)
            {
                return true;
            }

            var startTile = SmallHexTile.FromPosition(start, dimension);
            var orig = start;
            var diff = end - start;
            var magnitude = diff.magnitude;
            var dir = diff / magnitude;
            double radius2 = HexMetrics.OuterRadius * HexMetrics.OuterRadius;
            double processedMagnitude = 0;
            var dimensionDesc = DimensionDescriptionState.Get(dimension);

            int i = 0;
            while (true)
            {
                if (i > 1000) //TODOn't Infinite loop safeguard
                {
                    throw new System.Exception("Infinite loop in raycast");
                }
                var center = startTile.ToCenterPositionVector2();

                //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
                // geometric solution
                var L = center - orig;
                var tca = Vector2.Dot(L, dir);
                // if (tca < 0) return false;
                var d = L.sqrMagnitude - tca * tca;
                // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
                var thc = Math.Sqrt(radius2 - d);

                //Solutions
                //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
                //float t0 = tca - thc; //This is always behind ray in our case
                var t1 = tca + thc;
                var max = t1 + 0.01f; //Ensure we're getting next tile

                SmallHexTile nextTile;
                var prevProcessedMagniture = processedMagnitude;
                processedMagnitude += max;
                if (processedMagnitude > magnitude)
                {
                    //There's a chance raycast ended on a different tile, but not far enough to be outside of the circle that we assumed this tile to be
                    if (TileRayIntersection(orig, orig + dir * HexMetrics.OuterRadius * 2, startTile, out var intersection) &&
                        prevProcessedMagniture + (intersection - orig).magnitude <= magnitude)
                    {
                        var origToPass = orig - dir * 0.1f; //intersection might be VERY close to origin, so we offset it
                        intersection += dir * 0.1f; //Ensure we're getting next tile
                        nextTile = SmallHexTile.FromPosition(intersection, dimension);
                        if (!Dimensions.IsInBounds(dimensionDesc, nextTile) ||
                            !canTransition(startTile, nextTile, origToPass, intersection))
                        {
                            return false;
                        }
                    }
                    break;
                }

                orig = start + dir * processedMagnitude;
                nextTile = SmallHexTile.FromPosition(orig, dimension);

                if (!Dimensions.IsInBounds(dimensionDesc, nextTile))
                {
                    return false;
                }

                var prevOrig = start + dir * prevProcessedMagniture;
                if (!canTransition(startTile, nextTile, prevOrig, orig))
                {
                    return false;
                }
                startTile = nextTile;
                i++;
            }

            return true;
        }

        public delegate bool RaycastOnGridDelegate<T>(T startTile, T endTile, Vector2 startPosition, Vector2 endPosition) where T : struct;
        public static bool RaycastOnLargeGrid(Vector2 start, Vector2 end, uint dimension, RaycastOnGridDelegate<LargeHexTile> canTransition)
        {
            //For LargeHexTiles
            //Assumes tiles are circles (outer hex radius) and runs ray-circle intersection on rays that always originate inside circles
            if (start == end)
            {
                return true;
            }

            var startTile = LargeHexTile.FromPosition(start, dimension);
            var orig = start;
            var diff = end - start;
            var magnitude = diff.magnitude;
            var dir = diff / magnitude;
            double radius2 = HexMetrics.TerrainOuterRadius * HexMetrics.TerrainOuterRadius;
            double processedMagnitude = 0;
            var dimensionDesc = DimensionDescriptionState.Get(dimension);

            int i = 0;
            while (true)
            {
                if (i > 1000) //TODOn't Infinite loop safeguard
                {
                    throw new System.Exception("Infinite loop in LHT raycast");
                }
                var center = startTile.ToCenterPosition2();

                //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
                // geometric solution
                var L = center - orig;
                var tca = Vector2.Dot(L, dir);
                // if (tca < 0) return false;
                var d = L.sqrMagnitude - tca * tca;
                // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
                var thc = Math.Sqrt(radius2 - d);

                //Solutions
                //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
                //float t0 = tca - thc; //This is always behind ray in our case
                var t1 = tca + thc;
                var max = t1 + 0.01f; //Ensure we're getting next tile

                LargeHexTile nextTile;
                var prevProcessedMagniture = processedMagnitude;
                processedMagnitude += max;
                if (processedMagnitude > magnitude)
                {
                    //There's a chance raycast ended on a different tile, but not far enough to be outside of the circle that we assumed this tile to be
                    if (LargeTileRayIntersection(orig, orig + dir * HexMetrics.TerrainOuterRadius * 2, startTile, out var intersection) &&
                        prevProcessedMagniture + (intersection - orig).magnitude <= magnitude)
                    {
                        var origToPass = orig - dir * 0.1f; //intersection might be VERY close to origin, so we offset it
                        intersection += dir * 0.1f; //Ensure we're getting next tile
                        nextTile = LargeHexTile.FromPosition(intersection, dimension);
                        if (!Dimensions.IsInBounds(dimensionDesc, nextTile.CenterTile) ||
                            !canTransition(startTile, nextTile, origToPass, intersection))
                        {
                            return false;
                        }
                    }
                    break;
                }

                orig = start + dir * processedMagnitude;
                nextTile = LargeHexTile.FromPosition(orig, dimension);

                if (!Dimensions.IsInBounds(dimensionDesc, nextTile))
                {
                    return false;
                }

                var prevOrig = start + dir * prevProcessedMagniture;
                if (!canTransition(startTile, nextTile, prevOrig, orig))
                {
                    return false;
                }

                startTile = nextTile;
                i++;
            }

            return true;
        }

        public static bool CircleCastOnGrid(Vector2 start, Vector2 end, uint dimension, float radius, System.Func<SmallHexTile, SmallHexTile, bool> canTransition)
        {
            //For SmallHexTiles
            //Gets one tangent of circle and walks towards the other tangent in increments of HexMetrics.InnerRadius
            if (start == end)
            {
                return true;
            }
            var dir = (end - start).normalized;
            Vector2 normal = new(dir.y, -dir.x);
            double curTangentOffset = -radius;

            if (!RaycastOnGrid(start, end + dir * radius, dimension, canTransition)) //Ensure we process center of circlecast. Most invalid cases will fail here
            {
                //Note that we're using end + dir * radius to ensure we can't get too close to buildings / cliffs by walking straight at them
                return false;
            }

            //To make sure circlecast can handle most edge cases we should start all raycasts on the same tile
            //Any rays that are supposed to start outside of that tile will be moved to the edge and expanded to the full range in a second raycast
            //Raycasts would end up looking something like this:
            //          +-------
            //        /
            //start +----------- end
            //        \
            //          +-------
            Vector2 minPoint = TileRayIntersection(start, -normal);
            Vector2 maxPoint = TileRayIntersection(start, normal);
            double minDistance = -(minPoint - start).magnitude + 0.01;
            double maxDistance = (maxPoint - start).magnitude - 0.01;
            (minDistance, maxDistance) = (Math.Min(minDistance, maxDistance), Math.Max(minDistance, maxDistance));
            const double RAYCAST_EXPANSION_DISTANCE = 1; //Distance over which raycasts that should start outside of current tile expand to their full width
            double circleCastDistance = (end - start).magnitude;

            System.Func<double, bool> raycastSegment = (double curTangentOffset) =>
            {
                var curTangent = normal * curTangentOffset;
                if (curTangentOffset < minDistance || curTangentOffset > maxDistance) //Modify raycast to start inside start tile
                {
                    var clampedOffset = Math.Clamp(curTangentOffset, minDistance, maxDistance);
                    var clampedTangent = normal * clampedOffset;
                    if (circleCastDistance > RAYCAST_EXPANSION_DISTANCE) //Long raycast should be broken into 2 
                    {
                        var raycastExpansionPoint = start + (end - start).normalized * RAYCAST_EXPANSION_DISTANCE + curTangent;
                        if (!RaycastOnGrid(start + clampedTangent, raycastExpansionPoint, dimension, canTransition) ||
                            !RaycastOnGrid(raycastExpansionPoint, end + curTangent, dimension, canTransition))
                        {
                            return false;
                        }
                    }
                    else if (!RaycastOnGrid(start + clampedTangent, end + curTangent, dimension, canTransition)) //Short raycast
                    {
                        return false;
                    }
                }
                else if (!RaycastOnGrid(start + curTangent, end + curTangent, dimension, canTransition)) //Normal raycast
                {
                    return false;
                }

                return true;
            };

            do
            {
                var curTangent = normal * curTangentOffset;
                if (!raycastSegment(curTangentOffset))
                {
                    return false;
                }

                curTangentOffset += HexMetrics.InnerRadius - 0.01f; //Sub a small number to make sure we don't miss any tiles on accident
                if (curTangentOffset >= radius)
                {
                    curTangent = normal * radius;
                    return raycastSegment(radius);
                }
            }
            while (true);
        }

        public static bool CircleCastOnLargeGrid(Vector2 start, Vector2 end, uint dimension, float radius, RaycastOnGridDelegate<LargeHexTile> canTransition)
        {
            //For LargeHexTiles
            //Gets one tangent of circle and walks towards the other tangent in increments of HexMetrics.InnerRadius
            if (start == end)
            {
                return true;
            }
            var dir = (end - start).normalized;
            Vector2 normal = new(dir.y, -dir.x);
            double curTangentOffset = -radius;

            if (!RaycastOnLargeGrid(start, end + dir * radius, dimension, canTransition)) //Ensure we process center of circlecast. Most invalid cases will fail here
            {
                //Note that we're using end + dir * radius to ensure we can't get too close to buildings / cliffs by walking straight at them
                return false;
            }

            //To make sure circlecast can handle most edge cases we should start all raycasts on the same tile
            //Any rays that are supposed to start outside of that tile will be moved to the edge and expanded to the full range in a second raycast
            //Raycasts would end up looking something like this:
            //          +-------
            //        /
            //start +----------- end
            //        \
            //          +-------
            var startTile = LargeHexTile.FromPosition(start, dimension);
            LargeTileRayIntersection(start, -normal, startTile, out Vector2 minPoint);
            LargeTileRayIntersection(start, normal, startTile, out Vector2 maxPoint);
            var minDistance = -(minPoint - start).magnitude + 0.01;
            var maxDistance = (maxPoint - start).magnitude - 0.01;
            (minDistance, maxDistance) = (Math.Min(minDistance, maxDistance), Math.Max(minDistance, maxDistance));
            const double RAYCAST_EXPANSION_DISTANCE = 1; //Distance over which raycasts that should start outside of current tile expand to their full width
            double circleCastDistance = (end - start).magnitude;

            System.Func<double, bool> raycastSegment = (double curTangentOffset) =>
            {
                var curTangent = normal * curTangentOffset;
                if (curTangentOffset < minDistance || curTangentOffset > maxDistance) //Modify raycast to start inside start tile
                {
                    var clampedOffset = Math.Clamp(curTangentOffset, minDistance, maxDistance);
                    var clampedTangent = normal * clampedOffset;
                    if (circleCastDistance > RAYCAST_EXPANSION_DISTANCE) //Long raycast should be broken into 2 
                    {
                        var raycastExpansionPoint = start + (end - start).normalized * RAYCAST_EXPANSION_DISTANCE + curTangent;
                        if (!RaycastOnLargeGrid(start + clampedTangent, raycastExpansionPoint, dimension, canTransition) ||
                            !RaycastOnLargeGrid(raycastExpansionPoint, end + curTangent, dimension, canTransition))
                        {
                            return false;
                        }
                    }
                    else if (!RaycastOnLargeGrid(start + clampedTangent, end + curTangent, dimension, canTransition)) //Short raycast
                    {
                        return false;
                    }
                }
                else if (!RaycastOnLargeGrid(start + curTangent, end + curTangent, dimension, canTransition)) //Normal raycast
                {
                    return false;
                }

                return true;
            };

            do
            {
                var curTangent = normal * curTangentOffset;
                if (!raycastSegment(curTangentOffset))
                {
                    return false;
                }

                curTangentOffset += HexMetrics.InnerRadius - 0.01f; //Sub a small number to make sure we don't miss any tiles on accident
                if (curTangentOffset >= radius)
                {
                    curTangent = normal * radius;
                    return raycastSegment(radius);
                }
            }
            while (true);
        }

        public static Vector2 TileRayIntersection(Vector2 start, Vector2 direction)
        {
            //For SmallHexTiles
            const double tileW = HexMetrics.InnerRadius;
            const double tileH = HexMetrics.OuterRadius;

            var tileCenter = SmallHexTile.FromPosition(start, 0).ToCenterPositionVector2();
            var _hexVertDirectionMultipliers = HexMetrics.VertPointyDirectionMultipliers2D;
            var v0 = tileCenter + new Vector2(_hexVertDirectionMultipliers[0].x * tileW, _hexVertDirectionMultipliers[0].y * tileH);
            var v1 = tileCenter + new Vector2(_hexVertDirectionMultipliers[1].x * tileW, _hexVertDirectionMultipliers[1].y * tileH);
            var v2 = tileCenter + new Vector2(_hexVertDirectionMultipliers[2].x * tileW, _hexVertDirectionMultipliers[2].y * tileH);
            var v3 = tileCenter + new Vector2(_hexVertDirectionMultipliers[3].x * tileW, _hexVertDirectionMultipliers[3].y * tileH);
            var v4 = tileCenter + new Vector2(_hexVertDirectionMultipliers[4].x * tileW, _hexVertDirectionMultipliers[4].y * tileH);
            var v5 = tileCenter + new Vector2(_hexVertDirectionMultipliers[5].x * tileW, _hexVertDirectionMultipliers[5].y * tileH);

            var end = start + direction * 100;
            Vector2 r;
            if (MathUtil.LineSegmentIntersection(start, end, v0, v1, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v1, v2, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v2, v3, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v3, v4, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v4, v5, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v5, v0, out r)) { return r; }

            //start is right on the edge of tile and failed to detect intersection points. sub a bit of direction to make it be inside the tile
            start -= direction.normalized * 0.1f;
            if (MathUtil.LineSegmentIntersection(start, end, v0, v1, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v1, v2, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v2, v3, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v3, v4, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v4, v5, out r)) { return r; }
            if (MathUtil.LineSegmentIntersection(start, end, v5, v0, out r)) { return r; }

            throw new System.Exception("No intersection: inputs are probably wrong"); //???
        }

        public static bool TileRayIntersection(Vector2 start, Vector2 end, SmallHexTile startTile, out Vector2 intersectionPoint)
        {
            //For SmallHexTiles
            var tileCenter = startTile.ToCenterPositionVector2();
            return MathUtil.HexTileRayIntersection(start, end, tileCenter, HexMetrics.InnerRadius, HexMetrics.OuterRadius, out intersectionPoint);
        }

        public static bool LargeTileRayIntersection(Vector2 start, Vector2 end, LargeHexTile startTile, out Vector2 intersectionPoint)
        {
            //For LargeHexTiles
            var tileCenter = startTile.ToCenterPosition2();
            return MathUtil.HexTileRayIntersection(start, end, tileCenter, HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius, out intersectionPoint);
        }

        public static (Vector2 point, double distance) NearestPointToLargeHexTileEdge(Vector2 p, LargeHexTile tile)
        {
            return MathUtil.NearestPointToHexTileEdge(p, tile.ToCenterPosition2(), HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius);
        }

        public static bool IsSlantedCorner(SmallHexTile coordinates)
        {
            if (coordinates.Coordinates.IsCorner())
            {
                var terrainCoordinates = coordinates.TerrainCoordinates();
                TerrainChunks.TryGetElevation(terrainCoordinates.Item1, out int elevation1);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item2, out int elevation2);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item3, out int elevation3);
                return elevation1 != elevation2 || elevation1 != elevation3;
            }

            return false;
        }
    }
}