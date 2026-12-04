using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using BitCraft;
using BitCraft.StaticData;

namespace HexGridUtil
{
    public enum EntityTypeDropdownValues
    {
        Building, Resource
    }

    public class FootprintOptionDropdown : MonoBehaviour
    {
        public event Action AfterCsvSaved;
        public event Action AfterRefreshedModel;

        [SerializeField]
        private FootprintCalculator footprintCalculator;

        [SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("dropdownCsv")]
        private TMP_Dropdown dropdownEntityType;

        [SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("dropdownFootprintName")]
        private TMP_Dropdown dropdownEntityName; // Building.buildingName

        [SerializeField]
        private TMP_Dropdown dropdownMaterials;

        [SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("button")]
        private Button spawnModelButton;

        [SerializeField]
        private Button spawnFootprintMarkersButton;

        [SerializeField]
        private Button saveFootprintMarkersButton;

        [SerializeField]
        private Toggle toggleShowModelOnStart;

        [SerializeField]
        private GameObject loadedPrefab;

        [SerializeField]
        private List<Material> modelTransparencyMaterials;

        private EntityTypeDropdownValues selectedEntityType;
        private GameObject instantiatedPrefab;
        private HexCoordinates? currentCenterCoordinates;
        private Dictionary<int, Material> defaultMaterials = new Dictionary<int, Material>();

        // Static Data
        private int selectedItemIndex => this.dropdownEntityName.value;

        private StaticDataScriptableObject selectedData
        {
            get
            {
                return this.selectedDataTypeList[this.selectedItemIndex];
            }
        }

        private List<StaticDataScriptableObject> selectedDataTypeList
        {
            get
            {
                Assert.IsNotNull(this.buildings); // how is this nunll
                Assert.IsNotNull(this.resources);

                switch (this.selectedEntityType)
                {
                    case EntityTypeDropdownValues.Building:
                        return this.buildings.OfType<StaticDataScriptableObject>().ToList();
                    case EntityTypeDropdownValues.Resource:
                        return this.resources.OfType<StaticDataScriptableObject>().ToList();
                    default:
                        throw new ArgumentOutOfRangeException(this.selectedEntityType.ToString());
                }
            }
        }

        private string modelAssetName
        {
            get
            {
                switch (this.selectedEntityType)
                {
                    case EntityTypeDropdownValues.Building:
                        return this.selectedBuilding.modelAssetName;
                    case EntityTypeDropdownValues.Resource:
                        return this.selectedResource.modelAssetName;
                    default:
                        throw new ArgumentOutOfRangeException(this.selectedEntityType.ToString());
                }
            }
        }

        private Footprint modelFootprint
        {
            get
            {
                switch (this.selectedEntityType)
                {
                    case EntityTypeDropdownValues.Building:
                        return this.selectedBuilding.footprint;
                    case EntityTypeDropdownValues.Resource:
                        return this.selectedResource.footprint;
                    default:
                        throw new ArgumentOutOfRangeException(this.selectedEntityType.ToString());
                }
            }
        }

        private Building selectedBuilding => this.buildings.ElementAt(this.selectedItemIndex);
        private Resource selectedResource => this.resources.ElementAt(this.selectedItemIndex);
        private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();
        private IEnumerable<Resource> resources => StaticDataCache<Resource>.Get();

        private Renderer[] renderers;

        public bool IsBuildingPlacementMode
        {
            get
            {
                return this.selectedEntityType == EntityTypeDropdownValues.Building;
            }
        }

        public bool IsResourcePlacementMode
        {
            get
            {
                return this.selectedEntityType == EntityTypeDropdownValues.Resource;
            }
        }

        private void Awake()
        {
            Assert.AreEqual(expected: 3, actual: this.modelTransparencyMaterials.Count);

            this.footprintCalculator.OnCenterTileChanged += OnCenterTileChanged;

            this.dropdownEntityType.onValueChanged.AddListener(OnSelectEntityType);
            this.dropdownEntityName.onValueChanged.AddListener(OnEntityWithFootprintSelected);

            this.dropdownEntityType.options.Clear();
            this.dropdownEntityType.AddOptions(new List<string>() { "Building", "Resource" });
            this.dropdownEntityType.value = 0;

            this.dropdownMaterials.options.Clear();
            this.dropdownMaterials.AddOptions(new List<string>() { "Opaque", "Transparent (Temp)", "Hidden" });
            this.dropdownMaterials.value = 0;
            this.dropdownMaterials.onValueChanged.AddListener(OnMaterialSelected);

            this.spawnModelButton.onClick.AddListener(OnClickSpawnPrefabButton);
            this.spawnFootprintMarkersButton.onClick.AddListener(OnClickLoadAndSpawnFootprintMarkersButton);
            this.saveFootprintMarkersButton.onClick.AddListener(SaveData);

            bool defaultShowModelValue = PlayerPrefs.GetInt("Footprint_ShowModelOnStart", 1) == 1;
            this.toggleShowModelOnStart.isOn = defaultShowModelValue;
            this.toggleShowModelOnStart.onValueChanged.AddListener(OnToggleShowModelValueChanged);
        }

