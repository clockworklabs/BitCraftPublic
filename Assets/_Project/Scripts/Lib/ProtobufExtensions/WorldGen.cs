using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.WorldGeneration_4_0;
using BitCraft.WorldGeneration_4_0.Shapes;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class WorldGenWorldDefinition
    {

        public WorldGenWorldDefinition(WorldDefinition val, bool debug)
        {
#if UNITY_EDITOR
            Size = val.Size;
            LandCurve = val.LandCurve;
            NoiseInfluence = val.NoiseInfluence;
            SeaLevel = val.SeaLevel;
            WorldMap = val.WorldMap;
            BiomesMap = val.BiomesMap;
            MountainsMap = val.MountainsMap;
            ResourcesMap = val;
            
            if (val.BuildingsMap.Count > 0)
            {
                var computeBuildings = false;
                for (int i = 0, n = val.BuildingsMap.Count; i < n; i++)
                {
                    var building = val.BuildingsMap.GetBuilding(i);
                    if (building.BiomesCount > 0)
                    {
                        computeBuildings = true;
                        break;
                    }
                }

                if (computeBuildings)
                {
                    GameObject buildingDebugParent = null;
                    if (debug)
                    {
                        buildingDebugParent = new GameObject("BuildingDebug");
                    }

                    BuildingsMap = new WorldGenBuildingsMapDefinition() { Buildings = new List<WorldGenBuildingDetails>() };
                    X_WorldGeneration.UpdateSharedWorld(val);
                    var genParams = X_WorldGenerator.DefaultWorldGenParameters;
                    // genParams.SetFilterCode(X_WorldGenFilterCode.BuildingsOnly);
                    var worldGenInfo = X_WorldGeneration.SharedWorld;
                    X_WorldGeneration.Instance.GenerateWorld(worldGenInfo, genParams,
                        () =>
                        {
                            ComputeBuildingsCallback(worldGenInfo, debug, buildingDebugParent);
                        });
                }
            }
            else
            {
                BuildingsMap = new WorldGenBuildingsMapDefinition() { Buildings = new List<WorldGenBuildingDetails>() };
            }

#endif
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="worldGenInfo"></param>
        /// <param name="debug"></param>
        /// <param name="buildingDebugParent"></param>
        private void ComputeBuildingsCallback(X_WorldGenInfo worldGenInfo, bool debug, GameObject buildingDebugParent)
        {
            for (int i = 0, n = worldGenInfo.EntityWidthDepth; i < n; i++)
            {
                var node = worldGenInfo.EntityNodes[i];
                if (!node.HasBuilding)
                {
                    continue;
                }

                var id = 0;
                if (worldGenInfo.BuildingDatas.TryGetValue(node.BuildingDataId, out var buildingData) &&
                    buildingData.IsCenter)
                {
                    id = worldGenInfo.Buildings[buildingData.BuildingDefId].BuildingDetails.Id;
                }

                BuildingsMap.Buildings.Add(new WorldGenBuildingDetails
                {
                    Index = i,
                    Id = id,
                    Direction = (int)buildingData.Direction
                });

                if (id > 0)
                {
                    if (debug)
                    {
                        var go = new GameObject(id.ToString())
                        {
                            transform =
                            {
                                parent = buildingDebugParent.transform,
                                position = node.Coordinates.ToCenterPosition()
                            }
                        };
                        var sc = go.AddComponent<SphereCollider>();
                        sc.radius = 200;
                    }
                }
            }
        }
    }


    public partial class WorldGenNoiseSpecs
    {
        public WorldGenNoiseSpecs(NoiseDetails val)
        {
            Seed = val.Seed;
            Scale = val.Scale;
            Octaves = val.Octaves;
            Persistance = val.Persistance;
            Lacunarity = val.Lacunarity;
        }
    }

    public partial class WorldGenAnimationCurve
    {
        public static implicit operator WorldGenAnimationCurve(UnityEngine.AnimationCurve val)
        {
            var r = new WorldGenAnimationCurve() { Keyframes = new List<WorldGenAnimationCurveKeyframe>() };
            foreach (var k in val.keys)
            {
                r.Keyframes.Add(k);
            }

            return r;
        }
    }

    public partial class WorldGenAnimationCurveKeyframe
    {
        public static implicit operator WorldGenAnimationCurveKeyframe(UnityEngine.Keyframe val)
        {
            var r = new WorldGenAnimationCurveKeyframe()
            {
                Time = val.time,
                Value = val.value,
                InTangent = val.inTangent,
                OutTangent = val.outTangent
            };
            return r;
        }
    }

    public partial class WorldGenVector2
    {
        public static implicit operator WorldGenVector2(Vector2 val)
        {
            var r = new WorldGenVector2()
            {
                X = val.x,
                Y = val.y,
            };
            return r;
        }
    }

    public partial class WorldGenVector2Int
    {
        public static implicit operator WorldGenVector2Int(Vector2Int val)
        {
            var r = new WorldGenVector2Int()
            {
                X = val.x,
                Y = val.y,
            };
            return r;
        }
    }

    public partial class WorldGenRectInt
    {
        public static implicit operator WorldGenRectInt(RectInt val)
        {
            var r = new WorldGenRectInt()
            {
                X = val.x,
                Y = val.y,
                Width = val.width,
                Height = val.height,
            };
            return r;
        }
    }


    public partial class WorldGenWorldMapDefinition
    {
        public static implicit operator WorldGenWorldMapDefinition(WorldMapDefinition val)
        {
            var r = new WorldGenWorldMapDefinition()
            {
                DebugStep = val.DebugStep,
                Shapes = new List<WorldGenLandShapeDefinition>()
            };
            foreach (var s in val.Shapes)
            {
                r.Shapes.Add(s);
            }

            return r;
        }
    }

    public partial class WorldGenLandShapeDefinition
    {
        public static implicit operator WorldGenLandShapeDefinition(LandShapeDefinition val)
        {
            var r = new WorldGenLandShapeDefinition()
            {
                NoiseSpecs = new WorldGenNoiseSpecs(val.Noise),
                Bounds = val.Bounds,
                LandThreshold = val.LandThreshold,
            };
            return r;
        }
    }

    public partial class WorldGenBiomesMapDefinition
    {
        public static implicit operator WorldGenBiomesMapDefinition(BitCraft.WorldGeneration_4_0.Biomes.BiomesMapDefinition val)
        {
            var dest = new List<byte>(val.Values);
            var r = new WorldGenBiomesMapDefinition()
            {
                Biomes = new List<WorldGenBiomeDefinition>(),
                Values = dest,
            };
            foreach (var b in val.Biomes)
            {
                r.Biomes.Add(b);
            }

            return r;
        }
    }

    public partial class WorldGenBiomeDefinition
    {
        public static implicit operator WorldGenBiomeDefinition(BitCraft.WorldGeneration_4_0.Biomes.BiomeDefinition val)
        {
            var r = new WorldGenBiomeDefinition()
            {
                DistanceToSeaCurve = val.DistanceToSeaCurve,
                DistanceToBiomesCurve = val.DistanceToBiomesCurve,
                TransitionLength = val.TransitionLength,
                NoiseSeaMultiplier = val.NoiseSeaMultiplier,
                NoiseBasedElevationLayers = new List<WorldGenNoiseBasedElevationLayer>(),
                MaxLakeDepth = val.MaxLakeDepth,
                Terracing = val.Terracing,
                GrassDensity = val.GrassDensity,
                LakeNoiseSpecs = new WorldGenNoiseSpecs(val.LakeNoise),
                LakeNoiseThreshold = val.LakeNoiseThreshold,
                LakeDepthMultiplier = val.LakeDepthMultiplier,
                LakeDepthSmoothing = val.LakeDepthSmoothing,
                LakeSeaBarriers = val.LakeSeaBarriers,
                RiverGenerationSettings = val.RiverGenerationSettings,
            };

            if (val.NoiseBasedElevationLayers == null)
            {
                return r;
            }

            foreach (var layer in val.NoiseBasedElevationLayers)
            {
                r.NoiseBasedElevationLayers.Add(new WorldGenNoiseBasedElevationLayer
                {
                    BlendingMode = (WorldGenNoiseBasedElevationLayerBlendingMode)layer.BlendingMode,
                    Noise = new WorldGenNoiseSpecs(layer.Noise),
                    Range = layer.Range,
                    Threshold = layer.Threshold
                });
            }

            return r;
        }
    }

    public partial class WorldGenMountainsMapDefinition
    {
        public static implicit operator WorldGenMountainsMapDefinition(BitCraft.WorldGeneration_4_0.Peaks.MountainsMapDefinition val)
        {
            var r = new WorldGenMountainsMapDefinition() { Mountains = new List<WorldGenMountain>() };
            for (int i = 0; i < val.Count; i++)
            {
                r.Mountains.Add(val[i]);
            }

            return r;
        }
    }

    public partial class WorldGenMountain
    {
        public static implicit operator WorldGenMountain(BitCraft.WorldGeneration_4_0.Peaks.Mountain val)
        {
            var r = new WorldGenMountain()
            {
                Center = val.center,
                Radius = val.radius,
                Height = val.height,
                PeakOffset = val.peakOffset,
                Shape = val.shape,
            };
            return r;
        }
    }

    public partial class WorldGenResourcesMapDefinition
    {
        public static implicit operator WorldGenResourcesMapDefinition(WorldDefinition val)
        {
            var r = new WorldGenResourcesMapDefinition()
            {
                Seed = val.ResourcesMap.Seed.Value,
                Resources = new List<WorldGenResourceDefinition>()
            };

            Dictionary<BitCraft.WorldGeneration_4_0.Biomes.BiomeDefinition, int> biomeToIndex = new Dictionary<BitCraft.WorldGeneration_4_0.Biomes.BiomeDefinition, int>(val.BiomesMap.Biomes.Length);
            for (int i = 0; i < val.BiomesMap.Biomes.Length; i++)
            {
                biomeToIndex.Add(val.BiomesMap.Biomes[i], i);
            }

            foreach (var e in val.ResourcesMap.Resources)
            {
                r.Resources.Add(new WorldGenResourceDefinition(e, biomeToIndex));
            }

            return r;
        }
    }

    public partial class WorldGenResourceDefinition
    {

        public WorldGenResourceDefinition(BitCraft.WorldGeneration_4_0.Resources.ResourceDefinition val, Dictionary<BitCraft.WorldGeneration_4_0.Biomes.BiomeDefinition, int> biomeLookup)
        {
            Biomes = new List<WorldGenResourceBiome>();
            ResourceDetails = val.ResourceDetails;
            foreach (var b in val.Biomes)
            {
                Biomes.Add(new WorldGenResourceBiome(b, biomeLookup));
            }
        }
    }

    public partial class WorldGenResourceDetails
    {
        public static implicit operator WorldGenResourceDetails(BitCraft.WorldGeneration_4_0.Resources.ResourceDetails val)
        {
            var r = new WorldGenResourceDetails
            {
                ClumpId = val.ClumpId,
                SpawnsOnLand = val.SpawnsOnLand,
                SpawnsInWater = val.SpawnsInWater,
                MaxElevationDelta = val.MaxElevationDelta,
                LandElevationRange = new WorldGenVector2Int()
                {
                    X = (int)val.LandElevationRange.x,
                    Y = (int)val.LandElevationRange.y
                },
                WaterDepthRange = new WorldGenVector2Int()
                {
                    X = (int)val.WaterDepthRange.x,
                    Y = (int)val.WaterDepthRange.y
                },
            };
            return r;
        }
    }

    public partial class WorldGenResourceBiome
    {

        public WorldGenResourceBiome(BitCraft.WorldGeneration_4_0.Resources.ResourceBiome val, Dictionary<BitCraft.WorldGeneration_4_0.Biomes.BiomeDefinition, int> biomeLookup)
        {
            BiomeDefinitionIndex = biomeLookup[val.Biome];
            Chance = val.Chance;
            NoiseThreshold = val.NoiseThreshold;
            NoiseSpecs = new WorldGenNoiseSpecs(val.Noise);
        }
    }

    public partial class WorldGenRiverGenerationSettings
    {
        public static implicit operator WorldGenRiverGenerationSettings(BitCraft.WorldGeneration_4_0.Biomes.RiverGenerationSettings val)
        {
            if (val == null)
            {
                return null;
            }

            return new WorldGenRiverGenerationSettings()
            {
                Radius = val.Radius,
                DepthCurve = val.DepthCurve,
                Erosion = val.Erosion,
                MinLakeCircumference = val.MinLakeCircumference,
                PathfindingNodeLimit = val.PathfindingNodeLimit,
                PathfindingCosts = val.PathfindingCosts.Select(x => new WorldGenRiverPathfindingCosts
                {
                    ElevationDifferenceRange = x.ElevationDifferenceRange,
                    PathfindingCosts = x.PathfindingCosts
                }).ToList()
            };
        }
    }

    public partial class WorldGenNoiseBasedElevationLayer
    {
        public static implicit operator WorldGenNoiseBasedElevationLayer(BitCraft.WorldGeneration_4_0.Biomes.BiomeDefinition.NoiseBasedElevationLayer val)
        {
            return new WorldGenNoiseBasedElevationLayer
            {
                BlendingMode = (WorldGenNoiseBasedElevationLayerBlendingMode)val.BlendingMode,
                Noise = new WorldGenNoiseSpecs(val.Noise),
                Range = val.Range,
                Threshold = val.Threshold
            };
        }
    }
}