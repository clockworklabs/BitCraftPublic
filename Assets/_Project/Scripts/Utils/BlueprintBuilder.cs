#if !BITCRAFT_PRODUCTION
#define ENABLE_BLUEPRINTS
#endif

using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;
using System.IO;
using System.Linq;
using static BlueprintManager;

namespace BitCraft
{
    static class BlueprintBuilder
    {
#if ENABLE_BLUEPRINTS
        private static List<FloatHexTile> Corners = new List<FloatHexTile>();
        public static LargeHexTile? CenterTile;
#endif



        public static bool AddCorner(FloatHexTile corner)
        {
#if ENABLE_BLUEPRINTS
            Corners.Add(corner);
            if (!ValidatePolygonIntersections(GetCornerPos()))
            {
                Debug.LogError("Can't add corner - it creates an invalid polygon (either edges are overlapping or corners are too close to each other)");
                Corners.RemoveAt(Corners.Count - 1);
                return false;
            }
            return true;
#else
            return false;
#endif
        }

        public static bool SetCorner(int index, FloatHexTile corner)
        {
#if ENABLE_BLUEPRINTS
            var old = Corners[index];
            Corners[index] = corner; //It's ok if this throws an exception
            if (!ValidatePolygonIntersections(GetCornerPos()))
            {
                Debug.LogError("Can't set corner - it creates an invalid polygon (either edges are overlapping or corners are too close to each other)");
                Corners[index] = old;
                return false;
            }
            return true;
#else
            return false;
#endif
        }

        public static bool InsertCorner(int index, FloatHexTile corner)
        {
#if ENABLE_BLUEPRINTS
            Corners.Insert(index, corner); //It's ok if this throws an exception
            if (!ValidatePolygonIntersections(GetCornerPos()))
            {
                Debug.LogError("Can't insert corner - it creates an invalid polygon (either edges are overlapping or corners are too close to each other)");
                Corners.RemoveAt(index);
                return false;
            }
            return true;
#else
            return false;
#endif
        }

        public static bool RemoveCorner(int index)
        {
#if ENABLE_BLUEPRINTS
            var old = Corners[index];
            Corners.RemoveAt(index); //It's ok if this throws an exception
            if (Corners.Count > 0 && !ValidatePolygonIntersections(GetCornerPos()))
            {
                Debug.LogError("Can't remove corner - it creates an invalid polygon (either edges are overlapping or corners are too close to each other)");
                Corners.Insert(index, old);
                return false;
            }
            return true;
#else
            return false;
#endif
        }

        public static void ClearCorners()
        {
#if ENABLE_BLUEPRINTS
            Corners.Clear();
#endif
        }

        public static int CornerCount()
        {
#if ENABLE_BLUEPRINTS
            return Corners.Count;
#else
            return 0;
#endif
        }

        public static List<FloatHexTile> GetCornerCopies()
        {
#if ENABLE_BLUEPRINTS
            return Corners.Clone();
#else
            return new List<FloatHexTile>(0);
#endif
        }

#if ENABLE_BLUEPRINTS
        private static List<Vector2> GetCornerPos()
        {
            var cornerPos = new List<Vector2>(Corners.Count);
            foreach (var c in Corners)
            {
                cornerPos.Add(c.ToCenterPositionVector2());
            }
            return cornerPos;
        }