        private IEnumerator Start()
        {
            while (this.footprintCalculator.DidInit == false)
                yield return null;

            bool defaultShowModelValue = PlayerPrefs.GetInt("Footprint_ShowModelOnStart", 1) == 1;

            // Valid Values : [ null, $"Building_{building.id}", $"Resource_{resource.id}"]
#if UNITY_EDITOR
            string recent = UnityEditor.EditorPrefs.GetString("FootprintTool_RecentId");
#else
            string recent = string.Empty;
#endif
            Debug.Log($"FootprintTool_RecentId: GET {recent}");
            int? entryId = null;

            if (string.IsNullOrWhiteSpace(recent) == false)
            {
                string[] tokens = recent.Split('_');

                string dataFileType = tokens[0];
                entryId = int.Parse(tokens[1]);

                // These values are based on EntityTypeDropdownValues
                if (dataFileType == EntityTypeDropdownValues.Building.ToString())
                {
                    this.dropdownEntityType.value = 0;
                }
                else if (dataFileType == EntityTypeDropdownValues.Resource.ToString())
                {
                    this.dropdownEntityType.value = 1;
                }
                else
                {
                    // Cancel!
                    entryId = null;
                }
            }

            OnSelectEntityType(this.dropdownEntityType.value);
            OnToggleShowModelValueChanged(defaultShowModelValue);

            if (entryId.HasValue)
            {
                int index = this.selectedDataTypeList.FindIndex(x => x.id == entryId.Value);
                this.dropdownEntityName.value = index;
                OnEntityWithFootprintSelected(this.dropdownEntityName.value);
            }
        }

        private void OnToggleShowModelValueChanged(bool newValue)
        {
            Debug.Log($"FootprintOptionDropdown.OnToggleShowModelValueChanged(): newValue: {newValue}");

            int newValueAsInt = newValue ? 1 : 0; // true if 1
            PlayerPrefs.SetInt("Footprint_ShowModelOnStart", newValueAsInt);

            if (newValue && this.loadedPrefab != null && this.currentCenterCoordinates.HasValue)
            {
                OnClickSpawnPrefabButton();
            }
        }

        private void OnMaterialSelected(int newIndex)
        {
            Material material = this.modelTransparencyMaterials[newIndex];

            if (this.instantiatedPrefab)
            {
                foreach (Renderer renderer in this.renderers)
                {
                    renderer.enabled = true;

                    if (newIndex == 0)
                    {
                        int key = renderer.GetInstanceID();
                        material = this.defaultMaterials[key];
                    }
                    if (newIndex == 2)
                    {
                        renderer.enabled = false;
                    }

                    renderer.material = material;
                }
            }
        }

        private void OnCenterTileChanged(object sender, HexCoordinates coordinates)
        {
            this.currentCenterCoordinates = coordinates;

            if (this.instantiatedPrefab)
            {
                Vector3 worldPosition = this.currentCenterCoordinates.Value.ToCenterPosition();
                this.instantiatedPrefab.transform.position = worldPosition;
            }
            else if (this.loadedPrefab != null && this.currentCenterCoordinates.HasValue)
            {
                OnClickSpawnPrefabButton();
            }
        }

        // Selected [ Building, Resource ]
        private void OnSelectEntityType(int newValue)
        {
            this.selectedEntityType = newValue == 0 ? EntityTypeDropdownValues.Building : EntityTypeDropdownValues.Resource;

            this.footprintCalculator.IsBuildingPlacementMode = this.IsBuildingPlacementMode;
            this.footprintCalculator.IsResourcePlacementMode = this.IsResourcePlacementMode;

            this.dropdownEntityName.ClearOptions();
            this.dropdownEntityName.AddOptions(this.selectedDataTypeList.Select(x => x.DisplayName).ToList());
            this.dropdownEntityName.value = 0;

            OnEntityWithFootprintSelected(this.dropdownEntityName.value);
        }

        private Guid loadingProcessGuid = Guid.Empty;

        public static void SetEditorRecentHistory(EntityTypeDropdownValues type, int id)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetString("FootprintTool_RecentId", $"{type.ToString()}_{id}");
            Debug.Log($"FootprintOptionDropdown.SetEditorRecentHistory(): SET FootprintTool_RecentId = {type.ToString()}_{id}");
#endif
        }

