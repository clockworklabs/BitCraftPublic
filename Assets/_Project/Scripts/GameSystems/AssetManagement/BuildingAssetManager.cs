using System;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft.GameSystems.AssetManagement
{
    public class BuildingAssetManager
    {
        private static Dictionary<int, Sprite> SpriteIndex = new Dictionary<int, Sprite>();
        private static Dictionary<int, GameObject> ModelIndex = new Dictionary<int, GameObject>();

        public static Sprite DefaultSprite;
        public static GameObject DefaultModelPrefab;

        /// <summary>
        /// When true (default), building models load the first time a building of that type spawns,
        /// instead of all 800+ building prefabs (and every mesh and texture they reference) loading at
        /// login and staying resident. Building icons were preloaded too but nothing reads them from
        /// here; UI loads icons by address. Launch with -preload-buildings to restore the old behaviour.
        /// </summary>
        public static readonly bool LoadOnDemand =
            Array.IndexOf(Environment.GetCommandLineArgs(), "-preload-buildings") < 0;

        public static bool IsModelLoaded(int descriptionId) => ModelIndex.ContainsKey(descriptionId);

        /// <summary>
        /// Loads the building's model if needed. Calls back immediately when it's already loaded,
        /// otherwise when loading finishes; falls back to <see cref="DefaultModelPrefab"/>.
        /// </summary>
        public static void LoadModel(int descriptionId, Action<GameObject> done)
        {
            if (ModelIndex.TryGetValue(descriptionId, out var loaded))
            {
                done(loaded);
                return;
            }

            var building = BuildingDesc.Get(descriptionId);
            if (building == null)
            {
                done(DefaultModelPrefab);
                return;
            }

            AddressableAssetsManager.LoadPrefab(building.ModelAssetName, model =>
            {
                if (model != null)
                {
                    ModelIndex[descriptionId] = model;
                }
                done(model != null ? model : DefaultModelPrefab);
            });
        }

        public static void LoadAssets(Action done)
        {
            if (LoadOnDemand)
            {
                done();
                return;
            }

            var totalCount = BuildingDesc.Enumerator.Count() * 2;
            var currentCount = 0;
            if (totalCount == 0)
            {
                done();
            }

            foreach (var building in BuildingDesc.Enumerator)
            {
                var spriteName = building.IconAssetName;
                AddressableAssetsManager.LoadSprite(spriteName, sprite =>
                {
                    ++currentCount;
                    if (sprite != null)
                    {
                        SpriteIndex[building.Id] = sprite;
                    }
                    if (currentCount == totalCount)
                    {
                        done();
                    }
                });

                var modelName = building.ModelAssetName;
                AddressableAssetsManager.LoadPrefab(modelName, model =>
                {
                    ++currentCount;
                    if (model != null)
                    {
                        ModelIndex[building.Id] = model;
                    }
                    if (currentCount == totalCount)
                    {
                        done();
                    }
                });
            }
        }

        public static Sprite GetIcon(int id)
        {
            Sprite sprite;
            SpriteIndex.TryGetValue(id, out sprite);
            if (sprite != null)
            {
                return sprite;
            }

            return DefaultSprite;
        }

        // public static GameObject GetModelByBuilding(int buildingId)
        // {
        //     var entityId = GameState.GetBuildingStateEntityId(buildingId);
        //
        //     return GetModelByEntity(entityId);
        // }

        // public static GameObject GetModelByBuilding(BuildingState buildingState)
        // {
        //     if (buildingState.Id > 0)
        //     {
        //         var entityId = GameState.GetBuildingStateEntityId(buildingState.Id);
        //         return GetModelByEntity(entityId);
        //     }
        //
        //     return GetModelByDescription(buildingState.Description);
        // }
        //
        // public static GameObject GetModelByEntity(ulong entityId)
        // {
        //     if (GameState.GetEntityProjectSite(entityId) != null)
        //     {
        //         Debug.Log("Model should be a construction site");
        //         return DefaultModelPrefab;
        //     }
        //
        //     var buildingState = GameState.GetBuildingState(entityId);
        //
        //     return GetModelByDescription(buildingState.BuildingDescriptionId);
        // }

        public static GameObject GetModelByDescription(BuildingDesc building)
        {
            ModelIndex.TryGetValue(building.Id, out var modelPrefab);
            if (modelPrefab != null)
            {
                return modelPrefab;
            }

            Debug.Log("No model for " + building.Name);
            return DefaultModelPrefab;
        }

        public static GameObject GetModelByDescription(int descriptionId) =>
            GetModelByDescription(BuildingDesc.Get(descriptionId));

        public static bool IsDefaultModel(int id)
        {
            return !ModelIndex.ContainsKey(id);
        }

        public static int GetModelId(int id)
        {
            // 0 encodes for building
            if (ModelIndex.ContainsKey(id))
            {
                // NOTE: This used to be used to specify that
                // buildings with the same tier had the same model
                // so that you could cache the building model more
                // efficiently
                return id;
            }

            return 0 << 28;
        }
    }

}