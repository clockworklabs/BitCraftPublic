using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    [CustomEditor(typeof(T_GamePrefabStats))]
    public class T_GamePrefabStatsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            var gamePrefabStats = (T_GamePrefabStats)target;

            var outputPathProp = serializedObject.FindProperty("OutputPath");
            EditorGUILayout.PropertyField(outputPathProp, true);

            var columnPrefabsProp = serializedObject.FindProperty("ColumnPrefabs");
            EditorGUILayout.PropertyField(columnPrefabsProp, true);

            var decorationPrefabsProp = serializedObject.FindProperty("DecorationPrefabs");
            EditorGUILayout.PropertyField(decorationPrefabsProp, true);

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }

            if (!gamePrefabStats.GatheringStats)
            {
                if (GUILayout.Button("Gather and Print Prefab Stats"))
                {
                    gamePrefabStats.GatherAndPrintModelInformation();
                }
            }
            else
            {
                GUILayout.Label($"Gathering Prefab Stats: {gamePrefabStats.Progress}%");
            }
        }
    }
}