        private void OnEntityWithFootprintSelected(int newIndex)
        {
            Debug.Log($"FootprintOptionDropdown.OnCsvFootprintModelSelected(): newIndex: {newIndex} for {this.selectedEntityType.ToString()}");
            this.loadingProcessGuid = Guid.NewGuid();
            Guid thisGuid = this.loadingProcessGuid;

            int id = this.selectedData.id;
            SetEditorRecentHistory(this.selectedEntityType, id);

            string prefabModelName = this.modelAssetName;

            this.loadedPrefab = null;
            this.spawnModelButton.interactable = false;

            switch (this.selectedEntityType)
            {
                case EntityTypeDropdownValues.Building:
                    {
                        // If model failed to load with the specified name, prefab will be null
                        AddressableAssetsManager.LoadPrefab(prefabModelName, (nullablePrefab) =>
                        {
                            if (this.loadingProcessGuid != thisGuid)
                            {
                                return;
                            }

                            this.loadedPrefab = nullablePrefab;
                            this.spawnModelButton.interactable = (nullablePrefab != null);

                            Assert.IsNotNull(this.footprintCalculator);
                            Assert.IsNotNull(this.footprintCalculator.FootprintBuildingTool);

                            this.footprintCalculator.DestroyMarkers();
                            this.footprintCalculator.DestroyPortalMarkers();
                            this.footprintCalculator.FootprintBuildingTool.ResetAllData();

                            this.footprintCalculator.FootprintBuildingTool.SelectBuilding(this.selectedBuilding);

                            OnModelLoaded();
                        });

                        break;
                    }
                case EntityTypeDropdownValues.Resource:
                    {
                        // If model failed to load with the specified name, prefab will be null
                        AddressableAssetsManager.LoadScriptableObject<ResourceModels>(prefabModelName, (nullableScriptableObject) =>
                        {
                            if (this.loadingProcessGuid != thisGuid)
                            {
                                return;
                            }
                            this.loadedPrefab = nullableScriptableObject?.available;
                            this.spawnModelButton.interactable = (loadedPrefab != null);

                            OnModelLoaded();
                        });

                        break;
                    }
            }
        }

        private void OnModelLoaded()
        {
            if (this.toggleShowModelOnStart.isOn && this.currentCenterCoordinates.HasValue)
            {
                OnClickSpawnPrefabButton();
            }

            // We will always load up and display the Footprints to avoid accidentally wiping out the footprint data
            OnClickLoadAndSpawnFootprintMarkersButton();
        }

        private void OnClickSpawnPrefabButton()
        {
            Debug.Log($"FootprintOptionDropdown.OnClickSpawnPrefabButton()");

            if (this.loadedPrefab == null)
            {
                Debug.LogWarning($"OnClickSpawnPrefabButton(): Still loading the prefab. Click again a few moments later");
            }
            else if (this.currentCenterCoordinates.HasValue == false)
            {
                Debug.LogWarning("Missing Center! Can't generate footprint");
            }
            else
            {
                if (this.instantiatedPrefab)
                {
                    Destroy(this.instantiatedPrefab);
                }

                this.instantiatedPrefab = Instantiate(this.loadedPrefab);

                HexDirection defaultHexDirection = (HexDirection)0; // Default Direction, as building.csv and Resource.csv do not define Direction in them
                this.instantiatedPrefab.transform.forward = defaultHexDirection.Forward(); // TODO: Direction

                // Init and cache default materials so that we can reset to it after changing to transparent models
                this.defaultMaterials.Clear();

                this.renderers = this.instantiatedPrefab.GetComponentsInChildren<Renderer>(true);

                foreach (Renderer renderer in this.renderers)
                {
                    int key = renderer.GetInstanceID();
                    this.defaultMaterials[key] = renderer.material;
                }

                if (this.currentCenterCoordinates.HasValue)
                {
                    OnCenterTileChanged(this, this.currentCenterCoordinates.Value);
                }

                this.AfterRefreshedModel?.Invoke();
            }
        }

        private void OnClickLoadAndSpawnFootprintMarkersButton()
        {
            this.footprintCalculator.DestroyMarkers();
            this.footprintCalculator.SpawnMarkersFromModel(this.modelFootprint);

            Debug.Log($"FootprintOptionDropdown.OnClickSpawnFootprintMarkersButton() : this.IsBuildingPlacementMode : {this.IsBuildingPlacementMode}");

            if (this.IsBuildingPlacementMode)
            {
                // Building.csv
                int buildingId = this.selectedBuilding.id;
                string buildingName = this.selectedBuilding.DisplayName;

                this.footprintCalculator.CurrentBuildingId = buildingId.ToString();
                this.footprintCalculator.CurrentBuilding = buildingName;

                this.footprintCalculator.DestroyMarkers();
                this.footprintCalculator.DestroyPortalMarkers();
                this.footprintCalculator.FootprintBuildingTool.ResetAllData();
                this.footprintCalculator.FootprintBuildingTool.SelectBuilding(this.selectedBuilding);
                this.footprintCalculator.FootprintBuildingTool.LoadFootprintMarkers(buildingId);

                this.AfterRefreshedModel?.Invoke();
            }
        }

