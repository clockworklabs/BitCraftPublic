using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using Newtonsoft.Json;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using BitCraft;
using BitCraft.StaticData;
using static BitCraft.StaticData.ResourceClump;
using System.Collections;
using UnityEngine.Rendering;

namespace HexGridUtil
{
#if UNITY_EDITOR
    // Unity invokes these callbacks on the main thread, including moves and deletions.
    internal sealed class InteriorStaticDataAssetChanges : UnityEditor.AssetPostprocessor
    {
        internal static event Action Changed;

        internal static void Notify(string[] paths)
        {
            if (paths.Any(path => path.StartsWith(StaticDataHelper.StaticDataSOPath + "/", StringComparison.Ordinal) &&
                                  path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)))
                Changed?.Invoke();
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            Notify(imported.Concat(deleted).Concat(moved).Concat(movedFrom).ToArray());
        }
    }

    internal sealed class InteriorStaticDataAssetSaves : UnityEditor.AssetModificationProcessor
    {
        private static string[] OnWillSaveAssets(string[] paths)
        {
            InteriorStaticDataAssetChanges.Notify(paths);
            return paths;
        }
    }
#endif

    public interface InteriorToolAsset
    {
        public int Id { get; }
        public string DisplayName { get; }
        public string iconAssetName { get; }
        public string prefabAssetName { get; }
    }

    public class InteriorToolSceneManager : MonoBehaviour
    {
        public event InteriorSceneClickDelegate InteriorSceneLeftClickEvent;
        public event InteriorSceneClickDelegate InteriorSceneRightClickEvent;
        public BuildingSpawnToolManager ActiveBuildingSpawnToolManager { get; private set; }

        public void OnScriptHotReload()
        {
            Debug.Log($"InteriorInstanceToolCardPanelManager.OnScriptHotReload() - changed 33 44 55 66");
        }

        [SerializeField]
        private Vector2Int defaultCenterTilePosition = new Vector2Int(51, 84);

        [SerializeField]
        public DisplayPressedKey DisplayPressedKey;

        [SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("tileMarkerCreationTool")]
        public FootprintTileMarkerCreationTool TileMarkerCreationTool;

        public XZ? CenterCoordinates
        {
            get => this.centerCoordinates;
            set
            {
                this.centerCoordinates = value;

                if (value.HasValue)
                {
                    this.CenterCoordinatesRaw = HexCoordinates.FromHexCoordinateData(value.Value);
                }
            }
        }

        private XZ? centerCoordinates = null;
        public HexCoordinates CenterCoordinatesRaw { get; private set; } = HexCoordinates.FromHexCoordinateData(new XZ(0, 0));

        private FootprintMarker centerMarker;
        public HexDirection? PreviewDirection;

        public InteriorToolScenePreviewManager PreviewManager;

        [Header("Always On UI")]

        [SerializeField]
        public TMP_Text currentModeText1;

        [SerializeField]
        public TMP_Text currentModeText2;

        [SerializeField]
        public TMP_Text interiorHintText;

        [SerializeField]
        public GameObject interiorShapeHints;

        [Header("Shared UI")]
        [SerializeField]
        public GameObject warningContainer;

        [SerializeField]
        public TMP_Text warningText;

        [Header("Feature Managers")]

        [SerializeField]
        private InteriorToolOpenCategoryButtonManager interiorToolOpenCategoryButtonManager;
        [SerializeField]
        private InteriorShapeToolCardPanelManager interiorShapePanelManager;

        [SerializeField]
        private InteriorInstanceToolCardPanelManager interiorInstancePanelManager;

        [SerializeField]
        private InteriorInstanceToolBuildingListPanelManager interiorInstanceToolBuildingListPanelManager;

        [SerializeField]
        private InteriorInstanceToolResourceClumpsListPanelManager interiorInstanceToolResourceClumpsListPanelManager;

        [SerializeField]
        private InteriorInstanceToolResourcesListPanelManager interiorInstanceToolResourcesListPanelManager;

        [SerializeField]
        private InteriorInstanceToolLootChestListPanelManager interiorInstanceToolLootChestListPanelManager;

        [SerializeField]
        private InteriorInstanceToolPavingListPanelManager interiorInstanceToolPavingListPanelManager;

        [SerializeField]
        private BuildingSpawnBuildingCategoryManager buildingSpawnBuildingCategoryManager;

        [SerializeField]
        private InteriorBuildingSpawnItemsListPanelManager interiorBuildingSpawnItemsListPanelManager;

        [SerializeField] public InteriorToolSelectionManager interiorToolSelectionManager;

        [Header("User Preferences")]

        [SerializeField]
        private Toggle toggleUserAutoSave;

        [Header("Instance Groups (to toggle visibility)")]

        [SerializeField]
        private Toggle toggleShowInteriorShapeFootprints;

        [SerializeField]
        private Toggle toggleShowInteriorSpawnModels;

        [SerializeField]
        private Toggle toggleShowInteriorSpawnFootprints;

        [SerializeField]
        private Toggle toggleShowBuildingSpawnPavings;

        [SerializeField]
        private Toggle toggleShowClaimRadiusFootprints;

        [SerializeField] private Toggle toggleTilesRenderedOnModels;

        [SerializeField]
        private Transform interiorShapeFootprintsParent;

        [SerializeField]
        private Transform interiorSpawnModelsParent;

        [SerializeField]
        private Transform interiorSpawnFootprintsParent;

        public InteriorDataTool InteriorDataTool { get; private set; }

        [SerializeField]
        public InteriorToolMode1 CurrentMode1;

        [SerializeField]
        private InteriorToolMode2 currentMode2;

        public InteriorToolMode2 CurrentMode2 { get => this.currentMode2; set => this.currentMode2 = value; }
        public Toggle ToggleShowClaimRadiusFootprints => toggleShowClaimRadiusFootprints;

        [SerializeField]
        private bool didInit;

        private Dictionary<XZ, FootprintMarker> interiorShapeTiles = new Dictionary<XZ, FootprintMarker>();
        private Dictionary<XZ, List<FootprintMarker>> buildingFootprintMarkers = new Dictionary<XZ, List<FootprintMarker>>();
        private Dictionary<XZ, List<FootprintMarker>> chestFootprintMarkers = new Dictionary<XZ, List<FootprintMarker>>();
        private Dictionary<XZ, List<FootprintMarker>> pavingFootprintMarkers = new Dictionary<XZ, List<FootprintMarker>>();
        private Dictionary<XZ, List<FootprintMarker>> resourceFootprintMarkers = new Dictionary<XZ, List<FootprintMarker>>();
        private List<List<(XZ footprintWorldKey, XZ spawnOffset)>> resourceFootprintMarkersToClumps = new List<List<(XZ footprintWorldKey, XZ spawnOffset)>>();
        private List<FootprintMarker> resourceClumpPlacementMarkers = new List<FootprintMarker>();
        private Dictionary<string, List<GameObject>> toggleVisualsByTags = new Dictionary<string, List<GameObject>>();

        public void SetInteriorHint(string message)
        {
            this.interiorHintText.text = message;
        }

        public void ClearInteriorHint()
        {
            this.interiorHintText.text = string.Empty;
        }

        private Dictionary<int, GameObject> spawnedBuildings = new Dictionary<int, GameObject>();
        private Dictionary<int, GameObject> spawnedResourceClumps = new Dictionary<int, GameObject>();
        private Dictionary<int, GameObject> spawnedLootChests = new Dictionary<int, GameObject>();
        private Dictionary<int, GameObject> spawnedPavings = new Dictionary<int, GameObject>();

        private InteriorShape selectedInteriorShapeData
        {
            get => _selectedInteriorShapeData;
            set
            {
                this._selectedInteriorShapeData = value;
                this.selectedInteriorShapeIdToEdit = value?.id; // for debugging purposes to display in the inspector
            }
        }

        private InteriorShape _selectedInteriorShapeData;

        private InteriorInstance selectedInteriorInstanceData
        {
            get => _selectedInteriorInstanceData;
            set
            {
                _selectedInteriorInstanceData = value;
                this.selectedInteriorInstanceIdToEdit = value?.id;
            }
        }

        private InteriorInstance _selectedInteriorInstanceData;

        [Header("Current Edit Modes")]

        [SerializeField, ReadOnly]
        private bool isEditing;

        [SerializeField, ReadOnly]
        private int? selectedInteriorShapeIdToEdit;

        [SerializeField, ReadOnly]
        private int? selectedInteriorInstanceIdToEdit;

        public int? SelectedResourceClumpsIdToEdit
        {
            get
            {
                Debug.Log($"[Resource Clump Id] GET SelectedResourceClumpsIdToEdit : {selectedResourceClumpsIdToEdit}");
                return selectedResourceClumpsIdToEdit;
            }
            set
            {
                Debug.Log($"[Resource Clump Id] SET SelectedResourceClumpsIdToEdit : {value} , previous : {selectedResourceClumpsIdToEdit}");
                selectedResourceClumpsIdToEdit = value;
            }
        }

        private int? selectedResourceClumpsIdToEdit;

        public bool SaveEnabled
        {
            get => this.toggleUserAutoSave.isOn && this.saveEnabledByLogic;
            set
            {
                Debug.Log($"InteriorToolSceneManager.SaveEnabled: {this.saveEnabledByLogic} -> {value}");
                this.saveEnabledByLogic = value;
            }
        }

        [Header("Debug - Read Onlys")]

        [SerializeField, ReadOnly]
        private bool saveEnabledByLogic = true;

        [SerializeField, ReadOnly]
        private bool didFinishSpawn;

        private bool refreshingStaticData;

        [SerializeField, ReadOnly]
        private bool staticDataRefreshPending;

        [SerializeField, ReadOnly]
        private bool initializingStaticData;

        private bool allowEditWalkableTiles;
        public int? SelectedInstanceBuildingIdToPlace;
        public int? SelectedInstanceResourceIdToPlace;
        public int? SelectedInstanceResourceClumpsIdToPlace
        {
            get
            {
                Debug.Log($"[Resource Clump Id] GET SelectedInstanceResourceClumpsIdToPlace : {selectedInstanceResourceClumpsIdToPlace}");
                return selectedInstanceResourceClumpsIdToPlace;
            }
            set
            {
                Debug.Log($"[Resource Clump Id] SET SelectedInstanceResourceClumpsIdToPlace : {value} , previous : {selectedInstanceResourceClumpsIdToPlace}");
                selectedInstanceResourceClumpsIdToPlace = value;
            }
        }

        public int? selectedInstanceResourceClumpsIdToPlace;

        public int? SelectedInstanceLootChestIdToPlace;

        public int? SelectedInstancePavingIdToPlace;

        // Repositories
        private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();
        private IEnumerable<Resource> resources => StaticDataCache<Resource>.Get();
        private IEnumerable<ResourceClump> resourceClumps => StaticDataCache<ResourceClump>.Get();
        private IEnumerable<InteriorShape> interiorShapes => StaticDataCache<InteriorShape>.Get();
        private IEnumerable<InteriorSpawn> interiorSpawns => StaticDataCache<InteriorSpawn>.Get();
        private IEnumerable<LootChest> lootChests => StaticDataCache<LootChest>.Get();
        private IEnumerable<Paving> pavings => StaticDataCache<Paving>.Get();

        private T TryGet<T>(IEnumerable<T> items, int? id) where T : StaticDataScriptableObject
        {
            if (!id.HasValue)
            {
                return null;
            }

            return items.SingleOrDefault(x => x.id == id.Value);
        }

        private void Awake()
        {
            Assert.IsNotNull(this.DisplayPressedKey);
            Assert.IsNotNull(this.warningContainer);
            Assert.IsNotNull(this.warningText);
            Assert.IsNotNull(this.currentModeText1);
            Assert.IsNotNull(this.currentModeText2);
            Assert.IsNotNull(this.interiorHintText);

            this.interiorHintText.text = string.Empty;

            this.toggleShowInteriorShapeFootprints.onValueChanged.AddListener(x => OnToggleShowInstanceGroup(this.interiorShapeFootprintsParent, x));
            this.toggleShowInteriorSpawnFootprints.onValueChanged.AddListener(x => OnToggleShowInstanceGroup(this.interiorSpawnFootprintsParent, x));
            this.toggleShowInteriorSpawnModels.onValueChanged.AddListener(x => OnToggleShowInstanceGroup(this.interiorSpawnModelsParent, x));
            this.toggleShowClaimRadiusFootprints.onValueChanged.AddListener(OnToggleDisplayClaimRadius);

            interiorToolSelectionManager.OnMoveSelectedPositions += OnMoveSelectedPositions;

            this.DisplayPressedKey.HideImmediate();

            this.saveEnabledByLogic = true; // start as true by default
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            InteriorStaticDataAssetChanges.Changed -= QueueStaticDataRefresh;
            InteriorStaticDataAssetChanges.Changed += QueueStaticDataRefresh;
#endif
            staticDataRefreshPending = true;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            InteriorStaticDataAssetChanges.Changed -= QueueStaticDataRefresh;
#endif
        }

        private void QueueStaticDataRefresh()
        {
            if (!refreshingStaticData)
                staticDataRefreshPending = true;
        }

        private bool CanRefreshStaticData()
        {
            if (InteriorDataTool == null || !didInit || initializingStaticData || refreshingStaticData ||
                InteriorDataTool.IsSaving || isEditing)
                return false;
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
                return false;
#endif
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected == null || (selected.GetComponentInChildren<TMP_InputField>() == null &&
                                        selected.GetComponentInChildren<InputField>() == null);
        }
        private void OnToggleShowInstanceGroup(Transform groupParent, bool newActiveState)
        {
            groupParent.gameObject.SetActive(newActiveState);
        }

        private IEnumerator Start()
        {
            Debug.Log($"Hex: {HexDirection.N} -> {HexDirection.N.Forward()}");
            Debug.Log($"Hex: {HexDirection.E} -> {HexDirection.E.Forward()}");
            Debug.Log($"Hex: {HexDirection.S} -> {HexDirection.S.Forward()}");

            this.warningContainer.SetActive(false);

            this.initializingStaticData = true;
            this.saveEnabledByLogic = false;

            this.InteriorDataTool = new InteriorDataTool();

            this.InteriorDataTool.Initialize();

            this.interiorShapePanelManager.Initialize(this, this.InteriorDataTool, this.warningContainer, this.warningText);
            this.interiorInstancePanelManager.Initialize(this, this.InteriorDataTool, this.warningContainer, this.warningText);
            this.interiorInstanceToolBuildingListPanelManager.Initialize(this, this.InteriorDataTool);
            this.interiorInstanceToolResourceClumpsListPanelManager.Initialize(this);
            this.interiorInstanceToolResourcesListPanelManager.Initialize(this, this.InteriorDataTool);
            this.interiorInstanceToolLootChestListPanelManager.Initialize(this);
            this.interiorInstanceToolPavingListPanelManager.Initialize(this);

            // Building Spawns
            this.buildingSpawnBuildingCategoryManager.Initialize(this);
            this.interiorBuildingSpawnItemsListPanelManager.Initialize(this);

            this.saveEnabledByLogic = true;
            this.initializingStaticData = false;

            this.staticDataRefreshPending = false;

            Init();

            SetCenterMode();
            OnMouseClickOnGrid(HexCoordinates.FromHexCoordinateData(this.defaultCenterTilePosition));

            // Valid Values : [ null, $"Building_{building.id}", $"Resource_{resource.id}"]
            (bool hasEntry, InteriorToolTypes type, int id) = InteriorDataTool.GetEditorRecentHistory();

            if (hasEntry)
            {
                // Wait for a frame to complete the initialization steps from the other classes.
                // For instance, InteriorToolOpenCategoryButtonManager.Start() will invoke OpenInteriorShapeButton.onClick, which will interiorToolSceneManager.ResetAllData() and displaying UI.
                yield return null;

                this.interiorToolOpenCategoryButtonManager.CloseAll();

                switch (type)
                {
                    case InteriorToolTypes.InteriorShape:
                        {
                            InteriorShape data = StaticDataCache<InteriorShape>.Get().FirstOrDefault(x => x.id == id);
                            XZ center = this.centerCoordinates.Value;
                            EnterInteriorShapeEditMode(data, center);
                            break;
                        }
                    case InteriorToolTypes.InteriorInstance:
                        {
                            InteriorInstance data = StaticDataCache<InteriorInstance>.Get().FirstOrDefault(x => x.id == id);
                            EnterInteriorInstanceEditMode(data);
                            break;
                        }
                    case InteriorToolTypes.ResourceClump:
                        {
                            EnterResourceClumpsEditMode(id);
                            break;
                        }
                    case InteriorToolTypes.BuildingSpawns:
                        {
                            // EnterResourceClumpsEditMode(id);
                            break;
                        }
                    default:
                        {
                            throw new Exception($"Unexpected Value found for type : {type.ToString()}");
                        }
                }
            }
        }

        private void Update()
        {
            this.currentModeText1.text = this.CurrentMode1.ToString();
            this.currentModeText2.text = this.CurrentMode2.ToString();


            if (staticDataRefreshPending && CanRefreshStaticData())
            {
                staticDataRefreshPending = false;
                refreshingStaticData = true;
                try
                {
                    StaticDataCache.RefreshAll();
                    this.InteriorDataTool.Initialize();
                    this.interiorShapePanelManager.Initialize(this, this.InteriorDataTool, this.warningContainer, this.warningText);
                    this.interiorInstancePanelManager.Initialize(this, this.InteriorDataTool, this.warningContainer, this.warningText);
                    this.interiorInstanceToolBuildingListPanelManager.Initialize(this, this.InteriorDataTool);
                    this.interiorInstanceToolResourceClumpsListPanelManager.Initialize(this);
                    this.interiorInstanceToolResourcesListPanelManager.Initialize(this, this.InteriorDataTool);
                    this.interiorInstanceToolLootChestListPanelManager.Initialize(this);
                    this.interiorInstanceToolPavingListPanelManager.Initialize(this);
                    this.buildingSpawnBuildingCategoryManager.Initialize(this);
                    this.interiorBuildingSpawnItemsListPanelManager.Initialize(this);
                }
                finally
                {
                    refreshingStaticData = false;
                }
            }
            RefreshInputTooltip();
            HandleAltHover();
        }

        public TMP_Text TooltipText;
        public GameObject TooltipContainer;

        private void RefreshInputTooltip()
        {
            var tooltipText = string.Empty;
            switch (currentMode2)
            {
                case InteriorToolMode2.InteriorInstance:
                case InteriorToolMode2.PlaceBuildingSpawnBuilding:
                    {
                        tooltipText = interiorToolSelectionManager.GetTooltipText();
                        break;
                    }
            }

            if (!TooltipText.text.Equals(tooltipText))
            {
                TooltipText.text = tooltipText;
            }

            var isActive = !string.IsNullOrEmpty(tooltipText);
            if (TooltipContainer.activeInHierarchy != isActive)
            {
                TooltipContainer.SetActive(isActive);
            }
        }

        public void EnterInteriorShapeEditMode(InteriorShape selectedData, XZ centerCoordinates)
        {
            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.InteriorShape, selectedData.id);

            // Hide Active Large Panels
            HideLargeCategoryPanels();

            // Clear Previous Data
            ResetAllData();

            this.isEditing = true;

            // Set Hints
            this.interiorShapeHints.SetActive(true);

            // Needed to spawn tiles
            this.allowEditWalkableTiles = true;
            this.currentMode2 = InteriorToolMode2.InteriorShape;

            // Cache Data
            this.selectedInteriorShapeData = selectedData;

            // Load data
            this.SaveEnabled = false;
            SpawnInteriorShapeTiles(selectedData);

            // Batch Save
            this.SaveEnabled = true;
            if (this.SaveEnabled)
            {
                InteriorDataTool.SaveItem(selectedData, this.SaveEnabled);
            }
        }

        public void EnterResourceClumpsEditMode(int? resourceClumpId)
        {
            ResourceClump resourceClump = TryGet(this.resourceClumps, resourceClumpId);

            Assert.IsNotNull(resourceClump);

            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.ResourceClump, resourceClump.id);

            // Hide Active Large Panels
            HideLargeCategoryPanels();

            // Clear Previous Data
            ResetAllData();

            this.isEditing = true;

            // Set Hints
            this.interiorShapeHints.SetActive(false);

            // Needed to spawn tiles
            this.allowEditWalkableTiles = true;
            this.currentMode2 = InteriorToolMode2.ResourceClumps;

            XZ defaultOffset = new XZ(0, 0);
            // Editing a clump shows its authored coordinates without an interior-instance rotation.
            HexDirection defaultDirection = HexDirection.Ne;

            string resourceClumpName = resourceClump.DisplayName;

            // Cache Data
            Assert.IsTrue(resourceClumpId.HasValue);
            this.SelectedResourceClumpsIdToEdit = resourceClumpId;

            // Load data
            this.SaveEnabled = false;

            SpawnResourceClumpModel(0, resourceClumpId, resourceClumpName, defaultOffset, defaultDirection);

            // Batch Save
            this.SaveEnabled = true;
            InteriorDataTool.SaveItem(resourceClump, this.SaveEnabled);

        }

        private void HideLargeCategoryPanels()
        {
            this.interiorShapePanelManager.HidePanel();
            this.interiorInstancePanelManager.HidePanel();
            this.interiorInstanceToolResourceClumpsListPanelManager.HidePanel();
            this.buildingSpawnBuildingCategoryManager.HidePanel();
        }

        private void SpawnInteriorShapeTiles(InteriorShape selectedData)
        {
            this.selectedInteriorShapeData = selectedData;

            List<Footprint.Tile> tiles = selectedData.footprint.tiles;

            InteriorToolMode1 current = this.CurrentMode1;

            this.CurrentMode1 = InteriorToolMode1.AddWalkable;
            foreach (Footprint.Tile tile in tiles)
            {
                XZ footprintData = tile.xz;
                XZ positionToSpawn = footprintData + this.centerCoordinates.Value;
                HexCoordinates hex = HexCoordinates.FromFootprintCoordinates(positionToSpawn);

                OnMouseClickOnGrid(hex);
            }

            this.CurrentMode1 = current;
        }

        public void EnterInteriorInstanceEditMode(InteriorInstance selectedData)
        {
            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.InteriorInstance, selectedData.id);

            // Hide Active Large Panels
            HideLargeCategoryPanels();

            // Clear Previous Data
            ResetAllData();

            this.isEditing = true;

            // Set Hints
            this.interiorShapeHints.SetActive(false);

            // Needed to spawn tiles - and is not needed in this case
            this.allowEditWalkableTiles = false;
            this.currentMode2 = InteriorToolMode2.InteriorInstance;

            // Cache Data
            this.selectedInteriorInstanceData = selectedData;

            // Load data
            this.SaveEnabled = false;

            // Spawn Walkable Tiles
            InteriorShape interiorShape = this.interiorShapes.FirstOrDefault(x => x.id == selectedData.shape.id);

            Assert.IsNotNull(interiorShape, $"EnterInteriorInstanceEditMode() : Error while loading Insterior Instance {selectedData.id} : {selectedData.DisplayName} : Interior Shape with Id '{selectedData.shape.id}' does not exist!");

            Debug.Log($"[Footprint InteriorShape] EnterInteriorInstanceEditMode() : InteriorInstance : {selectedData.id}, {selectedData.shape.id}");
            Debug.Log($"[Footprint InteriorShape] EnterInteriorInstanceEditMode() : interiorShape : {interiorShape?.id}, {interiorShape?.DisplayName}");

            // Needed to spawn tiles
            this.allowEditWalkableTiles = true;

            SpawnInteriorShapeTiles(interiorShape);

            // Reset
            this.allowEditWalkableTiles = false;

            // Spawn Resources
            IEnumerable<InteriorSpawn> spawnItems = this.interiorSpawns.Where(x => x.interiorInstance.id == selectedData.id);

            foreach (InteriorSpawn spawn in spawnItems)
            {
                if (spawn.building != null)
                {
                    LoadBuildingModel(spawn);
                }

                if (spawn.resource != null)
                {
                    LoadResourceClumpModel(spawn);
                }

                if (spawn.chests?.Count > 0)
                {
                    LoadLootChestModel(spawn);
                }

                if (spawn.paving != null)
                {
                    LoadPavingModel(spawn);
                }
            }

            // Batch Save
            this.SaveEnabled = true;
            this.InteriorDataTool.SaveCsvItem(interiorShape);
        }

        private void LoadBuildingModel(InteriorSpawn spawn)
        {
            if (spawn.building == null)
            {
                return;
            }

            Building modelData = this.buildings.FirstOrDefault(x => x.id == spawn.building.id);
            string prefabKey = modelData.modelAssetName;

            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                return;
            }

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                if (nullablePrefab)
                {
                    this.didFinishSpawn = true;

                    GameObject instantiated = Instantiate(nullablePrefab);
                    instantiated.transform.SetParent(this.interiorSpawnModelsParent, true);

                    XZ displayPosition = this.CenterCoordinates.Value + spawn.spawnOffset;

                    // Position
                    Vector3 worldPosition = displayPosition.ToWorldPosition();
                    instantiated.transform.position = worldPosition;

                    // Rotation
                    HexDirection hexDirection = spawn.hexDirection;
                    instantiated.transform.forward = hexDirection.Forward(); // TODO: but direction 0 is North East...

                    XZ displayedKey = displayPosition;
                    if (!spawnedBuildings.TryGetValue(spawn.id, out var buildingObj))
                    {
                        spawnedBuildings.Add(spawn.id, instantiated);
                    }

                    SpawnBuildingMarkers(displayPosition, spawn, modelData);
                    Debug.Log($"[Model] InteriorToolSceneManager.LoadBuildingModel(): Loaded {instantiated.name} with {prefabKey} from spawn: {JsonConvert.SerializeObject(spawn)}, modelData {JsonConvert.SerializeObject(modelData)}");
                }
            });
        }

        private void SpawnBuildingMarkers(XZ displayPosition, InteriorSpawn spawn, Building modelData)
        {
            List<Footprint.Tile> footprint = new List<Footprint.Tile>(modelData.footprint.tiles);

            BuildingClaim buildingClaim = StaticDataCache<BuildingClaim>.Get()
                                                                        .SingleOrDefault(x =>
                                                                            x.building.id == spawn.building.id);
            if (buildingClaim != null)
            {
                List<Footprint.Tile> claimTiles =
                    BuildingSpawnToolManager.SpawnClaimFootprint(buildingClaim, footprint);
                footprint.AddRange(claimTiles);
            }

            List<Footprint.Tile> tileWorldPositions = footprint.Select(x =>
                x.RotateAround(new XZ(0, 0), spawn.hexDirection).AddPosition(spawn.spawnOffset)
                 .AddPosition(this.CenterCoordinates.Value)).ToList();

            for (int i = 0; i < tileWorldPositions.Count; i++)
            {
                Footprint.Tile tileWorldPosition = tileWorldPositions[i];

                FootprintMarker marker = SpawnMarkersAtWorldPosition(tileWorldPosition,
                    this.interiorSpawnFootprintsParent, this.buildingFootprintMarkers, displayPosition);

                marker.transform.position += new Vector3(0, 0.002f, 0);
                marker.transform.localScale *= 0.8f;

                bool isClaimRadiusTile = i >= modelData.footprint.tiles.Count;
                if (isClaimRadiusTile)
                {
                    string groupKey = BuildingSpawnToolManager.ToggleKeyClaimTile;

                    if (!this.toggleVisualsByTags.ContainsKey(groupKey))
                    {
                        this.toggleVisualsByTags[groupKey] = new List<GameObject>();
                    }

                    this.toggleVisualsByTags[groupKey].Add(marker.gameObject);

                    marker.gameObject.SetActive(toggleShowClaimRadiusFootprints.isOn);
                }
            }

            FootprintMarker debugCenterMarker =
                this.TileMarkerCreationTool.InstantiateMarkerDebug(displayPosition, Color.black, 0.6f, 0.8f);
            debugCenterMarker.name =
                $"Debug FootprintMarker Black for Building {modelData.DisplayName} at {displayPosition}";
            this.buildingFootprintMarkers[displayPosition].Add(debugCenterMarker);
        }

        private void LoadResourceClumpModel(InteriorSpawn spawn)
        {
            if (spawn.resource == null)
            {
                return;
            }

            SpawnResourceClumpModel(spawn.id, spawn.resource.id, spawn.resource.clumpName, spawn.spawnOffset, spawn.hexDirection);
        }

        /// <summary>
        /// Spawns the resource models, and the footprints of the resource models
        /// </summary>
        /// <param name="footprintContainer">One resource can contain multiple footprints, so we group the footprints as a list under (the offset of resource clump defined in the interior spawn), or (the offset of the resource instance).</param>
        private void SpawnResourceClumpModel(int id, int? resourceClumpId, string resourceClumpName, XZ spawnOffset, HexDirection clumpParentDirection)
        {
            if (!resourceClumpId.HasValue)
            {
                return;
            }

            ResourceClump resourceClump = this.resourceClumps.FirstOrDefault(x => x.id == resourceClumpId);

            if (resourceClump == null)
            {
                return;
            }

            XZ clumpParentDisplayPosition = this.CenterCoordinates.Value + spawnOffset;
            HexCoordinates parentCoordinates = clumpParentDisplayPosition.ToHexCoordinates();
            Action<List<FootprintMarker>> onComplete = (List<FootprintMarker> instantiatedMarkers) =>
            {
                this.resourceClumpPlacementMarkers.AddRange(instantiatedMarkers);
                this.didFinishSpawn = true;
            };

            InteriorToolPreviewModel model = InteriorToolScenePreviewManager.SpawnResourceClumps(this.PreviewManager.previewModelPrefab, this.TileMarkerCreationTool, resourceClump, parentCoordinates, clumpParentDirection, onComplete);

            model.transform.SetParent(this.interiorSpawnModelsParent, true);

            XZ groupWorldKey = clumpParentDisplayPosition;
            this.spawnedResourceClumps[id] = model.gameObject;
        }

        private FootprintMarker SpawnMarkersAtWorldPosition(Footprint.Tile tile, Transform parent, Dictionary<XZ, List<FootprintMarker>> instantiatedMarkers, XZ? spawnRemovalKey = null)
        {
            XZ worldCoordinates = tile.xz;
            XZ displayedKey = worldCoordinates;

            if (spawnRemovalKey.HasValue == false)
            {
                spawnRemovalKey = displayedKey;
            }

            FootprintMarker marker = this.TileMarkerCreationTool.InstantiateMarker(tile);
            marker.transform.SetParent(parent, true);
            marker.name = $"{marker.name} at Key {worldCoordinates.ToString()}";

            if (!instantiatedMarkers.ContainsKey(spawnRemovalKey.Value))
            {
                instantiatedMarkers[spawnRemovalKey.Value] = new List<FootprintMarker>();
            }

            instantiatedMarkers[spawnRemovalKey.Value].Add(marker);

            UpdateOffsetTextsItem(displayedKey, marker);

            return marker;
        }

        private void LoadLootChestModel(InteriorSpawn spawn)
        {
            if (!(spawn.chests?.Count > 0))
            {
                return;
            }

            IEnumerable<int> spawnChestIds = spawn.chests.Select(spawnChest => spawnChest.id);
            IEnumerable<LootChest> chestModels = this.lootChests.Where(x => spawnChestIds.Contains(x.id));
            LootChest modelData = chestModels.FirstOrDefault();

            string prefabKey = modelData.prefabAddress;

            Debug.Log($"[Chest] InteriorToolSceneManager.LoadLootChestModel(): Loaded modelData: {JsonConvert.SerializeObject(modelData)}");

            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                return;
            }

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                if (nullablePrefab)
                {
                    this.didFinishSpawn = true;

                    GameObject instantiated = Instantiate(nullablePrefab);
                    instantiated.transform.SetParent(this.interiorSpawnModelsParent, true);

                    XZ displayPosition = this.CenterCoordinates.Value + spawn.spawnOffset;

                    // Position
                    Vector3 worldPosition = displayPosition.ToWorldPosition();
                    instantiated.transform.position = worldPosition;

                    // Rotation
                    HexDirection hexDirection = spawn.hexDirection;
                    instantiated.transform.forward = hexDirection.Forward();

                    XZ displayedKey = displayPosition;
                    this.spawnedLootChests[spawn.id] = instantiated;

                    SpawnChestMarkers(displayPosition, modelData);

                    Debug.Log($"[Model] InteriorToolSceneManager.LoadLootChestModel(): Loaded {instantiated.name} with {prefabKey} from spawn: {JsonConvert.SerializeObject(spawn)}, modelData {JsonConvert.SerializeObject(modelData)}");
                }
            });
        }

        private void SpawnChestMarkers(XZ displayPosition, LootChest lootChest)
        {
            HexCoordinates hex = HexCoordinates.FromHexCoordinateData(displayPosition);

            Footprint.Tile tileWorldPosition = new Footprint.Tile(hex, FootprintType.Hitbox);

            FootprintMarker marker = SpawnMarkersAtWorldPosition(tileWorldPosition, this.interiorSpawnFootprintsParent, this.chestFootprintMarkers);

            marker.transform.position += new Vector3(0, 0.002f, 0);
            marker.transform.localScale *= 0.8f;

            FootprintMarker debugCenterMarker = this.TileMarkerCreationTool.InstantiateMarkerDebug(displayPosition, Color.black, 0.6f, 0.8f);
            debugCenterMarker.name = $"Debug FootprintMarker Black for LootChest {lootChest.DisplayName} at {displayPosition}";
            this.chestFootprintMarkers[displayPosition].Add(debugCenterMarker);
        }

        private void LoadPavingModel(InteriorSpawn spawn)
        {
            if (spawn.paving == null)
            {
                return;
            }

            Paving modelData = this.pavings.FirstOrDefault(x => x.id == spawn.paving.id);
            string prefabKey = modelData.prefabAssetName;

            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                return;
            }

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                if (nullablePrefab)
                {
                    this.didFinishSpawn = true;

                    GameObject instantiated = Instantiate(nullablePrefab);
                    instantiated.transform.SetParent(this.interiorSpawnModelsParent, true);

                    XZ displayPosition = this.CenterCoordinates.Value + spawn.spawnOffset;

                    // Position
                    Vector3 worldPosition = displayPosition.ToWorldPosition();
                    instantiated.transform.position = worldPosition;

                    // Rotation
                    HexDirection hexDirection = spawn.hexDirection;
                    instantiated.transform.forward = hexDirection.Forward(); // TODO: but direction 0 is North East...

                    this.spawnedPavings[spawn.id] = instantiated;

                    SpawnPavingMarkers(displayPosition);

                    Debug.Log($"[Model] InteriorToolSceneManager.LoadPavingModel(): Loaded {instantiated.name} with {prefabKey} from spawn: {JsonConvert.SerializeObject(spawn)}, modelData {JsonConvert.SerializeObject(modelData)}");
                }
            });
        }

        private void SpawnPavingMarkers(XZ displayPosition)
        {
            Footprint.Tile tileWorldPosition = new Footprint.Tile(displayPosition, FootprintType.Walkable);

            FootprintMarker marker = SpawnMarkersAtWorldPosition(tileWorldPosition, this.interiorSpawnFootprintsParent, this.pavingFootprintMarkers);

            marker.transform.position += new Vector3(0, 0.002f, 0);
            marker.transform.localScale *= 0.8f;
        }

        public void Init()
        {
            if (this.didInit)
            {
                return;
            }

            this.didInit = true;
        }

        private void OnDestroy()
        {
            OnDisable();
        }

        public void SetObjectSelectionMode()
        {
            Debug.Log($"SetObjectSelectionMode()");
            this.CurrentMode1 = InteriorToolMode1.Selection;
            this.DisplayPressedKey.Show("1 - Object Selection");
        }

        public void SetWalkableMode()
        {
            this.CurrentMode1 = InteriorToolMode1.AddWalkable;
            this.DisplayPressedKey.Show("2 - Walkable");
        }

        public void SetRotationModeLeft()
        {
            if (this.currentMode2 == InteriorToolMode2.InteriorInstance || this.currentMode2 == InteriorToolMode2.ResourceClumps)
            {
                this.CurrentMode1 = InteriorToolMode1.RotateSpawnItemLeft;
                this.DisplayPressedKey.Show("5 - Rotation (Left)");
            }
            else
            {
                this.DisplayPressedKey.Show("Rotation only allowed for Interior Instance!");
            }
        }

        public void SetRotationModeRight()
        {
            if (this.currentMode2 == InteriorToolMode2.InteriorInstance || this.currentMode2 == InteriorToolMode2.ResourceClumps)
            {
                this.CurrentMode1 = InteriorToolMode1.RotateSpawnItemRight;
                this.DisplayPressedKey.Show("6 - Rotation (Right)");
            }
            else
            {
                this.DisplayPressedKey.Show("Rotation only allowed for Interior Instance!");
            }
        }

        public void SetCenterMode()
        {
            this.CurrentMode1 = InteriorToolMode1.SetCenter;
            this.DisplayPressedKey.Show("4 - Center");
        }

        public void OnMouseClickOnGrid(HexCoordinates worldCoordinates)
        {
            if (this.PreviewManager.IsPreviewing && this.PreviewDirection.HasValue == false)
            {
                return;
            }

            XZ XZ = new XZ(worldCoordinates);
            Debug.Log($"OnMouseClickOnGrid(): coordinates: {this.CurrentMode1} with {JsonConvert.SerializeObject(XZ)}");

            XZ displayed = XZ; // Displayed on the tile space in the editor scene
            XZ source = XZ; // Saved to the data sources as if center coordinates were offset

            if (this.CenterCoordinates.HasValue)
            {
                source = source - this.CenterCoordinates.Value; // Saved to the data sources as if center coordinates were offset
            }

            XZ displayedKey = displayed;
            XZ sourceKey = source;

            switch (this.currentMode2)
            {
                case InteriorToolMode2.None:
                    HandleMouseClickForNoneSelected(worldCoordinates);
                    break;
                case InteriorToolMode2.InteriorShape:
                case InteriorToolMode2.InteriorInstance:
                    HandleMouseClickForInteriorTool(worldCoordinates);
                    break;
                case InteriorToolMode2.ResourceClumps:
                    HandleMouseClickForResourceClumps(worldCoordinates);
                    break;
                default:
                    break;

            }

            InteriorSceneLeftClickEvent?.Invoke(worldCoordinates);
        }

        private void HandleMouseClickForNoneSelected(HexCoordinates worldCoordinates)
        {
            XZ XZ = new XZ(worldCoordinates);
            // Debug.Log($"OnMouseClickOnGrid(): coordinates: {this.CurrentMode1} with {JsonConvert.SerializeObject(XZ)}");

            XZ displayed = XZ; // Displayed on the tile space in the editor scene
            XZ source = XZ; // Saved to the data sources as if center coordinates were offset

            if (this.CenterCoordinates.HasValue)
            {
                source = source - this.CenterCoordinates.Value; // Saved to the data sources as if center coordinates were offset
            }

            XZ displayedKey = displayed;
            XZ sourceKey = source;

            switch (this.CurrentMode1)
            {
                // To show UI about the object on the tile
                case InteriorToolMode1.Selection:
                    break;
                case InteriorToolMode1.SetCenter:
                    {
                        XZ previousCenter = new XZ(0, 0);

                        if (this.centerMarker != null)
                        {
                            previousCenter = this.CenterCoordinates.Value;
                            Destroy(this.centerMarker.gameObject);
                        }

                        FootprintMarker marker = this.TileMarkerCreationTool.InstantiateMarker(worldCoordinates, FootprintMode.Center);

                        this.CenterCoordinates = XZ;
                        this.centerMarker = marker;

                        marker.AlwaysRenderOnTop = true;
                        marker.transform.position += new Vector3(0, 0.08f, 0);
                        marker.Text.text = worldCoordinates.ToString();

                        if (this.selectedInteriorShapeData != null)
                        {
                            this.selectedInteriorShapeData.footprint.tiles = this.selectedInteriorShapeData.footprint.tiles.Select(x => x.AddPosition(previousCenter).AddPosition(-this.CenterCoordinates.Value)).ToList();

                            if (this.SaveEnabled)
                            {
                                this.InteriorDataTool.SaveCsvItem(this.selectedInteriorShapeData);
                            }
                        }

                        UpdateOffsetTexts();

                        break;
                    }
                default:
                    break;
            }
        }

        /// <summary>
        /// Default to direction zero: no footprint/group rotation, with the usual model-facing offset.
        /// Resource placements inside clumps count 60-degree turns; other types use HexDirection values.
        /// </summary>
        public static HexDirection GetDefaultDirectionForType(InteriorToolMode1 model)
        {
            switch (model)
            {
                case InteriorToolMode1.PlaceResourceClumps:
                case InteriorToolMode1.PlaceBuilding:
                case InteriorToolMode1.PlaceResource:
                case InteriorToolMode1.PlaceLootChest:
                    return HexDirection.Ne;
                default:
                    throw new Exception($"GetDefaultDirectionForType() : Unexpected value : {model.ToString()}");
            }
        }

        private void HandleMouseClickForInteriorTool(HexCoordinates worldCoordinates)
        {
            XZ XZ = new XZ(worldCoordinates);
            // Debug.Log($"OnMouseClickOnGrid(): coordinates: {this.CurrentMode1} with {JsonConvert.SerializeObject(XZ)}");

            XZ displayed = XZ; // Displayed on the tile space in the editor scene
            XZ source = XZ; // Saved to the data sources as if center coordinates were offset

            if (this.CenterCoordinates.HasValue)
            {
                source = source - this.CenterCoordinates.Value; // Saved to the data sources as if center coordinates were offset
            }

            XZ worldKey = displayed;
            XZ sourceKey = source;

            PreviewDirection = PreviewManager.currentHexDirection;

            switch (this.CurrentMode1)
            {
                // To show UI about the object on the tile
                case InteriorToolMode1.Selection:
                    interiorToolSelectionManager.SelectPosition(worldCoordinates, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                        Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
                    break;
                case InteriorToolMode1.AddWalkable:
                    {
                        if (this.selectedInteriorShapeData == null)
                        {
                            this.DisplayPressedKey.Show("Select Interior Shape to place tiles");
                            break;
                        }

                        if (this.allowEditWalkableTiles == false)
                        {
                            this.DisplayPressedKey.Show("Editing Tiles is not allowed while editing Interior Instance!");
                            break;
                        }

                        if (!this.CenterCoordinates.HasValue)
                        {
                            this.DisplayPressedKey.Show("Missing Center! Can't generate tiles");
                            break;
                        }

                        void addTile(XZ displayed2, bool autosave)
                        {
                            // Spawn Marker
                            if (this.interiorShapeTiles.ContainsKey(displayed2) == false)
                            {
                                FootprintMarker marker = this.TileMarkerCreationTool.InstantiateMarker(displayed2, FootprintMode.Walkable);
                                marker.transform.SetParent(this.interiorShapeFootprintsParent, true);
                                this.interiorShapeTiles.Add(displayed2, marker);
                                UpdateOffsetTextsItem(displayed2, marker);
                            }

                            var source2 = displayed2;
                            if (this.CenterCoordinates.HasValue)
                            {
                                source2 = source2 - this.CenterCoordinates.Value; // Saved to the data sources as if center coordinates were offset
                            }

                            // May be contained in the list but tiles are not spawned if we are just loading the csv data into the scene
                            if (this.selectedInteriorShapeData.footprint.tiles.Any(x => x.EqualPositions(source2)) == false)
                            {
                                Footprint.Tile sourceFootprintData = new Footprint.Tile(source2, FootprintType.Walkable);
                                this.selectedInteriorShapeData.footprint.tiles.Add(sourceFootprintData);

                                if (autosave && this.SaveEnabled)
                                {
                                    this.InteriorDataTool.SaveCsvItem(this.selectedInteriorShapeData);
                                }

                                Assert.IsTrue(this.CenterCoordinates.HasValue, "This is required when entering interior shape entering mode, to place building model at the right position");
                            }
                        }

                        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                        {
                            var tiles = interiorShapeTiles.Keys.Select(c => (SmallHexTile)c.ToHexCoordinates()).ToList();
                            var startCount = tiles.Count;
                            SmallHexTile.FloodFillWithinPerimiter(tiles, (SmallHexTile)worldKey.ToHexCoordinates(), 10000);
                            for (int i = startCount; i < tiles.Count; i++)
                            {
                                var tile = tiles[i];
                                addTile(new XZ(tile.Coordinates), false);
                            }
                            if (this.SaveEnabled)
                            {
                                this.InteriorDataTool.SaveCsvItem(this.selectedInteriorShapeData);
                            }
                        }
                        else
                        {
                            addTile(worldKey, true);
                        }

                        break;
                    }
                case InteriorToolMode1.SetCenter:
                    {
                        XZ previousCenter = new XZ(0, 0);

                        if (this.centerMarker != null)
                        {
                            previousCenter = this.CenterCoordinates.Value;
                            Destroy(this.centerMarker.gameObject);
                        }

                        FootprintMarker marker = this.TileMarkerCreationTool.InstantiateMarker(worldCoordinates, FootprintMode.Center);

                        this.CenterCoordinates = XZ;
                        this.centerMarker = marker;

                        marker.AlwaysRenderOnTop = true;
                        marker.transform.position += new Vector3(0, 0.08f, 0);
                        marker.Text.text = worldCoordinates.ToString();

                        if (this.selectedInteriorShapeData != null)
                        {
                            this.selectedInteriorShapeData.footprint.tiles = this.selectedInteriorShapeData.footprint.tiles.Select(x => x.AddPosition(previousCenter).AddPosition(-this.CenterCoordinates.Value)).ToList();

                            if (this.SaveEnabled)
                            {
                                this.InteriorDataTool.SaveCsvItem(this.selectedInteriorShapeData);
                            }
                        }

                        UpdateOffsetTexts();

                        break;
                    }
                case InteriorToolMode1.PlaceBuilding:
                case InteriorToolMode1.PlaceResourceClumps:
                case InteriorToolMode1.PlaceLootChest:
                case InteriorToolMode1.PlacePaving:
                    {
                        Assert.AreEqual(InteriorToolMode2.InteriorInstance, this.currentMode2);

                        HexDirection defaultDirection = CurrentMode1 == InteriorToolMode1.PlaceResourceClumps ? HexDirection.N : (HexDirection)0;
                        HexDirection placementDirection = this.PreviewDirection.HasValue ? this.PreviewDirection.Value : defaultDirection;
                        PlaceNewInteriorSpawn(displayed, source, placementDirection, out _);

                        break;
                    }
                case InteriorToolMode1.RotateSpawnItemLeft:
                case InteriorToolMode1.RotateSpawnItemRight:
                    {
                        Assert.AreEqual(InteriorToolMode2.InteriorInstance, this.currentMode2);
                        Assert.IsNotNull(this.selectedInteriorInstanceData);

                        InteriorSpawn spawn = TryFindSpawnItemAtSourceKey(sourceKey);

                        if (spawn == null)
                        {
                            break;
                        }

                        if (!this.didFinishSpawn)
                        {
                            break;
                        }

                        HexDirection direction = spawn.hexDirection;
                        HexDirection nextDirection = direction.NextFlat();
                        HexDirection previousDirection = direction.PreviousFlat();

                        HexDirection newDirection = this.CurrentMode1 == InteriorToolMode1.RotateSpawnItemLeft ? previousDirection : nextDirection;

                        spawn.hexDirection = newDirection;
                        InteriorDataTool.SaveItem(spawn, this.SaveEnabled);

                        Debug.Log($"InteriorToolSceneManager.HandleMouseClickForResourceClumps(): Save : {this.SaveEnabled} : Saving {spawn.DisplayName} : {direction.ToString()} -> {newDirection.ToString()}");

                        this.didFinishSpawn = false;

                        InteriorToolMode1 mode1 = this.CurrentMode1; // Keep the rotate mode for easier dev flow
                        EnterInteriorInstanceEditMode(this.selectedInteriorInstanceData);
                        this.CurrentMode1 = mode1;

                        break;
                    }
                default:
                    break;
            }
        }

        private void OnMoveSelectedPositions(List<(HexCoordinates, HexCoordinates)> positionMovements)
        {
            switch (CurrentMode2)
            {
                case InteriorToolMode2.PlaceBuildingSpawnBuilding:
                    {
                        ActiveBuildingSpawnToolManager.MoveSelectedPositions(positionMovements);
                        break;
                    }
                case InteriorToolMode2.InteriorInstance:
                    {
                        foreach (var moveInfo in positionMovements)
                        {
                            var originalPosition = moveInfo.Item1;
                            var newPosition = moveInfo.Item2;

                            var offsetCoordinatesOriginal = originalPosition - this.CenterCoordinates.Value;
                            var offsetCoordinatesNew = newPosition - this.CenterCoordinates.Value;

                            //gather all entities on position
                            var spawnsAtPosition = GetInteriorSpawns(offsetCoordinatesOriginal);

                            //move transforms
                            foreach (var spawn in spawnsAtPosition)
                            {
                                //UPDATE spawn offset
                                spawn.spawnOffset = offsetCoordinatesNew;

                                var spawnId = spawn.id;
                                var displayPosition = this.CenterCoordinates.Value + spawn.spawnOffset;

                                //get new position
                                var newPositionWorld = displayPosition.ToWorldPosition();

                                if (this.spawnedBuildings.TryGetValue(spawnId, out var obj))
                                {
                                    obj.transform.position = newPositionWorld;

                                    //no buildings, remove spawn markers
                                    DestroyInteriorSpawnMarkers(originalPosition, this.buildingFootprintMarkers);
                                    var modelData = this.buildings.FirstOrDefault(x => x.id == spawn.building.id);
                                    SpawnBuildingMarkers(displayPosition, spawn, modelData);
                                }
                                else if (this.spawnedResourceClumps.TryGetValue(spawnId, out obj))
                                {
                                    obj.transform.position = newPositionWorld;
                                }
                                else if (this.spawnedLootChests.TryGetValue(spawnId, out obj))
                                {
                                    obj.transform.position = newPositionWorld;

                                    DestroyInteriorSpawnMarkers(originalPosition, this.chestFootprintMarkers);

                                    var spawnChestIds = spawn.chests.Select(spawnChest => spawnChest.id);
                                    SpawnChestMarkers(displayPosition,
                                        this.lootChests.FirstOrDefault(x => spawnChestIds.Contains(x.id)));
                                }
                                else if (this.spawnedPavings.TryGetValue(spawnId, out obj))
                                {
                                    obj.transform.position = newPositionWorld;
                                    DestroyInteriorSpawnMarkers(originalPosition, this.pavingFootprintMarkers);
                                    SpawnPavingMarkers(newPosition);
                                }

#if UNITY_EDITOR
                                UnityEditor.EditorUtility.SetDirty(spawn);
#endif
                            }
                        }

                        break;
                    }
            }

#if UNITY_EDITOR
            if (SaveEnabled)
            {
                UnityEditor.AssetDatabase.SaveAssets();
            }
#endif
        }

        public void HandleMouseClickForResourceClumps(HexCoordinates worldCoordinates)
        {
            Debug.Log($"[ResourceClumps] HandleMouseClickForResourceClumps() : {this.CurrentMode1.ToString()}");
            XZ XZ = new XZ(worldCoordinates);
            // Debug.Log($"HandleMouseClickForResourceClumps(): coordinates: {this.CurrentMode1} with {JsonConvert.SerializeObject(XZ)}");

            XZ displayedKey = XZ; // Displayed on the tile space in the editor scene
            XZ offsetKey = XZ; // Saved to the data sources as if center coordinates were offset

            if (this.CenterCoordinates.HasValue)
            {
                offsetKey = offsetKey - this.CenterCoordinates.Value; // Saved to the data sources as if center coordinates were offset
            }

            switch (this.CurrentMode1)
            {
                // To show UI about the object on the tile
                case InteriorToolMode1.Selection:
                    break;
                case InteriorToolMode1.SetCenter:
                    {
                        XZ previousCenter = new XZ(0, 0);

                        if (this.centerMarker != null)
                        {
                            previousCenter = this.CenterCoordinates.Value;
                            Destroy(this.centerMarker.gameObject);
                        }

                        FootprintMarker marker = this.TileMarkerCreationTool.InstantiateMarker(worldCoordinates, FootprintMode.Center);

                        this.CenterCoordinates = XZ;
                        this.centerMarker = marker;

                        marker.AlwaysRenderOnTop = true;
                        marker.transform.position += new Vector3(0, 0.08f, 0);
                        marker.Text.text = worldCoordinates.ToString();

                        if (this.SelectedResourceClumpsIdToEdit.HasValue)
                        {
                            ResourceClump resourceClump = this.resourceClumps.SingleOrDefault(x => x.id == this.SelectedResourceClumpsIdToEdit);

                            if (resourceClump != null)
                            {
                                foreach (Placement placement in resourceClump.placements)
                                {
                                    placement.SetXZ(placement.xz.AddPosition(-previousCenter).AddPosition(this.CenterCoordinates.Value));
                                }
                            }

                            InteriorDataTool.SaveItem(resourceClump, SaveEnabled);
                            EnterResourceClumpsEditMode(this.SelectedResourceClumpsIdToEdit);
                        }
                        else
                        {
                            UpdateOffsetTexts();
                        }

                        break;
                    }
                case InteriorToolMode1.PlaceResource:
                    {
                        Assert.AreEqual(InteriorToolMode2.ResourceClumps, this.currentMode2);

                        Assert.IsTrue(this.SelectedResourceClumpsIdToEdit.HasValue);

                        if (PlaceNewResourceClumpItem(displayedKey, offsetKey))
                        {
                            EnterResourceClumpsEditMode(this.SelectedResourceClumpsIdToEdit);
                        }

                        break;
                    }
                case InteriorToolMode1.RotateSpawnItemLeft:
                case InteriorToolMode1.RotateSpawnItemRight:
                    {
                        Assert.AreEqual(InteriorToolMode2.ResourceClumps, this.currentMode2);
                        Assert.IsTrue(this.SelectedResourceClumpsIdToEdit.HasValue);

                        ResourceClump resourceClump = TryGet(this.resourceClumps, this.SelectedResourceClumpsIdToEdit);
                        Assert.IsNotNull(resourceClump);

                        Placement? modelNullable = TryFindResourceClumpPlacementAtSourceKey(offsetKey);

                        if (modelNullable == null)
                        {
                            break;
                        }

                        if (!this.didFinishSpawn)
                        {
                            break;
                        }

                        Placement model = modelNullable.Value;

                        // Resource clump placements store counts of 60-degree turns (0..5).
                        // Normalize legacy values only when the author explicitly rotates a placement.
                        HexDirection direction = model.hexDirection;
                        int turns = Math.Max(0, model.direction) % 6;
                        HexDirection nextDirection = (HexDirection)((turns + 1) % 6);
                        HexDirection previousDirection = (HexDirection)((turns + 5) % 6);

                        HexDirection newDirection = this.CurrentMode1 == InteriorToolMode1.RotateSpawnItemLeft ? previousDirection : nextDirection;

                        Placement newModel = new Placement()
                        {
                            resource = model.resource,
                            xz = model.xz,
                            hexDirection = newDirection
                        };

                        resourceClump.ReplacePlacement(model, newModel);
                        InteriorDataTool.SaveItem(resourceClump, true);

                        Debug.Log($"InteriorToolSceneManager.HandleMouseClickForResourceClumps(): Save : {this.SaveEnabled} : Saving {resourceClump.DisplayName} : {direction.ToString()} -> {newDirection.ToString()}");

                        this.didFinishSpawn = false;

                        InteriorToolMode1 mode1 = this.CurrentMode1;
                        EnterResourceClumpsEditMode(resourceClump.id);
                        this.CurrentMode1 = mode1;

                        break;
                    }
                default:
                    break;
            }
        }

        private InteriorSpawn TryFindSpawnItemAtSourceKey(XZ offsetKey)
        {
            Assert.IsNotNull(this.selectedInteriorInstanceData);
            return this.interiorSpawns.FirstOrDefault(x => x.interiorInstance.id == this.selectedInteriorInstanceData.id && x.spawnOffset == offsetKey);
        }

        private Placement? TryFindResourceClumpPlacementAtSourceKey(XZ offsetKey)
        {
            ResourceClump resourceClump = TryGet(this.resourceClumps, this.SelectedResourceClumpsIdToEdit);
            Assert.IsNotNull(resourceClump);

            return resourceClump.placements.FirstOrDefault(x => x.xz == offsetKey);
        }

        private int GetNextInteriorSpawnId()
        {
            InteriorSpawn lastItemOfSameInterior = this.interiorSpawns.Where(x => x.interiorInstance.id == this.selectedInteriorInstanceData.id).LastOrDefault();

            int startingId = lastItemOfSameInterior?.id ?? 1;

            while (this.interiorSpawns.Any(x => x.id == startingId))
            {
                startingId += 1;
            }

            return startingId;
        }

        private bool PlaceNewInteriorSpawn(XZ displayed, XZ offset, HexDirection direction, out InteriorSpawn newSpawn)
        {
            newSpawn = null;
            Building building = TryGet(this.buildings, this.SelectedInstanceBuildingIdToPlace);
            ResourceClump resourceClumps = TryGet(this.resourceClumps, this.SelectedInstanceResourceClumpsIdToPlace);
            LootChest lootChest = TryGet(this.lootChests, this.SelectedInstanceLootChestIdToPlace);
            Paving paving = TryGet(this.pavings, this.SelectedInstancePavingIdToPlace);

            //check for duplicates
            if (interiorSpawns.Any(a =>
            {
                if (a.spawnOffset != offset ||
                   a.direction != (int)direction) return false;

                if (building != null &&
                    a.building == building)
                {
                    Debug.LogWarning($"Duplicate Building: Attempted to add duplicate building {building.DisplayName} at position {offset}");
                    return true;
                }

                if (resourceClumps != null &&
                    a.resource == resourceClumps)
                {
                    Debug.LogWarning($"Duplicate Resource: Attempted to add duplicate resource {resourceClumps.DisplayName} at position {offset}");
                    return true;
                }

                if (lootChest != null &&
                    a.chests.Any() &&
                    a.chests.All(c => c.id == lootChest.id))
                {
                    Debug.LogWarning($"Duplicate Chest: Attempted to add duplicate chest {lootChest.DisplayName} at position {offset}");
                    return true;
                }

                // Intentionally allowing to insert both data to avoid losing data
                if (paving != null &&
                    a.paving == paving)
                {
                    Debug.LogWarning($"Duplicate Paving: Attempted to add duplicate paving {paving.DisplayName} at position {offset}");
                    return true;
                }

                return false;
            }))
            {
                return false;
            }

            var spawnName = $"InteriorSpawn_{this.selectedInteriorInstanceData.DisplayName}";

            var entityName = "";
            if (building != null)
            {
                entityName = building.DisplayName;
            }
            else if (resourceClumps != null)
            {
                entityName = resourceClumps.DisplayName;
            }
            else if (lootChest != null)
            {
                entityName = lootChest.DisplayName;
            }

            if (!string.IsNullOrEmpty(entityName))
            {
                spawnName += $"_{entityName}";
            }
            else
            {
                entityName = spawnName;
            }

            newSpawn = InteriorDataTool.CreateInteriorSpawnScriptableObjectAsset(this.selectedInteriorInstanceData, spawnName);

            newSpawn.spawnName = entityName;
            newSpawn.collapseTrigger = false;

            newSpawn.chests = new List<LootChest>();
            newSpawn.spawnOffset = offset;
            newSpawn.hexDirection = direction;

            Assert.IsNotNull(this.selectedInteriorInstanceData);

            // ---- Resources

            if (building != null)
            {
                newSpawn.spawnType = InteriorSpawnType.Building;
                newSpawn.building = building;
                newSpawn.respawn = false;
            }

            // Intentionally allowing to insert both data to avoid losing data
            if (resourceClumps != null)
            {
                newSpawn.spawnType = InteriorSpawnType.Resource;
                newSpawn.resource = resourceClumps;
                newSpawn.respawn = true;
            }

            // Intentionally allowing to insert both data to avoid losing data
            if (lootChest != null)
            {
                newSpawn.spawnType = InteriorSpawnType.Chest;

                if (newSpawn.chests == null)
                {
                    newSpawn.chests = new List<LootChest>();
                }

                newSpawn.chests.Add(lootChest);
                newSpawn.respawn = true;
            }

            // Intentionally allowing to insert both data to avoid losing data
            if (paving != null)
            {
                newSpawn.spawnType = InteriorSpawnType.Paving;
                newSpawn.paving = paving;
                newSpawn.respawn = false;
            }

            // Debug.Log($"[Chest] InteriorToolSceneManager.PlaceNewInteriorSpawn(): lootChest: {JsonConvert.SerializeObject(lootChest)}");
            // Debug.Log($"[Chest] InteriorToolSceneManager.PlaceNewInteriorSpawn(): newSpawn: {JsonConvert.SerializeObject(newSpawn)}");
            // Debug.Log($"[Chest] InteriorToolSceneManager.PlaceNewInteriorSpawn(): this.SelectedInstanceLootChestIdToPlace: {this.SelectedInstanceLootChestIdToPlace}");

            // Done with data work; now we can display the instance to the game
            // null check is done within each of the load methods
            InteriorDataTool.SaveItem(newSpawn, true);
            LoadBuildingModel(newSpawn);
            LoadResourceClumpModel(newSpawn);
            LoadLootChestModel(newSpawn);
            LoadPavingModel(newSpawn);


            return newSpawn;
        }

        private bool PlaceNewResourceClumpItem(XZ displayed, XZ offset)
        {
            Assert.IsTrue(this.SelectedResourceClumpsIdToEdit.HasValue, "this.SelectedResourceClumpsIdToEdit");
            Assert.IsTrue(this.SelectedInstanceResourceIdToPlace.HasValue, "this.SelectedInstanceResourceIdToPlace");

            ResourceClump resourceClump = TryGet(this.resourceClumps, this.SelectedResourceClumpsIdToEdit);
            Resource resource = TryGet(this.resources, this.SelectedInstanceResourceIdToPlace);

            Assert.IsNotNull(resourceClump);
            Assert.IsNotNull(resource);

            if (resourceClump.placements.Any(a =>
                    a.resource == resource &&
                    a.xz == offset &&
                    a.hexDirection == this.PreviewDirection.Value))
            {
                Debug.LogWarning(
                    $"Duplicate Resource: Attempted to add duplicate resource {resource.resourceName} at position {offset}");
                return false;
            }

            // No need to create Asset, this is a struct and not a ScriptableObject
            Placement placement = new Placement
            {
                resource = resource,
                xz = offset,
                direction = (int)this.PreviewDirection.Value
            };

            resourceClump.placements.Add(placement);

            InteriorDataTool.SaveItem(resourceClump, true);

            return true;
        }

        private void DestroyInteriorSpawnMarkers(XZ worldKey, Dictionary<XZ, List<FootprintMarker>> spawnedMarkers, bool removeKey = true)
        {
            if (spawnedMarkers.ContainsKey(worldKey) == false)
            {
                return;
            }

            List<FootprintMarker> tileMarkers = spawnedMarkers[worldKey];
            foreach (FootprintMarker footprintMarker in tileMarkers)
            {
                Destroy(footprintMarker.gameObject);
            }
            spawnedMarkers[worldKey].Clear();

            if (removeKey)
            {
                spawnedMarkers.Remove(worldKey);
            }
        }

        public void OnMouseRightClickOnGrid(HexCoordinates worldCoordinates)
        {
            XZ worldCoordinateData = new XZ(worldCoordinates);
            XZ offsetCoordinates = worldCoordinateData - this.CenterCoordinates.Value;

            XZ worldKey = worldCoordinateData;

            switch (CurrentMode2)
            {
                case InteriorToolMode2.InteriorInstance:
                    {
                        bool didDestroy = false;

                        var spawns = GetInteriorSpawns(offsetCoordinates);

                        if (_hoveredLocationIndex < 0 ||
                            _hoveredLocationIndex >= spawns.Count)
                        {
                            return;
                        }

                        var spawn = spawns[_hoveredLocationIndex];
                        if (spawn == null) return;

                        var spawnId = spawn.id;

                        //delete
                        InteriorDataTool.DeleteAsset<InteriorSpawn>(spawn, this.SaveEnabled);

                        if (this.spawnedBuildings.ContainsKey(spawnId))
                        {
                            didDestroy = true;
                            Destroy(spawnedBuildings[spawnId]);
                            this.spawnedBuildings.Remove(spawnId);

                            //no buildings, remove spawn markers
                            if (spawns.Count(a => a.building != null) <= 1)
                            {
                                DestroyInteriorSpawnMarkers(worldKey, this.buildingFootprintMarkers);
                            }
                        }
                        else if (this.spawnedResourceClumps.ContainsKey(spawnId))
                        {
                            didDestroy = true;

                            Destroy(this.spawnedResourceClumps[spawnId]);
                            this.spawnedResourceClumps.Remove(spawnId);
                        }
                        else if (this.spawnedLootChests.ContainsKey(spawnId))
                        {
                            didDestroy = true;

                            Destroy(this.spawnedLootChests[spawnId]);
                            this.spawnedLootChests.Remove(spawnId);

                            if (spawns.Count(a => a.chests != null && a.chests.Any()) <= 1)
                            {
                                DestroyInteriorSpawnMarkers(worldKey, this.chestFootprintMarkers);
                            }
                        }
                        else if (this.spawnedPavings.ContainsKey(spawnId))
                        {
                            didDestroy = true;

                            Destroy(this.spawnedPavings[spawnId]);
                            this.spawnedPavings.Remove(spawnId);
                            DestroyInteriorSpawnMarkers(worldKey, this.pavingFootprintMarkers);
                        }

                        if (!didDestroy)
                        {
                            TryDestroyCenter(worldCoordinateData);
                        }

                        break;
                    }
                case InteriorToolMode2.InteriorShape:
                    {
                        bool didDestroy = false;

                        // Tiles
                        if (this.interiorShapeTiles.ContainsKey(worldKey))
                        {
                            didDestroy = true;

                            Destroy(this.interiorShapeTiles[worldKey].gameObject);
                            this.interiorShapeTiles.Remove(worldKey);

                            Footprint.Tile tile =
                                this.selectedInteriorShapeData.footprint.tiles.Single(x =>
                                    x.EqualPositions(offsetCoordinates));
                            this.selectedInteriorShapeData.footprint.tiles.Remove(tile);

                            if (this.SaveEnabled)
                            {
                                this.InteriorDataTool.SaveCsvItem(this.selectedInteriorShapeData);
                            }
                        }

                        if (!didDestroy)
                        {
                            TryDestroyCenter(worldCoordinateData);
                        }

                        break;
                    }
                case InteriorToolMode2.ResourceClumps:
                    {
                        Assert.IsTrue(this.SelectedResourceClumpsIdToEdit.HasValue);
                        ResourceClump resourceClump = TryGet(this.resourceClumps, this.SelectedResourceClumpsIdToEdit);
                        Assert.IsNotNull(resourceClump);

                        bool didDestroy = false;

                        for (int i = this.resourceFootprintMarkersToClumps.Count - 1; i >= 0; i--)
                        {
                            List<(XZ footprintWorldKey, XZ resourceSpawnOffset)> tracker =
                                this.resourceFootprintMarkersToClumps[i];

                            bool match = false;

                            foreach ((XZ footprintWorldKey, XZ resourceSpawnOffset) in tracker)
                            {
                                if (footprintWorldKey == worldKey)
                                {
                                    match = true;
                                    didDestroy = true;

                                    XZ resourceWorldPosition =
                                        resourceSpawnOffset.AddPosition(this.centerCoordinates.Value);
                                    XZ resourceWorldKey = resourceWorldPosition;
                                    DestroyResource(resourceClump, resourceWorldKey, resourceSpawnOffset);
                                }
                            }

                            if (match)
                            {
                                this.resourceFootprintMarkersToClumps.RemoveAt(i);
                            }
                        }

                        if (!didDestroy)
                        {
                            TryDestroyCenter(worldCoordinateData);
                        }

                        break;
                    }
            }

            InteriorSceneRightClickEvent?.Invoke(worldCoordinates);
        }

        public void OnMouseRightClickOnMarker(FootprintMarker marker)
        {
            if (this.CurrentMode2 == InteriorToolMode2.ResourceClumps)
            {
                Assert.IsTrue(this.SelectedResourceClumpsIdToEdit.HasValue);
                ResourceClump resourceClump = TryGet(this.resourceClumps, this.SelectedResourceClumpsIdToEdit);
                Assert.IsNotNull(resourceClump);

                if (this.resourceClumpPlacementMarkers.Contains(marker))
                {
                    if (marker.Placement.HasValue)
                    {
                        this.resourceClumpPlacementMarkers.Remove(marker);
                        DestroyResource(marker, resourceClump, marker.Placement.Value);
                    }
                }
            }
        }

        private void DestroyResource(FootprintMarker source, ResourceClump resourceClump, ResourceClump.Placement placement)
        {
            for (int i = source.ResourceClumpsToDelete.Count - 1; i >= 0; i--)
            {
                // Resource Object, Footprint Object
                Destroy(source.ResourceClumpsToDelete[i]);
            }

            resourceClump.placements.RemoveAll(x => x.xz == placement.xz);
            InteriorDataTool.SaveItem(resourceClump, this.SaveEnabled);
        }

        private void DestroyResource(ResourceClump resourceClump, XZ worldKey, XZ offsetCoordinates)
        {
            foreach (FootprintMarker marker in this.resourceFootprintMarkers[worldKey])
            {
                Destroy(marker.gameObject);
            }

            this.resourceFootprintMarkers[worldKey].Clear();
            this.resourceFootprintMarkers.Remove(worldKey);

            resourceClump.placements.RemoveAll(x => x.xz == offsetCoordinates);
            InteriorDataTool.SaveItem(resourceClump, this.SaveEnabled);
        }

        private bool TryDestroyCenter(XZ worldCoordinateData)
        {
            // Update : Seems useless to destroy centres. Also when center is null there will be errors.
            bool allowDestroyCenter = false;

            if (!allowDestroyCenter)
            {
                return false;
            }

            if (this.CenterCoordinates.HasValue && this.CenterCoordinates.Value.EqualPositions(worldCoordinateData))
            {
                Destroy(this.centerMarker.gameObject);
                this.centerMarker = null;
                this.CenterCoordinates = null;

                return true;
            }

            return false;
        }

        // User switched to another Category (Interior Shape, Interior Instance, Resource Clumps, Building Spawns)
        public void ResetSelectedInstanceSpawnData()
        {
            this.SelectedInstanceBuildingIdToPlace = null;
            this.SelectedInstanceResourceIdToPlace = null;
            this.SelectedInstanceResourceClumpsIdToPlace = null;
            this.SelectedInstanceLootChestIdToPlace = null;
            this.SelectedInstancePavingIdToPlace = null;

            PreviewManager.ClearAll();
        }

        // User Pressed ESC but not switching the placement 
        public void ResetSelectedTool()
        {
            ResetSelectedInstanceSpawnData();

            // Exit Building Spawn Mode only by pressing on the menu
            if (this.CurrentMode1 != InteriorToolMode1.PlaceBuildingSpawnBuilding)
            {
                ClearInteriorHint();

                this.CurrentMode1 = InteriorToolMode1.Selection;
            }

            interiorToolSelectionManager.Reset();
        }

        public void ResetAllData()
        {
            Debug.Log($"InteriorToolSceneManager.ResetAllData()");

            this.isEditing = false;
            this.CurrentMode1 = InteriorToolMode1.Selection;
            this.CurrentMode2 = InteriorToolMode2.None;
            this.selectedInteriorShapeData = null;
            this.selectedInteriorInstanceData = null;
            this.SelectedInstanceBuildingIdToPlace = null;
            this.SelectedInstanceResourceIdToPlace = null;
            this.SelectedInstanceResourceClumpsIdToPlace = null;
            this.SelectedInstanceLootChestIdToPlace = null;

            this.SelectedResourceClumpsIdToEdit = null;

            foreach (var pair in this.interiorShapeTiles)
            {
                Destroy(pair.Value.gameObject);
            }

            foreach (var pair in this.spawnedBuildings)
            {
                Destroy(pair.Value);
            }

            foreach (var pair in this.spawnedPavings)
            {
                Destroy(pair.Value);
            }

            foreach (var buildingFootprintMarker in this.buildingFootprintMarkers)
            {
                foreach (var footprintMarker in buildingFootprintMarker.Value)
                {
                    Destroy(footprintMarker.gameObject);
                }
            }

            Debug.Log($"[Destroy] Destroying keys {JsonConvert.SerializeObject(this.spawnedResourceClumps.Keys)}");
            foreach (var pair in this.spawnedResourceClumps)
            {
                Destroy(pair.Value);
            }

            foreach (var pair in this.spawnedLootChests)
            {
                Destroy(pair.Value);
            }

            foreach (var footprintMarkers in this.chestFootprintMarkers)
            {
                foreach (var footprintMarker in footprintMarkers.Value)
                {
                    Destroy(footprintMarker.gameObject);
                }
            }

            foreach (var footprintMarkers in this.pavingFootprintMarkers)
            {
                foreach (var footprintMarker in footprintMarkers.Value)
                {
                    Destroy(footprintMarker.gameObject);
                }
            }

            foreach (var footprintMarkers in this.resourceFootprintMarkers)
            {
                foreach (var footprintMarker in footprintMarkers.Value)
                {
                    Destroy(footprintMarker.gameObject);
                }
            }

            foreach (var footprintMarkers in this.toggleVisualsByTags)
            {
                foreach (var footprintMarker in footprintMarkers.Value)
                {
                    Destroy(footprintMarker.gameObject);
                }
            }

            this.buildingFootprintMarkers.Clear();
            this.resourceFootprintMarkers.Clear(); // for Resource Items in Resource Clump Edit Mode
            this.resourceFootprintMarkersToClumps.Clear(); // for all resources that have footprints on a tile within Resource Clump Edit Mode
            this.resourceClumpPlacementMarkers.Clear();
            this.toggleVisualsByTags.Clear();
            this.chestFootprintMarkers.Clear();
            this.pavingFootprintMarkers.Clear();

            this.interiorShapeTiles.Clear();
            this.spawnedBuildings.Clear();
            this.spawnedResourceClumps.Clear();
            this.spawnedLootChests.Clear();

            // Building Spawns
            if (this.ActiveBuildingSpawnToolManager)
            {
                this.toggleShowBuildingSpawnPavings.onValueChanged.RemoveListener(this.ActiveBuildingSpawnToolManager.OnToggleDisplayPavings);
                this.toggleShowClaimRadiusFootprints.onValueChanged.RemoveListener(this.ActiveBuildingSpawnToolManager.OnToggleDisplayClaimRadius);
                Destroy(this.ActiveBuildingSpawnToolManager.gameObject);
            }
        }

        public void UpdateOffsetTexts()
        {
            if (!CenterCoordinates.HasValue)
            {
                Debug.LogError("Missing Center! Can't generate offset texts");
            }

            this.centerMarker.Text.text = $"({this.CenterCoordinates.Value.x}, {this.CenterCoordinates.Value.z})";

            foreach (KeyValuePair<XZ, FootprintMarker> pair in this.interiorShapeTiles)
            {
                UpdateOffsetTextsItem(pair.Key, pair.Value);
            }
        }

        public void UpdateOffsetTextsItem(XZ displayedKey, FootprintMarker marker)
        {
            if (!this.CenterCoordinates.HasValue)
            {
                Debug.LogError("Missing Center! Can't generate offset texts");
            }

            XZ hex = displayedKey;
            XZ offsetHex = hex - this.CenterCoordinates.Value;

            marker.Text.enabled = true;
            marker.Text.text = $"({offsetHex.x}, {offsetHex.z})";
        }

        private bool _inGamePreview;
        public GameObject InGamePreviewObjects;
        public Light sceneDirectionalLight;
        public Volume scenePostProcessingVolume;

        public bool _generateWallsMeshInPreview;
        public bool _generateFloorInPreview;
        const int ELEVATION = 0;

        [SerializeField] private Toggle toggleInGamePreview;
        [SerializeField] private Toggle toggleGenerateFloor;
        [SerializeField] private Toggle toggleGenerateWalls;

        public List<Canvas> NonInGamePreviewCanvases;
        private bool _cachedDisplayInteriorShapeFootprints;
        private bool _cachedDisplayInteriorSpawnFootprints;
        private bool _cachedRenderBlackCenterTiles;
        private int _hoveredLocationIndex = 0;
        private int _hoveredLocationIndexMax = 0;

        public RectTransform HoveredCoordinatesObjectLabel;
        public TMP_Text HoveredCoordinatesObjectLabelText;
        public TMP_Text HoveredCoordinatesObjectTitleText;

        public void HandleAltHover()
        {
            if (Input.GetKey(KeyCode.LeftAlt) ||
                Input.GetKey(KeyCode.RightAlt))
            {
                HoveredCoordinatesObjectLabel.gameObject.SetActive(true);

                CalculateMaxHoveredLocationIndex();

                if (Input.mouseScrollDelta.y > 0)
                {
                    _hoveredLocationIndex++;
                }
                else if (Input.mouseScrollDelta.y < 0)
                {
                    _hoveredLocationIndex--;
                }

                ClampHoveredLocationIndex();

                var spawns =
                    GetInteriorSpawns(new XZ(PreviewManager.CurrentHoverCoordinates) - centerCoordinates.Value);
                if (spawns.Any())
                {
                    var spawn = spawns[_hoveredLocationIndex];
                    HoveredCoordinatesObjectLabelText.text = spawn.GetDisplayName();
                    HoveredCoordinatesObjectTitleText.text = spawn.GetTypeName();
                }
                else
                {
                    HoveredCoordinatesObjectLabelText.text = "None";
                    HoveredCoordinatesObjectTitleText.text = "Unknown";
                }
            }
            else
            {
                HoveredCoordinatesObjectLabel.gameObject.SetActive(false);
                _hoveredLocationIndex = 0;
            }
        }

        private List<InteriorSpawn> GetInteriorSpawns(XZ spawnOffset)
        {
            if (_selectedInteriorInstanceData == null)
            {
                return new List<InteriorSpawn>();
            }

            return interiorSpawns.Where(a => a.interiorInstance.id == _selectedInteriorInstanceData.id &&
                                             a.spawnOffset.EqualPositions(spawnOffset)).ToList();
        }

        public void CalculateMaxHoveredLocationIndex()
        {
            var offset = new XZ(PreviewManager.CurrentHoverCoordinates) - centerCoordinates.Value;
            var interiorSpawns = GetInteriorSpawns(offset);
            if (interiorSpawns.Any())
            {
                _hoveredLocationIndexMax = interiorSpawns.Count() - 1;
            }
            else
            {
                _hoveredLocationIndexMax = 0;
            }
        }

        public void ClampHoveredLocationIndex()
        {
            if (_hoveredLocationIndex > _hoveredLocationIndexMax)
            {
                _hoveredLocationIndex = 0;
            }
            else if (_hoveredLocationIndex < 0)
            {
                _hoveredLocationIndex = _hoveredLocationIndexMax;
            }
        }

        public void ToggleGenerateFloorFromInput()
        {
            _generateFloorInPreview = toggleGenerateFloor.isOn;
            RegenerateWallPreview();
        }

        public void ToggleGenerateWallsFromInput()
        {
            _generateWallsMeshInPreview = toggleGenerateWalls.isOn;
            RegenerateWallPreview();
        }

        public void ToggleInGamePreviewFromInput()
        {
            _inGamePreview = toggleInGamePreview.isOn;

            toggleGenerateFloor.gameObject.SetActive(_inGamePreview);
            toggleGenerateWalls.gameObject.SetActive(_inGamePreview);

            if (_inGamePreview)
            {
                this.CurrentMode1 = InteriorToolMode1.Selection;
                // this.CurrentMode2 = InteriorToolMode2.None;
                ResetSelectedInstanceSpawnData();

                _cachedDisplayInteriorShapeFootprints = toggleShowInteriorShapeFootprints.isOn;
                _cachedDisplayInteriorSpawnFootprints = toggleShowInteriorSpawnFootprints.isOn;
                _cachedRenderBlackCenterTiles = toggleTilesRenderedOnModels.isOn;

                toggleShowInteriorShapeFootprints.isOn = false;
                toggleShowInteriorSpawnFootprints.isOn = false;
                toggleTilesRenderedOnModels.isOn = false;
                sceneDirectionalLight.gameObject.SetActive(currentMode2 != InteriorToolMode2.InteriorInstance || _selectedInteriorInstanceData.defaultLighting);
                scenePostProcessingVolume.gameObject.SetActive(currentMode2 != InteriorToolMode2.InteriorInstance || _selectedInteriorInstanceData.defaultLighting);

                ToggleModelFootprints(false);
            }
            else
            {
                toggleShowInteriorShapeFootprints.isOn = _cachedDisplayInteriorShapeFootprints;
                toggleShowInteriorSpawnFootprints.isOn = _cachedDisplayInteriorSpawnFootprints;
                toggleTilesRenderedOnModels.isOn = _cachedRenderBlackCenterTiles;
                sceneDirectionalLight.gameObject.SetActive(true);
                scenePostProcessingVolume.gameObject.SetActive(true);

                ToggleModelFootprints(true);
            }

            foreach (var canvas in NonInGamePreviewCanvases)
            {
                canvas.gameObject.SetActive(!_inGamePreview);
            }

            InGamePreviewObjects.SetActive(_inGamePreview);
            Grid.Shared.gameObject.SetActive(!_inGamePreview);

            RegenerateWallPreview();
        }

        private void ToggleModelFootprints(bool b)
        {
            for (int i = 0; i < interiorSpawnModelsParent.childCount; i++)
            {
                var child = interiorSpawnModelsParent.GetChild(i);

                //apparently only resource clumps spawn footprints as children
                if (!child.name.StartsWith("[Resource Clump]")) continue;

                //Assumes that footprint is second child.
                var footPrint = child.GetChild(1);
                footPrint.gameObject.SetActive(b);
            }
        }

        private void RegenerateWallPreview()
        {
            InteriorMeshGenerator.Instance.DestroyCurrentObjects();

            if (!_inGamePreview ||

                !_generateWallsMeshInPreview &&
                !_generateFloorInPreview) return;

            var go = new GameObject("Interior");
            InteriorMeshGenerator.Instance.CurrentObject = go;

            InteriorShape interiorShape = this.interiorShapes.FirstOrDefault(x => x.id == selectedInteriorInstanceData.shape.id);
            var footprint =
                interiorShape.footprint.tiles.Select(a =>
                    new SmallHexTile(HexCoordinates.FromFootprintCoordinates(a.xz + this.centerCoordinates.Value))).ToList();
            var interiorInstance = selectedInteriorInstanceData;

            if (_generateFloorInPreview)
            {
                var floorMesh = HexMeshGenerator.GenerateFloorMesh(footprint, ELEVATION);
                var floorObject = new GameObject("InteriorFloor");
                floorObject.transform.parent = go.transform;
                floorObject.AddComponent<MeshFilter>().sharedMesh = floorMesh;
                floorObject.AddComponent<MeshCollider>();
                var mr = floorObject.AddComponent<MeshRenderer>();
                if (!string.IsNullOrEmpty(selectedInteriorInstanceData.floorMaterial))
                {
                    AddressableAssetsManager.LoadMaterial(selectedInteriorInstanceData.floorMaterial, mat =>
                    {
                        if (mat == null)
                        {
                            Debug.LogError($"Failed to load material '{interiorInstance.floorMaterial}'");
                            mat = InteriorMeshGenerator.Instance.DefaultFloorMaterial;
                        }
                        mr.sharedMaterial = mat;
                    });
                }
                else
                {
                    mr.sharedMaterial = InteriorMeshGenerator.Instance.DefaultFloorMaterial;
                }
                InteriorMeshGenerator.Instance.CurrentFloorMesh = floorMesh;
            }

            if (_generateWallsMeshInPreview)
            {
                var wallMesh = HexMeshGenerator.GenerateWallMesh(footprint,
                    new HexMeshGenerator.WallGenerationSettings()
                    {
                        WallHeight = 19f,
                        DistanceFromTileCenterMultiplierOutside = 1f,
                        DistanceFromTileCenterMultiplierHole = 1f,
                        UvScaleX = 0.2f,
                        ReverseTriangles = true,
                        InvertHoleWalls = false,
                        DontGenerateInteriorWalls = true,
                        GenerateNormals = true,
                    });
                var wallObject = new GameObject("InteriorWall");
                wallObject.transform.parent = go.transform;
                wallObject.AddComponent<MeshFilter>().sharedMesh = wallMesh;
                var mr = wallObject.AddComponent<MeshRenderer>();
                if (!string.IsNullOrEmpty(interiorInstance.wallMaterial))
                {
                    AddressableAssetsManager.LoadMaterial(interiorInstance.wallMaterial, mat =>
                    {
                        if (mat == null)
                        {
                            Debug.LogError($"Failed to load material '{interiorInstance.wallMaterial}'");
                            mat = InteriorMeshGenerator.Instance.DefaultWallMaterial;
                        }
                        mr.sharedMaterial = mat;
                    });
                }
                else
                {
                    mr.sharedMaterial = InteriorMeshGenerator.Instance.DefaultWallMaterial;
                }
                InteriorMeshGenerator.Instance.CurrentWallMesh = wallMesh;
            }
        }

        public void EnterPlaceBuildingSpawnMode(int id)
        {
            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.BuildingSpawns, id);

            // Hide Active Large Panels
            HideLargeCategoryPanels();

            // Clear Previous Data
            ResetAllData();

            // This needs to be defined after ResetAllData()
            this.CurrentMode1 = InteriorToolMode1.PlaceBuildingSpawnBuilding;
            this.currentMode2 = InteriorToolMode2.PlaceBuildingSpawnBuilding;

            this.isEditing = true;

            // Set Hints
            this.interiorShapeHints.SetActive(false);

            // Needed to spawn tiles
            this.allowEditWalkableTiles = false;

            // Edit feature will be handled by BuildingSpawnToolManager
            this.ActiveBuildingSpawnToolManager = new GameObject().AddComponent<BuildingSpawnToolManager>();
            this.ActiveBuildingSpawnToolManager.Initialize(this, id);
            this.toggleShowBuildingSpawnPavings.onValueChanged.AddListener(this.ActiveBuildingSpawnToolManager.OnToggleDisplayPavings);
            this.toggleShowClaimRadiusFootprints.onValueChanged.AddListener(this.ActiveBuildingSpawnToolManager.OnToggleDisplayClaimRadius);
        }

        public void OnToggleDisplayClaimRadius(bool shouldDisplay)
        {
            string groupKey = BuildingSpawnToolManager.ToggleKeyClaimTile;

            if (this.toggleVisualsByTags.ContainsKey(groupKey))
            {
                List<GameObject> pavingVisuals = this.toggleVisualsByTags[groupKey];

                foreach (GameObject visual in pavingVisuals)
                {
                    // These may have been deleted by users removing building instances.
                    // Unlike in BuildingSpawnToolManager, it's harder to track deleting them in this class.
                    if (visual)
                    {
                        visual.SetActive(shouldDisplay);
                    }
                }
            }
        }

        public void IncrementSelectionState()
        {
            interiorToolSelectionManager.IncrementSelectionState();
        }
    }
}