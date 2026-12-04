using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Resources;
using BitCraft.WorldGeneration_4_0.Peaks;
using BitCraft.WorldGeneration_4_0.Shapes;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0.Buildings;
using System;
using System.Collections.Generic;
using BitCraft._Project.Tools.WorldGenDOTS.System;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldDefinitionCustomEditor : Editor, IStepEditor
    {
        private SerializedProperty SizeProperty { get; set; }
        private SerializedProperty LandCurveProperty { get; set; }
        private SerializedProperty NoiseInfluenceProperty { get; set; }
        private SerializedProperty SeaLevelProperty { get; set; }
        private SerializedProperty RegionIndexProperty { get; set; }
        private SerializedProperty RegionCountProperty { get; set; }

        private SerializedProperty WorldMapProperty { get; set; }
        private Editor _worldMapEditor;

        private SerializedProperty BiomesMapProperty { get; set; }
        private Editor _biomesMapEditor;

        private SerializedProperty MountainsMapProperty { get; set; }
        private Editor _mountainsMapEditor;

        private SerializedProperty BuildingsMapProperty { get; set; }
        private Editor _buildingsMapEditor;

        private SerializedProperty ResourcesMapProperty { get; set; }
        private Editor _resourcesMapEditor;

        private int Step { get; set; }
        private bool DebugPlaneFoldout { get; set; }
        private bool DebugMeshFoldout { get; set; }

        private int? _debugTextureStep;
        private int DebugTextureStep
        {
            get
            {
                _debugTextureStep ??= EditorPrefs.GetInt("WorldDefinitionDebugTextureStep", 32);

                return _debugTextureStep.Value;
            }
            set
            {
                value = Mathf.Clamp(value, 1, 128);
                _debugTextureStep = value;
                EditorPrefs.SetInt("WorldDefinitionDebugTextureStep", value);
            }
        }
        private bool? _debugTextureShowStep;
        private bool DebugTextureShowStep
        {
            get
            {
                _debugTextureShowStep ??= EditorPrefs.GetBool("WorldDefinitionDebugTextureShowStep", true);

                return _debugTextureShowStep.Value;
            }
            set
            {
                _debugTextureShowStep = value;
                EditorPrefs.SetBool("WorldDefinitionDebugTextureShowStep", value);
            }
        }
        private bool? _debugTextureColorNoise;
        private bool DebugTextureColorNoise
        {
            get
            {
                _debugTextureColorNoise ??= EditorPrefs.GetBool("WorldDefinitionDebugTextureColorNoise", true);

                return _debugTextureColorNoise.Value;
            }
            set
            {
                _debugTextureColorNoise = value;
                EditorPrefs.SetBool("WorldDefinitionDebugTextureColorNoise", value);
            }
        }
        private bool? _debugTextureShowBiomes;
        private bool DebugTextureShowBiomes
        {
            get
            {
                _debugTextureShowBiomes ??= EditorPrefs.GetBool("WorldDefinitionDebugTextureShowBiomes", true);

                return _debugTextureShowBiomes.Value;
            }
            set
            {
                _debugTextureShowBiomes = value;
                EditorPrefs.SetBool("WorldDefinitionDebugTextureShowBiomes", value);
            }
        }
        private bool? _debugTextureShowSpawnArea;
        private bool DebugTextureShowSpawnArea
        {
            get
            {
                _debugTextureShowSpawnArea ??= EditorPrefs.GetBool("WorldDefinitionDebugTextureShowSpawnArea", true);

                return _debugTextureShowSpawnArea.Value;
            }
            set
            {
                _debugTextureShowSpawnArea = value;
                EditorPrefs.SetBool("WorldDefinitionDebugTextureShowSpawnArea", value);
            }
        }
        private bool? _debugTextureShowChunks;
        private bool DebugTextureShowChunks
        {
            get
            {
                _debugTextureShowChunks ??= EditorPrefs.GetBool("WorldDefinitionDebugTextureShowChunks", false);

                return _debugTextureShowChunks.Value;
            }
            set
            {
                _debugTextureShowChunks = value;
                EditorPrefs.SetBool("WorldDefinitionDebugTextureShowChunks", value);
            }
        }
        private float? _debugTextureWaterAlpha;
        private float DebugTextureWaterAlpha
        {
            get
            {
                _debugTextureWaterAlpha ??= EditorPrefs.GetFloat("WorldDefinitionDebugTextureWaterAlpha", 0.0f);

                return _debugTextureWaterAlpha.Value;
            }
            set
            {
                _debugTextureWaterAlpha = value;
                EditorPrefs.SetFloat("WorldDefinitionDebugTextureWaterAlpha", value);
            }
        }

        private bool? _showMesh;
        private bool ShowMesh
        {
            get
            {
                _showMesh ??= EditorPrefs.GetBool("WorldDefinitionDebugMesh", false);

                return _showMesh.Value;
            }
            set
            {
                _showMesh = value;
                EditorPrefs.SetBool("WorldDefinitionDebugMesh", value);
            }
        }

        private bool? _showEntities;
        private bool ShowEntities
        {
            get
            {
                _showEntities ??= EditorPrefs.GetBool("WorldDefinitionDebugEntities", false);

                return _showEntities.Value;
            }
            set
            {
                _showEntities = value;
                EditorPrefs.SetBool("WorldDefinitionDebugEntities", value);
            }
        }

        private bool? _showEntityFootprints;
        private bool ShowEntityFootprints
        {
            get
            {
                _showEntityFootprints ??= EditorPrefs.GetBool("WorldDefinitionShowEntityFootprints", false);

                return _showEntityFootprints.Value;
            }
            set
            {
                _showEntityFootprints = value;
                EditorPrefs.SetBool("WorldDefinitionShowEntityFootprints", value);
            }
        }

        private bool? _showViewDistance;
        private bool ShowViewDistance
        {
            get
            {
                _showViewDistance ??= EditorPrefs.GetBool("WorldDefinitionShowViewDistance", false);

                return _showViewDistance.Value;
            }
            set
            {
                _showViewDistance = value;
                EditorPrefs.SetBool("WorldDefinitionShowViewDistance", value);
            }
        }

        private static int? _viewDistance;
        public static int ViewDistance
        {
            get
            {
                if (!_viewDistance.HasValue)
                {
                    _viewDistance = EditorPrefs.GetInt("WorldDefinitionDebugMeshViewDistance", 48);
                }

                return _viewDistance.Value;
            }
            set
            {
                value = Mathf.Clamp(value, 16, 256);
                _viewDistance = value;
                EditorPrefs.SetInt("WorldDefinitionDebugMeshViewDistance", value);
            }
        }

        private static Shader _landshapeShader;
        private static Shader LandshapeShader
        {
            get
            {
                if (_landshapeShader == null)
                {
                    _landshapeShader = Shader.Find("Shader Graphs/landshape");
                }
                return _landshapeShader;
            }

            set
            {
                _landshapeShader = value;
            }
        }

        private GameObject FootprintPreview { get; set; }

        private WorldDebugPlane DebugPlane { get; set; }
        private WorldDebugMesh DebugMesh { get; set; }
        private Vector3[] _boundsPoints;
        private Vector3[] _chunkPoints;

        private void OnEnable()
        {
            SizeProperty = serializedObject.FindProperty("_size");
            LandCurveProperty = serializedObject.FindProperty("_landCurve");
            NoiseInfluenceProperty = serializedObject.FindProperty("_noiseInfluence");
            SeaLevelProperty = serializedObject.FindProperty("_seaLevel");
            RegionIndexProperty = serializedObject.FindProperty("_regionIndex");
            RegionCountProperty = serializedObject.FindProperty("_regionCount");
            WorldMapProperty = serializedObject.FindProperty("_worldMap");
            BiomesMapProperty = serializedObject.FindProperty("_biomesMap");
            MountainsMapProperty = serializedObject.FindProperty("_mountainsMap");
            BuildingsMapProperty = serializedObject.FindProperty("_buildingsMap");
            ResourcesMapProperty = serializedObject.FindProperty("_resourcesMap");

            DebugPlane = new WorldDebugPlane(target as WorldDefinition, DebugTextureStep, LandshapeShader);
            UpdateDebugPlane(Step);
            OnSizeChanged();

            Undo.undoRedoPerformed += UndoRedoPerformed;

            if (WorldMapProperty.objectReferenceValue == null)
            {
                var worldMap = CreateInstance<WorldMapDefinition>();
                worldMap.name = "WorldMap";

                AssetDatabase.AddObjectToAsset(worldMap, target);
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(worldMap));

                serializedObject.Update();
                WorldMapProperty.objectReferenceValue = worldMap;
                serializedObject.ApplyModifiedProperties();
            }
            if (BiomesMapProperty.objectReferenceValue == null)
            {
                var biomesMap = CreateInstance<BiomesMapDefinition>();
                biomesMap.name = "BiomesMap";

                AssetDatabase.AddObjectToAsset(biomesMap, target);
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(biomesMap));

                serializedObject.Update();
                BiomesMapProperty.objectReferenceValue = biomesMap;
                serializedObject.ApplyModifiedProperties();
            }
            if (MountainsMapProperty.objectReferenceValue == null)
            {
                var mountainsMap = CreateInstance<MountainsMapDefinition>();
                mountainsMap.name = "MountainsMap";

                AssetDatabase.AddObjectToAsset(mountainsMap, target);
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(mountainsMap));

                serializedObject.Update();
                MountainsMapProperty.objectReferenceValue = mountainsMap;
                serializedObject.ApplyModifiedProperties();
            }
            if (BuildingsMapProperty.objectReferenceValue == null)
            {
                var buildingsMap = CreateInstance<BuildingsMapDefinition>();
                buildingsMap.name = "BuildingsMap";

                AssetDatabase.AddObjectToAsset(buildingsMap, target);
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(buildingsMap));

                serializedObject.Update();
                BuildingsMapProperty.objectReferenceValue = buildingsMap;
                serializedObject.ApplyModifiedProperties();
            }
            if (ResourcesMapProperty.objectReferenceValue == null)
            {
                var entitiesMap = CreateInstance<ResourcesMapDefinition>();
                entitiesMap.name = "ResourcesMap";

                AssetDatabase.AddObjectToAsset(entitiesMap, target);
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(entitiesMap));

                serializedObject.Update();
                ResourcesMapProperty.objectReferenceValue = entitiesMap;
                serializedObject.ApplyModifiedProperties();
            }

            if (FootprintPreview == null)
            {
                FootprintPreview = (GameObject)AssetDatabase.LoadAssetAtPath("Assets/_Project/Tools/WorldGeneration4.0/Resources/FootprintPreview.prefab", typeof(GameObject));
            }

            CreateCachedEditor(MountainsMapProperty.objectReferenceValue, typeof(MountainsMapDefinitionCustomEditor), ref _mountainsMapEditor);
        }

        private void OnDisable()
        {
            DestroyImmediate(_worldMapEditor);
            DestroyImmediate(_biomesMapEditor);
            DestroyImmediate(_mountainsMapEditor);
            DestroyImmediate(_buildingsMapEditor);
            DestroyImmediate(_resourcesMapEditor);

            DebugPlane.Destroy();
            DebugMesh?.Destroy();

            Undo.undoRedoPerformed -= UndoRedoPerformed;
        }

        bool IStepEditor.OnInspectorGUI()
        {
            var planeDirty = false;
            var stepDirty = false;
            var meshSizeDirty = false;
            var meshDirty = false;
            var entitiesDirty = false;
            var fullUpdate = true;

            var step = Step;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Toggle(step == 1, "1: World Basics", GUI.skin.button))
            {
                step = 1;
            }
            else if (step == 1)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 2, "2: World Map", GUI.skin.button))
            {
                step = 2;
            }
            else if (step == 2)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 3, "3: Biomes", GUI.skin.button))
            {
                step = 3;
            }
            else if (step == 3)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 4, "4: Spawn Area", GUI.skin.button))
            {
                step = 4;
            }
            else if (step == 4)
            {
                step = 0;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Toggle(step == 5, "5: Mountains", GUI.skin.button))
            {
                step = 5;
            }
            else if (step == 5)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 6, "6: Buildings", GUI.skin.button))
            {
                step = 6;
            }
            else if (step == 6)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 7, "7: Resources", GUI.skin.button))
            {
                step = 7;
            }
            else if (step == 7)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 8, "8: Export", GUI.skin.button))
            {
                step = 8;
            }
            else if (step == 8)
            {
                step = 0;
            }
            EditorGUILayout.EndHorizontal();

            if (Step != step)
            {
                switch (Step)
                {
                    case 2:
                        DestroyImmediate(_worldMapEditor);
                        _worldMapEditor = null;
                        break;
                    case 3:
                    case 4:
                        DestroyImmediate(_biomesMapEditor);
                        _biomesMapEditor = null;
                        break;
                    case 5:
                        (_mountainsMapEditor as MountainsMapDefinitionCustomEditor)?.Deselect();
                        break;
                    case 6:
                        DestroyImmediate(_buildingsMapEditor);
                        _buildingsMapEditor = null;
                        break;
                    case 7:
                        DestroyImmediate(_resourcesMapEditor);
                        _resourcesMapEditor = null;
                        break;
                }
            }

            EditorGUILayout.Separator();

            switch (step)
            {
                case 1:
                    serializedObject.Update();
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(SizeProperty);
                    if (EditorGUI.EndChangeCheck())
                    {
                        OnSizeChanged();
                        planeDirty = true;
                    }
                    EditorGUILayout.PropertyField(LandCurveProperty);
                    EditorGUILayout.PropertyField(NoiseInfluenceProperty);
                    EditorGUILayout.PropertyField(SeaLevelProperty);
                    serializedObject.ApplyModifiedProperties();

                    break;
                case 2:
                    CreateCachedEditor(WorldMapProperty.objectReferenceValue, typeof(WorldMapDefinitionCustomEditor), ref _worldMapEditor);

                    if ((_worldMapEditor as IStepEditor)?.OnInspectorGUI() ?? false)
                    {
                        planeDirty = true;
                    }

                    break;
                case 3:
                    var newEditor = _biomesMapEditor == null;
                    CreateCachedEditor(BiomesMapProperty.objectReferenceValue, typeof(BiomesMapCustomBiomesEditor), ref _biomesMapEditor);
                    if (newEditor)
                    {
                        var biomesMapCustomBiomesEditor = ((BiomesMapCustomBiomesEditor)_biomesMapEditor);
                        biomesMapCustomBiomesEditor.WorldDefinition = target as WorldDefinition;
                        biomesMapCustomBiomesEditor.WorldSize = SizeProperty.vector2IntValue;
                    }
                    if ((_biomesMapEditor as IStepEditor)?.OnInspectorGUI() ?? false)
                    {
                        planeDirty = true;
                        fullUpdate = false;
                    }

                    break;
                case 4:
                    CreateCachedEditor(BiomesMapProperty.objectReferenceValue, typeof(BiomesMapCustomSpawnEditor), ref _biomesMapEditor);

                    if ((_biomesMapEditor as IStepEditor)?.OnInspectorGUI() ?? false)
                    {
                        planeDirty = true;
                        fullUpdate = false;
                    }

                    break;
                case 5:
                    (_mountainsMapEditor as IStepEditor)?.OnInspectorGUI();

                    break;
                case 6:
                    CreateCachedEditor(BuildingsMapProperty.objectReferenceValue, typeof(BuildingsMapCustomEditor), ref _buildingsMapEditor);

                    (_buildingsMapEditor as IStepEditor)?.OnInspectorGUI();

                    break;
                case 7:
                    CreateCachedEditor(ResourcesMapProperty.objectReferenceValue, typeof(ResourcesMapCustomEditor), ref _resourcesMapEditor);

                    if ((_resourcesMapEditor as IStepEditor)?.OnInspectorGUI() ?? false)
                    {
                        planeDirty = true;
                    }

                    break;
                case 8:
                    serializedObject.Update();
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(RegionIndexProperty);
                    EditorGUILayout.PropertyField(RegionCountProperty);
                    serializedObject.ApplyModifiedProperties();
                    EditorGUILayout.Space();

                    if (GUILayout.Button("Upload"))
                    {
                        EditorUtility.DisplayDialog("Use SpacetimeDBManager", $"Uploads now go through the SpacetimeDBManager window", "Ok");
                        SpacetimeDBWindow.OpenSpacetimeDBWindow();
                    }
                    if (GUILayout.Button("Preview"))
                    {
                        var start = DateTime.UtcNow;
                        var def = new WorldGenWorldDefinition(target as WorldDefinition, true);
                        Debug.Log("** Creating Server Definition took " + DateTime.UtcNow.Subtract(start).TotalSeconds);
                    }
                    // if (GUILayout.Button("Generate World"))
                    // {
                    //     var graph = new WorldGraph(target as WorldDefinition);
                    //     graph.ComputeBuildings();
                    //     graph.ComputeResources();
                    // }

                    break;
            }

            EditorGUILayout.Separator();
            EditorGUILayout.Separator();

            DebugPlaneFoldout = EditorGUILayout.Foldout(DebugPlaneFoldout, "Debug Plane");
            if (DebugPlaneFoldout)
            {
                EditorGUI.BeginChangeCheck();
                DebugTextureStep = EditorGUILayout.IntSlider("Step", DebugTextureStep, 1, 128);
                if (EditorGUI.EndChangeCheck())
                {
                    DebugPlane.SetStep(DebugTextureStep);
                    stepDirty = true;
                }

                EditorGUI.BeginChangeCheck();
                DebugTextureShowSpawnArea = EditorGUILayout.ToggleLeft("Show Spawn Area", DebugTextureShowSpawnArea);
                if (DebugTextureShowSpawnArea)
                {
                    WorldPreview.SpawnColor = EditorGUILayout.ColorField("Spawn Color", WorldPreview.SpawnColor);
                }
                DebugTextureShowStep = EditorGUILayout.ToggleLeft("Debug Current Step", DebugTextureShowStep);
                if (DebugTextureShowStep)
                {
                    DebugTextureShowBiomes = EditorGUILayout.ToggleLeft("Show Biomes", DebugTextureShowBiomes);
                    DebugTextureColorNoise = EditorGUILayout.ToggleLeft("Colorize Noise", DebugTextureColorNoise);
                    if (DebugTextureColorNoise)
                    {
                        GUI.enabled = false;
                        EditorGUILayout.GradientField(WorldPreview.Gradient);
                        GUI.enabled = true;
                    }
                }

                DebugTextureShowChunks = EditorGUILayout.ToggleLeft("Show Chunks", DebugTextureShowChunks);
                DebugTextureWaterAlpha = EditorGUILayout.Slider("Water Alpha", DebugTextureWaterAlpha, 0, 1);
                LandshapeShader = EditorGUILayout.ObjectField("Landshape Shader", LandshapeShader, typeof(Shader), false) as Shader;

                if (EditorGUI.EndChangeCheck())
                {
                    planeDirty = true;
                }
            }

            DebugMeshFoldout = EditorGUILayout.Foldout(DebugMeshFoldout, "Debug Mesh");
            if (DebugMeshFoldout)
            {
                if (EditorGUILayout.ToggleLeft("Show", ShowMesh))
                {
                    ShowMesh = true;
                }
                else if (ShowMesh)
                {
                    ShowMesh = false;
                    if (DebugMesh != null)
                    {
                        DebugMesh.Destroy();
                        DebugMesh = null;
                    }
                }

                GUI.enabled = ShowMesh;
                WorldDebugMesh.Radius = EditorGUILayout.IntSlider("Radius", WorldDebugMesh.Radius, 16, 128);
                ShowViewDistance = EditorGUILayout.ToggleLeft("Show View Distance", ShowViewDistance);
                GUI.enabled = ShowViewDistance;
                ViewDistance = EditorGUILayout.IntSlider("Radius", ViewDistance, 16, 256);
                ShowEntities = EditorGUILayout.ToggleLeft("Show Entities", ShowEntities);
                GUI.enabled = ShowMesh && ShowEntities;
                ShowEntityFootprints = EditorGUILayout.ToggleLeft("Show Entity Footprints", ShowEntityFootprints);
                FootprintPreview = EditorGUILayout.ObjectField("Footprint Preview Prefab", FootprintPreview, typeof(GameObject), false) as GameObject;
                EditorGUI.BeginChangeCheck();
                if (EditorGUI.EndChangeCheck())
                {
                    meshSizeDirty = true;
                }
                GUI.enabled = ShowMesh && ShowEntities;
                WorldDebugMesh.PoolsSize = EditorGUILayout.IntSlider("Resources Pools Size", WorldDebugMesh.PoolsSize, 1, 2048);
                GUI.enabled = ShowMesh;
                if (GUILayout.Button("Update"))
                {
                    meshDirty = true;
                    entitiesDirty = true;
                }

                GUI.enabled = ShowMesh && ShowEntities;
                if (GUILayout.Button("Update Entities"))
                {
                    entitiesDirty = true;
                }

                GUI.enabled = ShowMesh;

                EditorGUILayout.Space();

                if (GUILayout.Button("Center scene-view camera on mesh"))
                {
                    var sceneView = SceneView.lastActiveSceneView;
                    if (sceneView != null && DebugMesh != null)
                    {
                        sceneView.Frame(DebugMesh.Bounds, false);
                    }
                }

                if (GUILayout.Button("Center mesh on scene-view camera"))
                {
                    var sceneView = SceneView.lastActiveSceneView;
                    if (sceneView != null && DebugMesh != null)
                    {
                        DebugMesh.Position = new Vector3(sceneView.camera.transform.position.x, 0f, sceneView.camera.transform.position.z);
                    }
                }
                GUI.enabled = true;
            }

            if (step != Step && DebugTextureShowStep)
            {
                planeDirty = true;
            }

            if (planeDirty || stepDirty)
            {
                UpdateDebugPlane(step, false, fullUpdate);
            }

            if (ShowMesh)
            {
                if (meshDirty)
                {
                    if (DebugMesh == null)
                    {
                        DebugMesh = new WorldDebugMesh(SizeProperty.vector2IntValue);
                    }

                    DebugMesh?.Update(target as WorldDefinition,
                        _showEntityFootprints == true ? FootprintPreview : null, ShowEntities);
                }
                else
                {
                    if (meshSizeDirty)
                    {
                        if (DebugMesh == null)
                        {
                            DebugMesh = new WorldDebugMesh(SizeProperty.vector2IntValue);
                        }

                        DebugMesh.UpdateMesh();
                    }

                    if (ShowEntities && entitiesDirty)
                    {
                        if (DebugMesh == null)
                        {
                            DebugMesh = new WorldDebugMesh(SizeProperty.vector2IntValue);
                        }

                        DebugMesh?.UpdateEntitiesOnly(target as WorldDefinition,
                            _showEntityFootprints == true ? FootprintPreview : null);
                    }
                }
            }

            if (step != Step)
            {
                RepaintSceneView();
            }

            Step = step;

            return planeDirty || meshSizeDirty || meshDirty || entitiesDirty;
        }

        bool IStepEditor.OnSceneGUI()
        {
            Handles.DrawLines(_boundsPoints);
            if (DebugTextureShowChunks)
            {
                Handles.color = Color.magenta;
                Handles.DrawLines(_chunkPoints);
            }

            var dirty = false;
            var fullUpdate = false;
            if (_worldMapEditor is IStepEditor worldMapStepEditor)
            {
                if (worldMapStepEditor.OnSceneGUI())
                {
                    dirty = true;
                    fullUpdate = true;
                }
            }
            if (_biomesMapEditor is IStepEditor biomesMapsStepEditor)
            {
                if (biomesMapsStepEditor.OnSceneGUI())
                {
                    dirty = true;
                }
            }
            if (_mountainsMapEditor is IStepEditor mountainsMapsStepEditor)
            {
                mountainsMapsStepEditor.OnSceneGUI();
            }
            if (_buildingsMapEditor is IStepEditor buildingsMapsStepEditor)
            {
                buildingsMapsStepEditor.OnSceneGUI();
            }

            if (dirty)
            {
                UpdateDebugPlane(Step, true, fullUpdate);
            }

            DrawMeshHandles();
            DebugMesh?.CheckDirtyEntities();
            return dirty;
        }

        private void UndoRedoPerformed()
        {
            UpdateDebugPlane(Step);
        }

        private void UpdateDebugPlane(int step, bool fromOnSceneGUI = false, bool fullUpdate = true)
        {
            var plotType = WorldPreview.PlotType.Basic;
            var extra = -1;
            HashSet<int> changedChunkIndices = null;

            switch (step)
            {
                case 2:
                    plotType = WorldPreview.PlotType.ShapesOnly;
                    break;
                case 3:
                    if (_biomesMapEditor is BiomesMapCustomBiomesEditor biomesEditor)
                    {
                        plotType = biomesEditor.GetPlotType();

                        if (fromOnSceneGUI)
                        {
                            changedChunkIndices = biomesEditor.PaintedChunkIndices;
                        }
                    }
                    break;
                case 4:
                    if (fromOnSceneGUI && _biomesMapEditor is BiomesMapCustomEditor spawnEditor)
                    {
                        changedChunkIndices = spawnEditor.PaintedChunkIndices;
                    }
                    break;
                case 7:
                    if (_resourcesMapEditor is ResourcesMapCustomEditor editor && editor.SelectedIndex >= 0)
                    {
                        plotType = WorldPreview.PlotType.ResourcesNoise;
                        extra = editor.SelectedIndex;
                    }
                    break;
            }

            if (fromOnSceneGUI && changedChunkIndices != null)
            {
                DebugPlane.UpdateChunks(plotType, DebugTextureShowSpawnArea, DebugTextureShowStep,
                    DebugTextureShowBiomes, DebugTextureColorNoise, DebugTextureWaterAlpha, extra, changedChunkIndices);
                return;
            }

            DebugPlane.Update(plotType, DebugTextureShowSpawnArea, DebugTextureShowStep, DebugTextureShowBiomes,
                DebugTextureColorNoise, DebugTextureWaterAlpha, extra, fullUpdate);
        }

        private void OnSizeChanged()
        {
            var size = SizeProperty.vector2IntValue;
            var worldSize = WorldDefinition.GetWorldSize(size);
            var chunkWidth = worldSize.x / size.x;
            var chunkHeight = worldSize.y / size.y;

            _boundsPoints = new Vector3[8]
            {
                Vector3.zero,
                new Vector3(0f, 0f, worldSize.y),
                new Vector3(0f, 0f, worldSize.y),
                new Vector3(worldSize.x, 0f, worldSize.y),
                new Vector3(worldSize.x, 0f, worldSize.y),
                new Vector3(worldSize.x, 0f, 0f),
                new Vector3(worldSize.x, 0f, 0f),
                Vector3.zero
            };

            _chunkPoints = new Vector3[size.x * size.y * 8];

            for (var x = 0; x < size.x; x++)
            {
                for (var y = 0; y < size.y; y++)
                {
                    var index = (x * size.y + y) * 8;
                    var xMin = x * chunkWidth;
                    var xMax = xMin + chunkWidth;
                    var yMin = y * chunkHeight;
                    var yMax = yMin + chunkHeight;

                    _chunkPoints[index + 0] = new Vector3(xMin, 0f, yMin);
                    _chunkPoints[index + 1] = new Vector3(xMin, 0f, yMax);
                    _chunkPoints[index + 2] = new Vector3(xMin, 0f, yMax);
                    _chunkPoints[index + 3] = new Vector3(xMax, 0f, yMax);
                    _chunkPoints[index + 4] = new Vector3(xMax, 0f, yMax);
                    _chunkPoints[index + 5] = new Vector3(xMax, 0f, yMin);
                    _chunkPoints[index + 6] = new Vector3(xMax, 0f, yMin);
                    _chunkPoints[index + 7] = new Vector3(xMin, 0f, yMin);
                }
            }
        }

        private void DrawMeshHandles()
        {
            if (DebugMesh == null ||
                X_WorldGeneration.Instance.GeneratingWorld)
            {
                return;
            }

            var radius = HexCoordinates.FromOffsetCoordinates(WorldDebugMesh.Radius, 0, 0).ToCenterPosition(true).x;

            Handles.color = Color.gray;
            DebugMesh.Position = Handles.Slider2D(DebugMesh.Position, Vector3.up, Vector3.right, Vector3.forward, radius, Handles.CircleHandleCap, 0.1f);
            Handles.color = Color.white;

            if (ShowViewDistance)
            {
                var viewDistance = HexCoordinates.FromOffsetCoordinates(ViewDistance, 0, 0).ToCenterPosition(true).x;
                Handles.DrawWireDisc(DebugMesh.Position, Vector3.up, viewDistance);
            }
        }

        private static void RepaintSceneView() => SceneView.RepaintAll();
    }
}