using BitCraft._Project.Tools.WorldGenDOTS.Tests;
using BitCraft.WorldGeneration_4_0;
using UnityEditor;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Editor
{
    [CustomEditor(typeof(X_WorldGenTests))]
    public class X_WorldGenTestsEditor : UnityEditor.Editor
    {
        public SerializedProperty WorldDefinitionProperty;
        public SerializedProperty ParallelForBatchSizeProperty;
        public SerializedProperty WorldDefinitionStepProperty;
        public SerializedProperty UseOptimizationsProperty;
        public SerializedProperty VerifyDataProperty;
        public SerializedProperty FixConsistencyProperty;
        public SerializedProperty DrawMap_DOTSProperty;
        public SerializedProperty DrawMap_ManagedProperty;
        public SerializedProperty BuildingObjectPrefabProperty;
        public SerializedProperty BuildingFoorprintObjectPrefabProperty;
        public SerializedProperty BuildingObjectsContainer_DOTSProperty;
        public SerializedProperty BuildingObjectsContainer_MGProperty;
        public SerializedProperty BuildingObjects_DOTSProperty;
        public SerializedProperty BuildingObjects_MGProperty;
        public SerializedProperty UseWorldPositionsProperty;
        public SerializedProperty Generate_ManagedProperty;
        public SerializedProperty Generate_DOTSProperty;
        public SerializedProperty RandSeed_BuildingPlacement_ValidOriginsProperty;

        public X_WorldGenTests WorldGenerationTests => target as X_WorldGenTests;

        public void OnEnable()
        {
            WorldDefinitionProperty = serializedObject.FindProperty("WorldDefinition");
            ParallelForBatchSizeProperty = serializedObject.FindProperty("ParallelForBatchSize");
            WorldDefinitionStepProperty = serializedObject.FindProperty("WorldDefinitionStep");
            UseOptimizationsProperty = serializedObject.FindProperty("UseOptimizations");
            VerifyDataProperty = serializedObject.FindProperty("VerifyData");
            FixConsistencyProperty = serializedObject.FindProperty("FixConsistency");
            DrawMap_DOTSProperty = serializedObject.FindProperty("DrawMap_DOTS");
            DrawMap_ManagedProperty = serializedObject.FindProperty("DrawMap_Managed");
            BuildingObjectPrefabProperty = serializedObject.FindProperty("BuildingObjectPrefab");
            BuildingFoorprintObjectPrefabProperty = serializedObject.FindProperty("BuildingFootprintObjectPrefab");
            BuildingObjectsContainer_DOTSProperty = serializedObject.FindProperty("BuildingObjectsContainer_DOTS");
            BuildingObjectsContainer_MGProperty = serializedObject.FindProperty("BuildingObjectsContainer_MG");
            BuildingObjects_DOTSProperty = serializedObject.FindProperty("BuildingObjects_DOTS");
            BuildingObjects_MGProperty = serializedObject.FindProperty("BuildingObjects_MG");
            UseWorldPositionsProperty = serializedObject.FindProperty("UseWorldPositions");
            Generate_ManagedProperty = serializedObject.FindProperty("Generate_Managed");
            Generate_DOTSProperty = serializedObject.FindProperty("Generate_DOTS");
            Generate_DOTSProperty = serializedObject.FindProperty("Generate_DOTS");
            RandSeed_BuildingPlacement_ValidOriginsProperty = serializedObject.FindProperty("RandSeed_BuildingPlacement_ValidOrigins");
            // WorldDefinitionsToTestProperty = serializedObject.FindProperty("WorldDefinitions");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var tests = WorldGenerationTests;

            EditorGUI.BeginChangeCheck();
            var worldDef = EditorGUILayout.ObjectField(WorldDefinitionProperty.displayName,
                WorldDefinitionProperty.objectReferenceValue, typeof(WorldDefinition), false);
            if (EditorGUI.EndChangeCheck())
            {
                WorldGenerationTests.UpdateWorldDefinition(worldDef as WorldDefinition);
            }

            //batch size
            EditorGUI.BeginChangeCheck();
            var batch = EditorGUILayout.IntSlider(ParallelForBatchSizeProperty.displayName,
                ParallelForBatchSizeProperty.intValue, 1, 128);
            if (EditorGUI.EndChangeCheck())
            {
                WorldGenerationTests.ParallelForBatchSize = batch;
            }

            //step
            EditorGUI.BeginChangeCheck();
            var step = EditorGUILayout.IntSlider(WorldDefinitionStepProperty.displayName,
                WorldDefinitionStepProperty.intValue, 5, 100);
            if (EditorGUI.EndChangeCheck())
            {
                WorldGenerationTests.WorldDefinitionStep = step;
            }

            EditorGUILayout.PropertyField(UseOptimizationsProperty);
            EditorGUILayout.PropertyField(VerifyDataProperty);
            EditorGUILayout.PropertyField(FixConsistencyProperty);
            EditorGUILayout.PropertyField(Generate_ManagedProperty);
            EditorGUILayout.PropertyField(Generate_DOTSProperty);
            EditorGUILayout.PropertyField(DrawMap_ManagedProperty);
            EditorGUILayout.PropertyField(DrawMap_DOTSProperty);
            EditorGUILayout.PropertyField(BuildingObjectPrefabProperty);
            EditorGUILayout.PropertyField(BuildingFoorprintObjectPrefabProperty);
            EditorGUILayout.PropertyField(BuildingObjectsContainer_MGProperty);
            EditorGUILayout.PropertyField(BuildingObjectsContainer_DOTSProperty);
            EditorGUILayout.PropertyField(BuildingObjects_MGProperty);
            EditorGUILayout.PropertyField(BuildingObjects_DOTSProperty);
            EditorGUILayout.PropertyField(UseWorldPositionsProperty);
            // EditorGUILayout.PropertyField(WorldDefinitionsToTestProperty);

            serializedObject.ApplyModifiedProperties();

            //generating world
            if (!tests.Testing)
            {
                if (GUILayout.Button("Compute Terrain Types"))
                {
                    tests.ComputeTerrainTypes();
                }

                if (GUILayout.Button("Compute Terrain Distances"))
                {
                    tests.ComputeTerrainDistances();
                }

                if (GUILayout.Button("Set Elevation"))
                {
                    tests.SetElevation();
                }

                if (GUILayout.Button("Compute Noise Based Lakes"))
                {
                    tests.ComputeNoiseBasedLakes();
                }

                if (GUILayout.Button("Compute Rivers"))
                {
                    tests.ComputeRivers();
                }

                if (GUILayout.Button("Compute Buildings"))
                {
                    tests.ComputeBuildings();
                }

                if (GUILayout.Button("Compute Resources"))
                {
                    tests.ComputeResources();
                }

                if (GUILayout.Button("Generate World (DOTS)"))
                {
                    tests.GenerateWorld_DOTS();
                }
            }
            else
            {
                GUILayout.Label("Generating world test . . .");
            }

            if (GUILayout.Button("Reset Test Environment"))
            {
                tests.Reset();
            }

            EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}