        public void SaveData()
        {
#if UNITY_EDITOR
            // Originally was in FootprintBuildingTool.SaveCsvAll()
            // This handles adjusting the offests based on the center

            if (this.IsBuildingPlacementMode)
            {
                Assert.IsNotNull(this.selectedBuilding);

                this.selectedBuilding.footprint.tiles = this.footprintCalculator.FootprintBuildingTool.ToTiles();
                UnityEditor.EditorUtility.SetDirty(this.selectedBuilding);

                Debug.Log($"[Footprint] SaveData() : this.footprintCalculator.FootprintBuildingTool.ToTiles(): {JsonConvert.SerializeObject(this.footprintCalculator.FootprintBuildingTool.ToTiles())}");
                Debug.Log($"[Footprint] SaveData() : this.selectedBuilding.footprint: {JsonConvert.SerializeObject(this.selectedBuilding.footprint)}");

                // Source Portal Data
                // Modified, Removed, and New Portal Data
                // Should sort too, yeah? no, not needed

                IEnumerable<BuildingPortal> sourceItems = StaticDataCache<BuildingPortal>.Get();
                List<TempBuildingPortalData> sessionData = this.footprintCalculator.FootprintBuildingTool.ToPortalMarkersWithoutOffset(); // Portal Data loaded, modified, and created during this session

                // Delete if existing data is removed in the new dataset
                int buildingId = this.selectedBuilding.id;

                // Delete if existing data is removed in the new dataset
                IEnumerable<BuildingPortal> removedItems = sourceItems.Where(x => (x.building.id == buildingId) && (sessionData.Select(newItem => newItem.id).Contains(x.id) == false));
                List<string> removedItemsPaths = removedItems.Select(x => UnityEditor.AssetDatabase.GetAssetPath(x)).ToList();
                removedItemsPaths.ForEach(editorPath => UnityEditor.AssetDatabase.DeleteAsset(editorPath));

                // Modifiy existing items
                List<BuildingPortal> modifiedItems = sourceItems.Except(removedItems).ToList();
                modifiedItems.ForEach(x =>
                {
                    TempBuildingPortalData match = sessionData.SingleOrDefault(m => m.id == x.id);

                    if (match != null)
                    {
                        x.position = match.xz; // Apply changes
                        UnityEditor.EditorUtility.SetDirty(x);
                    }
                });

                // Create new items
                List<TempBuildingPortalData> createdData = NotIncludedIn(sessionData, modifiedItems);
                createdData.ForEach(CreateNewPortalAssetFile);
            }

            if (this.IsResourcePlacementMode)
            {
                this.selectedResource.footprint.tiles = this.footprintCalculator.FootprintBuildingTool.ToTiles();
                UnityEditor.EditorUtility.SetDirty(this.selectedResource);
            }

            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh(); // TODO: Needed? Will it cause a quit to Playmode?

            this.AfterCsvSaved?.Invoke();
#endif
        }

        private static List<TempBuildingPortalData> NotIncludedIn(List<TempBuildingPortalData> sessionData, List<BuildingPortal> modifiedItems)
        {
            return sessionData.Where(x => modifiedItems.Select(y => y.id).Contains(x.id) == false).ToList();
        }

        private void CreateNewPortalAssetFile(TempBuildingPortalData data)
        {
#if UNITY_EDITOR
            BuildingPortal asset = ScriptableObject.CreateInstance<BuildingPortal>();
            asset.id = data.id;
            asset.building = this.buildings.First(x => x.id == data.buildingId);
            asset.portalName = data.portalName;
            asset.position = data.xz; // center position is already offset by ToPortalMarkersWithoutOffset()

            // var result = asset.GenerateIdIfBad();
            // if (result.Successful && asset.id != result.Id)
            // {
            //     asset.id = result.Id;
            // }

            var typeName = asset.GetType().Name;
            var folderPath = $"{StaticDataHelper.StaticDataSOPath}/{typeName}";
            var path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{asset.GenerateFileName()}.asset");
            asset.name = Path.GetFileNameWithoutExtension(path);

            UnityEditor.AssetDatabase.CreateAsset(asset, path);
            UnityEditor.AssetDatabase.SaveAssets();

            StaticDataCache<BuildingPortal>.Refresh();
#endif
        }
    }
}