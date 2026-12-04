using BitCraft.Spacetime;
using BitCraft.Tools;
using UnityEditor;
using UnityEngine;

namespace BitCraft.HexTerrainTools
{
    [CustomEditor(typeof(HexTerrainData))]
    public class HexTerrainDataEditor : Editor
    {
        [MenuItem("Assets/Create/BitCraft/HexTerrain/512x512 Data")]
        public static void CreateData512() => CreateData(512);
        [MenuItem("Assets/Create/BitCraft/HexTerrain/1024x1024 Data")]
        public static void CreateData1024() => CreateData(1024);
        [MenuItem("Assets/Create/BitCraft/HexTerrain/2048x2048 Data")]
        public static void CreateData2048() => CreateData(2048);

        private static HexTerrainData CreateData(short size)
        {
            var path = AssetDatabase.GetAssetPath(Selection.activeObject);

            return CreateData(size, path);
        }

        private static HexTerrainData CreateData(short size, string path)
        {
            var data = HexTerrainData.Create(size, size);

            path = AssetDatabase.GenerateUniqueAssetPath($"{path}/HexTerrainData ({size}x{size}).asset");

            AssetDatabase.CreateAsset(data, path);

            AssetDatabase.AddObjectToAsset(data.HeightMap, data);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(data.HeightMap));
            AssetDatabase.AddObjectToAsset(data.WaterHeightMap, data);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(data.WaterHeightMap));
            //AssetDatabase.AddObjectToAsset(data.TempMap, data);
            //AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(data.TempMap));
            AssetDatabase.AddObjectToAsset(data.LayersMap, data);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(data.LayersMap));
            AssetDatabase.AddObjectToAsset(data.EntityData, data);
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(data.EntityData));

            return data;
        }

        [MenuItem("GameObject/3D Object/Hex Terrain", false, 10)]
        private static void CreateHexTerrainFromContextMenu(MenuCommand menuCommand)
        {
            CreateHexTerrainGameObject();
        }

        private static HexTerrain CreateHexTerrainGameObject()
        {
            var hexTerrainPrefab = AssetDatabase.LoadAssetAtPath<HexTerrain>("Assets/_Project/StaticAssets/Prefabs/Terrain/HexTerrain.prefab");
            var hexTerrain = Instantiate(hexTerrainPrefab);
            hexTerrain.transform.position = LargeHexTile.FromOffsetCoordinates(128, 128, 0).ToCenterPosition(0);
            hexTerrain.name = "Hex Terrain";
            hexTerrain.Init_Editor(63);

            Undo.RegisterCreatedObjectUndo(hexTerrain, "Create Hex Terrain");
            Selection.activeObject = hexTerrain;

            return hexTerrain;
        }

        internal void OnSceneDrag(SceneView sceneView)
        {
            var e = UnityEngine.Event.current;

            if (e.type == EventType.DragUpdated)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

                e.Use();
            }
            else if (e.type == EventType.DragPerform)
            {
                var hexTerrain = CreateHexTerrainGameObject();
                hexTerrain.ChangeData(target as HexTerrainData);

                DragAndDrop.AcceptDrag();
                e.Use();
            }
        }
    }
}