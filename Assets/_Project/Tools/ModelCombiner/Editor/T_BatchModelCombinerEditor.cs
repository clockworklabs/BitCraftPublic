// Mesh Combiner (Asset Store) is not redistributable; this internal art-pipeline tool needs it (BITCRAFT_MESHCOMBINER).
#if BITCRAFT_MESHCOMBINER
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    [CustomEditor(typeof(T_BatchModelCombiner))]
    public class T_BatchModelCombinerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var batchMeshCombiner = (T_BatchModelCombiner)target;
            EditorGUI.BeginChangeCheck();

            var containerProp = serializedObject.FindProperty("Container");
            EditorGUILayout.PropertyField(containerProp, true);
            
            var folderPathProp = serializedObject.FindProperty("FolderPath");
            EditorGUILayout.PropertyField(folderPathProp, true);
            
            var overwriteExistingProp = serializedObject.FindProperty("OverwriteExistingFiles");
            EditorGUILayout.PropertyField(overwriteExistingProp, true);
            
            var createLODGroupProp = serializedObject.FindProperty("CreateLODGroup");
            EditorGUILayout.PropertyField(createLODGroupProp, true);
            
            var generateUVMapProp = serializedObject.FindProperty("GenerateUVMap");
            EditorGUILayout.PropertyField(generateUVMapProp, true);
            
            var printStatsProp = serializedObject.FindProperty("PrintStats");
            EditorGUILayout.PropertyField(printStatsProp, true);
            
            var combineLODGroupsProp = serializedObject.FindProperty("CombineLODGroupsForNestedPrefabs");
            EditorGUILayout.PropertyField(combineLODGroupsProp, true);
            
            var combineLODGroupsWithinEachGroupProp = serializedObject.FindProperty("CombineLODMeshesWithinEachNonPrefabLODGroup");
            EditorGUILayout.PropertyField(combineLODGroupsWithinEachGroupProp, true);
            
            var statsFolderPath = serializedObject.FindProperty("StatsFolderPath");
            EditorGUILayout.PropertyField(statsFolderPath, true);
            
            if(EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }

            if (!batchMeshCombiner.Combining)
            {
                if(GUILayout.Button("Batch Combine Meshes"))
                {
                    batchMeshCombiner.Combining = true;
                    EditorCoroutineUtility.StartCoroutine(batchMeshCombiner.BatchCombineEachCo(), this);
                }
                
                if(GUILayout.Button("Combine Stat Files"))
                {
                    batchMeshCombiner.CombineStatFiles();
                }
            }
            else
            {
                GUILayout.Label($"Combining Mesh {batchMeshCombiner.Count}/{batchMeshCombiner.Max}");

            }
        }
    }
}
#endif
