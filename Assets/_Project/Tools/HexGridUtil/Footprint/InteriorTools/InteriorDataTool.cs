using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Newtonsoft.Json;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace HexGridUtil
{
    public enum InteriorToolTypes
    {
        InteriorShape,
        InteriorInstance,
        ResourceClump,
        BuildingSpawns,
    }

    public class InteriorDataTool
    {
        public bool IsSaving;

        public void Initialize()
        {
        }

        public void SaveCsvItem(InteriorShape selectedInteriorShapeData)
        {
            this.IsSaving = true;

            Assert.IsNotNull(selectedInteriorShapeData);

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(selectedInteriorShapeData);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
#endif

            this.IsSaving = false;
        }

        public static int SaveItem(StaticDataScriptableObject item, bool saveEnabled)
        {
            if (saveEnabled == false)
            {
                return -1;
            }

#if UNITY_EDITOR

            // Originally implemented moving paths, but the card views will lose references and modifying names and ids in the interior tool caused a lot of issues
            bool doMovePath = false;

            // TODO: Move files?
            string currentPath = UnityEditor.AssetDatabase.GetAssetPath(item);
            string currentName = Path.GetFileNameWithoutExtension(currentPath);
            string newName = item.GenerateFileName() + Path.GetExtension(currentPath);

            if (doMovePath && currentName != newName)
            {
                Debug.Log($"[Path] InteriorDataTool.SaveItem() : Moving Path {currentPath} -> {newName}");

                string result = UnityEditor.AssetDatabase.RenameAsset(currentPath, newName); // Only Name
                // string result = UnityEditor.AssetDatabase.MoveAsset(currentPath, newPath); // Whole Path

                Debug.Log($"[Path] InteriorDataTool.SaveItem() : Moving Path {currentPath} -> {newName} : Result : {result}");
            }

            UnityEditor.EditorUtility.SetDirty(item);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();

#endif
            return item.id;
        }

        public static void SaveItem(List<ResourceClump> items, bool saveEnabled)
        {
            if (saveEnabled == false)
            {
                return;
            }

            items.ForEach(item => SaveItem(item, saveEnabled));
        }

        public static InteriorSpawn CreateInteriorSpawnScriptableObjectAsset(InteriorInstance interiorInstance,
            string assetName)
        {
#if UNITY_EDITOR

            InteriorSpawn asset = ScriptableObject.CreateInstance<InteriorSpawn>();
            string path = $"{StaticDataHelper.StaticDataSOPath}/{nameof(InteriorSpawn)}/{assetName}.asset";
            string name = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(path);
            asset.interiorInstance = interiorInstance;
            UnityEditor.AssetDatabase.CreateAsset(asset, name);
            UnityEditor.EditorUtility.SetDirty(asset.interiorInstance);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();

            StaticDataCache<InteriorSpawn>.Refresh();
            StaticDataCache<InteriorInstance>.Refresh();

            return asset;
#else
            return null;
#endif
        }

        public static InteriorShape CreateInteriorShapeScriptableObjectAsset()
        {
#if UNITY_EDITOR
            InteriorShape asset = ScriptableObject.CreateInstance<InteriorShape>();
            string path = $"{StaticDataHelper.StaticDataSOPath}/{nameof(InteriorShape)}/InteriorShape_NewInteriorShape.asset";
            string name = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(path);
            UnityEditor.AssetDatabase.CreateAsset(asset, name);
            UnityEditor.AssetDatabase.SaveAssets();

            StaticDataCache<InteriorShape>.Refresh();

            return asset;
#else
            return null;
#endif
        }

        public static InteriorInstance CreateInteriorInstanceScriptableObjectAsset(InteriorInstance source)
        {
#if UNITY_EDITOR
            InteriorInstance asset = UnityEngine.Object.Instantiate(source);
            Assert.AreEqual(asset.DisplayName, source.DisplayName);

            asset.instanceName = $"{source.instanceName} Copy";

            string path = $"{StaticDataHelper.StaticDataSOPath}/{nameof(InteriorInstance)}/InteriorInstance_NewInteriorInstance.asset";
            string name = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(path);
            UnityEditor.AssetDatabase.CreateAsset(asset, name);
            UnityEditor.AssetDatabase.SaveAssets();

            StaticDataCache<InteriorInstance>.Refresh();

            return asset;
#else
            return null;
#endif
        }

        public static ResourceClump CreateResourceClumpScriptableObjectAsset(ResourceClump source)
        {
#if UNITY_EDITOR
            ResourceClump asset = UnityEngine.Object.Instantiate(source);
            Assert.AreEqual(asset.DisplayName, source.DisplayName);
            asset.clumpName = $"{source.clumpName} Copy";
            asset.placements = new List<ResourceClump.Placement>(source.placements);

            string path = $"{StaticDataHelper.StaticDataSOPath}/{nameof(ResourceClump)}/ResourceClump_NewResourceClump.asset";
            string name = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(path);
            UnityEditor.AssetDatabase.CreateAsset(asset, name);
            UnityEditor.AssetDatabase.SaveAssets();

            StaticDataCache<ResourceClump>.Refresh();

            return asset;
#else
            return null;
#endif
        }

        public static InteriorInstance CreateAssetByCopy(InteriorInstance source)
        {
#if UNITY_EDITOR
            InteriorInstance asset = CreateInteriorInstanceScriptableObjectAsset(source);

            return asset;
#else
            return null;
#endif
        }

        public static ResourceClump CreateAssetByCopy(ResourceClump source)
        {
#if UNITY_EDITOR
            ResourceClump asset = CreateResourceClumpScriptableObjectAsset(source);

            return asset;
#else
            return null;
#endif
        }

        public static void DeleteAsset<T>(StaticDataScriptableObject asset, bool saveEnabled) where T : StaticDataScriptableObject
        {
#if UNITY_EDITOR
            string path = UnityEditor.AssetDatabase.GetAssetPath(asset);
            bool deleteResult = UnityEditor.AssetDatabase.DeleteAsset(path);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            StaticDataCache<T>.Refresh();
#endif
        }

        public static void SetEditorRecentHistory(InteriorToolTypes type, int id)
        {
#if UNITY_EDITOR
            string newValue = $"{type.ToString()}_{id}";
            UnityEditor.EditorPrefs.SetString("InteriorTool_RecentId", newValue);
            Debug.Log($"FootprintOptionDropdown.SetEditorRecentHistory(): SET InteriorTool_RecentId = {newValue}");
#endif
        }

        public static (bool hasEntry, InteriorToolTypes type, int id) GetEditorRecentHistory()
        {
#if UNITY_EDITOR
            string value = UnityEditor.EditorPrefs.GetString("InteriorTool_RecentId", "");

            if (!string.IsNullOrWhiteSpace(value))
            {
                string[] tokens = value.Split('_');

                bool didParseEnum = Enum.TryParse(tokens[0], out InteriorToolTypes parsedType);
                bool didParseId = int.TryParse(tokens[1], out int parsedId);

                if (didParseEnum && didParseId)
                {
                    return (true, parsedType, parsedId);
                }
            }
#endif

            return (false, InteriorToolTypes.InteriorInstance, 0);
        }
    }
}