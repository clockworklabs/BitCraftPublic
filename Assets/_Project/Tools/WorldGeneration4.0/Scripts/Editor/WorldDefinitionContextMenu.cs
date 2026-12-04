using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Buildings;
using BitCraft.WorldGeneration_4_0.Resources;
using BitCraft.WorldGeneration_4_0.Peaks;
using BitCraft.WorldGeneration_4_0.Shapes;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public static class WorldDefinitionContextMenu
    {
        [MenuItem("Assets/Create/BitCraft/World Generation 4.0/World")]
        public static void Create()
        {
            var world = ScriptableObject.CreateInstance<WorldDefinition>();
            var worldMap = ScriptableObject.CreateInstance<WorldMapDefinition>();
            worldMap.name = "WorldMap";
            var biomesMap = ScriptableObject.CreateInstance<BiomesMapDefinition>();
            biomesMap.name = "BiomesMap";
            var mountainsMap = ScriptableObject.CreateInstance<MountainsMapDefinition>();
            mountainsMap.name = "MountainsMap";
            var buildingsMap = ScriptableObject.CreateInstance<BuildingsMapDefinition>();
            buildingsMap.name = "BuildingsMap";
            var resourcesMap = ScriptableObject.CreateInstance<ResourcesMapDefinition>();
            resourcesMap.name = "ResourcesMap";

            var path = AssetDatabase.GetAssetPath(Selection.activeObject);
            path = AssetDatabase.GenerateUniqueAssetPath($"{path}/NewWorld.asset");

            AssetDatabase.CreateAsset(world, path);

            AssetDatabase.AddObjectToAsset(worldMap, world);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(worldMap));
            AssetDatabase.AddObjectToAsset(biomesMap, world);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(biomesMap));
            AssetDatabase.AddObjectToAsset(mountainsMap, world);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(mountainsMap));
            AssetDatabase.AddObjectToAsset(buildingsMap, world);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(buildingsMap));
            AssetDatabase.AddObjectToAsset(resourcesMap, world);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(resourcesMap));

            var worldSerializedObject = new SerializedObject(world);
            worldSerializedObject.Update();
            worldSerializedObject.FindProperty("_worldMap").objectReferenceValue = worldMap;
            worldSerializedObject.FindProperty("_biomesMap").objectReferenceValue = biomesMap;
            worldSerializedObject.FindProperty("_mountainsMap").objectReferenceValue = mountainsMap;
            worldSerializedObject.FindProperty("_buildingsMap").objectReferenceValue = buildingsMap;
            worldSerializedObject.FindProperty("_resourcesMap").objectReferenceValue = resourcesMap;
            worldSerializedObject.ApplyModifiedProperties();
        }
    }
}