        private static bool ValidatePolygonIntersections(List<Vector2> corners)
        {
            var c = corners.Count;
            if (c < 2)
            {
                return true;
            }

            //Moke sure no two corners are too close to each other
            for (int i = 1; i < c; i++)
            {
                var i1 = corners[i];
                for (int j = 0; j < i; j++)
                {
                    var j1 = corners[j];
                    if ((i1 - j1).sqrMagnitude < 3)
                    {
                        return false;
                    }
                }
            }

            //Makes sure polygon edges don't self-intersect
            for (int i = 2; i < c; i++)
            {
                var i1 = corners[i - 1];
                var i2 = corners[i];
                for (int j = 1; j < i - 1; j++)
                {
                    var j1 = corners[j - 1];
                    var j2 = corners[j];
                    if (MathUtil.LineSegmentIntersection(i1, i2, j1, j2, out var _))
                    {
                        return false;
                    }
                }
            }

            //Check connection from final corner to first corner
            {
                var i1 = corners[0];
                var i2 = corners[^1];
                for (int j = 2; j < c - 1; j++)
                {
                    var j1 = corners[j - 1];
                    var j2 = corners[j];
                    if (MathUtil.LineSegmentIntersection(i1, i2, j1, j2, out var _))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static List<SmallHexTile> GetSmallFootprint(List<Vector2> cornerPos)
        {
            Debug.Assert(ValidatePolygonIntersections(cornerPos));

            if (Corners.Count == 0)
            {
                return new List<SmallHexTile>(0);
            }

            var dimension = Corners[0].Dimension;
            List<SmallHexTile> r = new List<SmallHexTile>(128);

            void raycast(Vector2 p1, Vector2 p2)
            {
                p2 += (p2 - p1).normalized * 0.01f; //Extend raycast a bit in case corner is right on the edge of two tiles
                HexTerrain.RaycastOnGrid(p1, p2, dimension, (start, next) =>
                {
                    r.Add(next);
                    return true;
                });
            }
            for (int i = 0; i < Corners.Count - 1; i++)
            {
                r.Add(Corners[i].ParentSmallTile);
                raycast(cornerPos[i], cornerPos[i + 1]);
            }
            r.Add(Corners[^1].ParentSmallTile);
            raycast(cornerPos[^1], cornerPos[0]);
            r = r.Distinct().ToList();

            //We now have a perimiter of the polygon and need to flood-fill it. The problem is said perimiter can have more than one holes (if two corners are close to each other).
            //To get around that we first triangulate polygon and then use center of each triangle as a starting point of flood fill
            var triangles = MathUtil.TriangulatePolygon_EarClipping(cornerPos);
            foreach (var t in triangles)
            {
                SmallHexTile.FloodFillWithinPerimiter(r, SmallHexTile.FromPosition((t.Item1 + t.Item2 + t.Item3) / 3, dimension));
            }

            return r;
        }

        private static List<LargeHexTile> GetLargeFootprint(List<Vector2> cornerPos)
        {
            Debug.Assert(ValidatePolygonIntersections(cornerPos));

            if (Corners.Count == 0)
            {
                return new List<LargeHexTile>(0);
            }

            var dimension = Corners[0].Dimension;
            List<LargeHexTile> r = new List<LargeHexTile>(32);

            void raycast(Vector2 p1, Vector2 p2)
            {
                p2 += (p2 - p1).normalized * -0.01f; //Extend raycast a bit in case corner is right on the edge of two tiles
                HexTerrain.RaycastOnLargeGrid(p1, p2, dimension, (start, next, p1, p2) =>
                {
                    r.Add(next);
                    return true;
                });
            }
            for (int i = 0; i < Corners.Count - 1; i++)
            {
                r.Add(Corners[i].ParentLargeTile);
                raycast(cornerPos[i], cornerPos[i + 1]);
            }
            r.Add(Corners[^1].ParentLargeTile);
            raycast(cornerPos[^1], cornerPos[0]);
            r = r.Distinct().ToList();

            //We now have a perimiter of the polygon and need to flood-fill it. The problem is said perimiter can have more than one holes (if two corners are close to each other).
            //To get around that we first triangulate polygon and then use center of each triangle as a starting point of flood fill
            var triangles = MathUtil.TriangulatePolygon_EarClipping(cornerPos);
            foreach (var t in triangles)
            {
                LargeHexTile.FloodFillWithinPerimiter(r, LargeHexTile.FromPosition((t.Item1 + t.Item2 + t.Item3) / 3, dimension));
            }

            return r;
        }

        private static void ValidatePolygonForBlueprint()
        {
            //Validates that all corners lie within our subscription range
            if (SubscriptionQueries.IsWaitingOnSubscriptionUpdate)
            {
                throw new Exception("Please wait for STDB subscriptions to finish updating");
            }

            var centerChunk = SubscriptionQueries.CurrentChunkCoords;
            for (int i = 0; i < Corners.Count; i++)
            {
                var c = Corners[i];
                var diff = c.ChunkCoordinates - centerChunk;
                if (Mathf.Abs(diff.X) > 1 || Mathf.Abs(diff.Z) > 1)
                {
                    throw new Exception($"One of the corners is outside of STDB subscription range. Corner index ${i} ({c})");
                }
            }
        }
#endif

        public static List<SmallHexTile> GetSmallFootprint()
        {
#if ENABLE_BLUEPRINTS
            return GetSmallFootprint(GetCornerPos());
#else
            return new List<SmallHexTile>(0);
#endif
        }

        public static List<LargeHexTile> GetLargeFootprint()
        {
#if ENABLE_BLUEPRINTS
            return GetLargeFootprint(GetCornerPos());
#else
            return new List<LargeHexTile>(0);
#endif
        }

        public static Blueprint CreateBlueprint(BlueprintSettings settings)
        {
#if ENABLE_BLUEPRINTS
            if (!settings.HasLargeGrid && !settings.HasSmallGrid)
            {
                throw new Exception("Blueprint must have at least one filter enabled");
            }

            ValidatePolygonForBlueprint();

            var cornerPos = GetCornerPos();
            var footprintSmall = GetSmallFootprint(cornerPos);
            var footprintLarge = GetLargeFootprint(cornerPos);
            LargeHexTile centerLarge;
            SmallHexTile centerSmall;
            if (CenterTile.HasValue)
            {
                centerLarge = CenterTile.Value;
                centerSmall = centerLarge.CenterTile;
            }
            else
            {
                var centerPos = new Vector2(cornerPos.Average(a => a.x), cornerPos.Average(a => a.y));
                centerLarge = LargeHexTile.FromPosition(centerPos, Corners[0].Dimension);
                if (settings.HasLargeGrid)
                {
                    centerSmall = centerLarge.CenterTile;
                }
                else
                {
                    centerSmall = SmallHexTile.FromPosition(centerPos, Corners[0].Dimension);
                }
            }

            Blueprint r = new Blueprint();
            r.OriginalPosition = centerLarge.ToOffsetCoordinates();
            r.Settings = settings;
            //r.AreaLargeTiles = new List<Blueprint.OffsetCoordinatesNoDimension>(footprintLarge.Count);
            r.AreaSmallTiles = new List<Blueprint.OffsetCoordinatesNoDimension>(footprintSmall.Count);
            r.Terrain = new List<Blueprint.TerrainInfo>(footprintLarge.Count);
            r.Buildings = new List<Blueprint.BlueprintBuilding>(footprintSmall.Count / 2);
            r.Resources = new List<Blueprint.BlueprintResource>(footprintSmall.Count / 2);
            r.Pavement = new List<Blueprint.BlueprintPaving>(footprintSmall.Count / 2);

            r.PreviewSmallTiles = new List<Blueprint.OffsetCoordinatesNoDimension>(footprintSmall.Count / 2);
            r.PreviewLargeTiles = new List<Blueprint.OffsetCoordinatesNoDimension>(footprintLarge.Count);

            if (!TerrainChunks.ElevationAndWaterLevelInt(centerLarge, out int centerElevation, out int centerWaterLevel))
            {
                throw new Exception("Failed to get data for " + centerLarge);
            }
            var elevationOffset = Mathf.Max(centerElevation, centerWaterLevel);

            foreach (var largeTile in footprintLarge)
            {
                //r.AreaLargeTiles.Add((largeTile - centerLarge).ToOffsetCoordinates());

                if (settings.IncludeTerrain)
                {
                    if (!TerrainChunks.ElevationAndWaterLevelInt(largeTile, out int elevation, out int waterLevel))
                    {
                        throw new Exception("Failed to get data for " + largeTile);
                    }
                    r.Terrain.Add(new Blueprint.TerrainInfo()
                    {
                        Coordinates = (largeTile - centerLarge).ToOffsetCoordinates(),
                        Elevation = (short)(elevation - elevationOffset),
                        WaterLevel = (short)(waterLevel - elevationOffset),
                    });
                    r.PreviewLargeTiles.Add((largeTile - centerLarge).ToOffsetCoordinates());
                }
            }

            bool hasSmallTiles = settings.HasSmallGrid;
            foreach (var smallTile in footprintSmall)
            {
                r.AreaSmallTiles.Add((smallTile - centerSmall).ToOffsetCoordinates());

                var entityIds = LocationState.EntityIdsOnTile(smallTile);
                foreach (var entityId in entityIds)
                {
                    if (settings.IncludeBuildings && BuildingState.TryGet(entityId, out var building))
                    {
                        r.Buildings.Add(new Blueprint.BlueprintBuilding()
                        {
                            Coordinates = (smallTile - centerSmall).ToOffsetCoordinates(),
                            BuildingDescId = building.BuildingDescriptionId,
                            Direction = building.DirectionIndex,
                        });
                    }
                    else if (settings.IncludeResources && ResourceState.TryGet(entityId, out var resource))
                    {
                        r.Resources.Add(new Blueprint.BlueprintResource()
                        {
                            Coordinates = (smallTile - centerSmall).ToOffsetCoordinates(),
                            ResourceDescId = resource.ResourceId,
                            Direction = resource.DirectionIndex,
                        });
                    }
                    else if (settings.IncludePavement && PavedTileState.TryGet(entityId, out var paving))
                    {
                        r.Pavement.Add(new Blueprint.BlueprintPaving()
                        {
                            Coordinates = (smallTile - centerSmall).ToOffsetCoordinates(),
                            PavingDescId = paving.TileTypeId,
                        });
                    }
                }

                if (hasSmallTiles && FootprintTileState.TryGetFootprintsOnLocation(smallTile, out var footprints) &&
                    footprints.Any(a => a.FootprintType == FootprintType.Hitbox || a.FootprintType == FootprintType.Walkable))
                {
                    r.PreviewSmallTiles.Add((smallTile - centerSmall).ToOffsetCoordinates());
                }
            }

            if (r.Terrain.Count + r.Buildings.Count + r.Resources.Count + r.Pavement.Count == 0)
            {
                throw new Exception("Blueprint can't be empty");
            }

            if (hasSmallTiles && r.PreviewSmallTiles.Count == 0)
            {
                r.PreviewSmallTiles.AddRange(r.Buildings.Select(a => a.Coordinates));
                r.PreviewSmallTiles.AddRange(r.Resources.Select(a => a.Coordinates));
                if (r.PreviewSmallTiles.Count == 0)
                {
                    r.PreviewSmallTiles.AddRange(r.Pavement.Select(a => a.Coordinates));
                }
            }

            return r;
#else
            return null;
#endif
        }
    }
}