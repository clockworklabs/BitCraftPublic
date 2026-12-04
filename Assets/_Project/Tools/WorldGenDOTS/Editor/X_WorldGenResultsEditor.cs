using System.Collections.Generic;
using BitCraft._Project.Tools.WorldGenDOTS.Tests;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Editor
{
    [CustomEditor(typeof(X_WorldGenResults))]
    public class X_WorldGenResultsEditor : UnityEditor.Editor
    {
        public X_WorldGenResults WorldGenResults => target as X_WorldGenResults;

        public SerializedProperty CollectResultsProperty;
        public SerializedProperty BuildingMarkerAlphaProperty;
        public SerializedProperty BuildingMarkerRadiusProperty;

        private bool _resourceCountFoldout;
        private bool _buildingCountFoldout;

        public void OnEnable()
        {
            CollectResultsProperty = serializedObject.FindProperty("CollectResults");
            BuildingMarkerAlphaProperty = serializedObject.FindProperty("BuildingMarkerAlpha");
            BuildingMarkerRadiusProperty = serializedObject.FindProperty("BuildingMarkerRadius");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(CollectResultsProperty);

            var results = WorldGenResults;
            var worldGenInfo = results.WorldGenInfo;
            if (worldGenInfo == null ||
                !worldGenInfo.HasInitialized)
            {
                EditorGUILayout.LabelField(results.CollectResults
                    ? "Run world generation to view results."
                    : "Enable Collect Results and run world generation to view results");
                return;
            }

            var worldDefinition = worldGenInfo.WorldDefinition;

            //duration
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField($"Start Time: {results.StartTime}");
            EditorGUILayout.LabelField($"End Time: {results.EndTime}");
            EditorGUILayout.LabelField($"Duration: {results.DurationSeconds} seconds");
            EditorGUILayout.EndVertical();

            //resource counts
            _resourceCountFoldout = EditorGUILayout.Foldout(_resourceCountFoldout, "Resources");
            if (_resourceCountFoldout && worldGenInfo.ResourceCounts.IsCreated)
            {
                var resourceIdsArray = worldGenInfo.ResourceCounts.GetKeyArray(Allocator.Temp);
                for (var i = 0; i < resourceIdsArray.Length; i++)
                {
                    var resourceIndex = resourceIdsArray[i];
                    var resourceCount = worldGenInfo.ResourceCounts[resourceIndex];
                    var resourceName = worldDefinition.ResourcesMap.GetResource(resourceIndex).name;
                    EditorGUILayout.LabelField($"{resourceName} ({resourceIndex}) Count: {resourceCount}");
                }
                resourceIdsArray.Dispose();
            }

            //building counts
            _buildingCountFoldout = EditorGUILayout.Foldout(_buildingCountFoldout, "Buildings");
            if (_buildingCountFoldout && worldGenInfo.BuildingCounts.IsCreated)
            {
                EditorGUILayout.PropertyField(BuildingMarkerRadiusProperty);
                EditorGUILayout.PropertyField(BuildingMarkerAlphaProperty);

                var buildingIdsArray = worldGenInfo.BuildingCounts.GetKeyArray(Allocator.Temp);
                for (var i = 0; i < buildingIdsArray.Length; i++)
                {
                    var buildingDefId = buildingIdsArray[i];
                    var buildingCount = worldGenInfo.BuildingCounts[buildingDefId];
                    var building = worldDefinition.BuildingsMap.GetBuilding(buildingDefId);

                    var color = GetBuildingColor(buildingDefId);
                    EditorGUILayout.LabelField($"{building.name} ({buildingDefId}) Count: {buildingCount}",
                        new GUIStyle() { normal = new GUIStyleState() { textColor = color } });
                }
                buildingIdsArray.Dispose();
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void OnSceneGUI()
        {
            var results = WorldGenResults;
            var worldGenInfo = results.WorldGenInfo;
            if (worldGenInfo == null ||
                !worldGenInfo.HasInitialized ||
                !worldGenInfo.BuildingDatas.IsCreated ||
                !worldGenInfo.EntityNodes.IsCreated)
            {
                return;
            }

            if (_buildingCountFoldout)
            {
                for (int i = 0; i < worldGenInfo.EntityWidthDepth; i++)
                {
                    if (!worldGenInfo.BuildingDatas.TryGetValue(i, out var buildingData) ||
                        buildingData.BuildingDefId <= 0) continue;
                    var entityNode = worldGenInfo.EntityNodes[i];

                    var center = entityNode.GetWorldPosition(worldGenInfo.TerrainNodes);
                    var color = GetBuildingColor(buildingData.BuildingDefId);
                    color.a = BuildingMarkerAlphaProperty.floatValue;
                    Handles.color = color;

                    Handles.DrawSolidDisc(center, Vector3.up, BuildingMarkerRadiusProperty.floatValue);
                }
            }
        }

        private static readonly Dictionary<int, Color> BuildingColors = new()
        {
            { 0, Color.red },
            { 1, Color.gray },
            { 2, Color.white },
            { 3, Color.green },
            { 4, Color.blue },
            { 5, Color.yellow },
            { 6, Color.cyan },
            { 7, new Color(0 / 255f, 130 / 255f, 200 / 255f) },
            { 8, Color.magenta },
            { 9, new Color(255 / 255f, 215 / 255f, 180 / 255f) },
            { 10, new Color(128 / 255f, 0, 0) },
            { 11, new Color(170 / 255f, 110f / 255f, 40f / 255f) },
            { 12, new Color(245 / 255f, 130 / 255f, 48 / 255f) },
            { 13, new Color(255 / 255f, 250 / 255f, 200 / 255f) },
            { 15, new Color(145 / 255f, 30 / 255f, 180 / 255f) },
            { 16, new Color(220 / 255f, 190 / 255f, 255 / 255f) },
            { 17, new Color(210 / 255f, 245 / 255f, 60 / 255f) },
            { 18, new Color(0 / 255f, 128 / 255f, 128 / 255f) },
        };

        private Color GetBuildingColor(int buildingDefId)
        {
            return BuildingColors.TryGetValue(buildingDefId, out var col) ? col : Color.white;
        }
    }
}