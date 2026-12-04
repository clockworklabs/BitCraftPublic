using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class InteriorToolOpenCategoryButtonManager : MonoBehaviour
    {
        [SerializeField]
        private Button OpenInteriorShapeButton;

        [SerializeField]
        private Button openInteriorInstanceButton;

        [SerializeField]
        private Button openBuildingListButton;

        [SerializeField]
        private Button openResourceClumpListButtonAsCategory;

        [SerializeField]
        private Button openResourceClumpListButtonAsInteriorSpawn;

        [SerializeField]
        private Button openResourceListButton;

        [SerializeField]
        private Button openLootChestButton;

        [SerializeField]
        private Button openPavingButton;

        [SerializeField]
        private InteriorToolSceneManager interiorToolSceneManager;

        [SerializeField]
        private InteriorShapeToolCardPanelManager interiorShapeToolCardPanelManager;

        [SerializeField]
        private InteriorInstanceToolCardPanelManager interiorInstanceToolCardPanelManager;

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

        [Header("Building Spawn Tools")]

        [SerializeField]
        private Button openBuildingCategoryForBuildingToolsButton;

        [SerializeField]
        private Button openBuildingListForBuildingToolsButton;

        [SerializeField]
        private Button openChestListForBuildingToolsButton;

        [SerializeField]
        private Button openResourceListForBuildingToolsButton;

        [SerializeField]
        private Button openTravelerCampListForBuildingToolsButton;

        [SerializeField]
        private Button openStationaryNpcListForBuildingToolsButton;

        [SerializeField]
        private Button openPavingsForBuildingToolsButton;

        [SerializeField]
        private BuildingSpawnBuildingCategoryManager buildingSpawnBuildingCategoryManager;

        [SerializeField]
        private InteriorBuildingSpawnItemsListPanelManager interiorBuildingSpawnItemsListPanelManager;

        private GameObject openBuildingListButtonCanvas;
        private GameObject openResourceClumpListButtonAsInteriorSpawnCanvas;
        private GameObject openResourceListButtonCanvas;
        private GameObject openLootChestButtonCanvas;

        private void Awake()
        {
            this.OpenInteriorShapeButton.onClick.AddListener(OnClickOpenInteriorShapeButton);
            this.openInteriorInstanceButton.onClick.AddListener(OnClickOpenInteriorInstanceButton);
            this.openBuildingListButton.onClick.AddListener(OnClickOpenBuildingListButton);
            this.openResourceClumpListButtonAsCategory.onClick.AddListener(OnClickOpenResourceClumpListButtonAsCategory);
            this.openResourceClumpListButtonAsInteriorSpawn.onClick.AddListener(OnClickOpenResourceClumpListButtonAsInteriorSpawn);
            this.openResourceListButton.onClick.AddListener(OnClickOpenResourceListButton);
            this.openLootChestButton.onClick.AddListener(OnClickLootChestListButton);
            this.openPavingButton.onClick.AddListener(OnClickPavingListButton);

            // Building Spawns - Category
            this.openBuildingCategoryForBuildingToolsButton.onClick.AddListener(OnClickBuildingSpawnsCategory);

            // Building Spawns - Spawn Items
            this.openBuildingListForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<Building>(BuildingSpawnType.Building));
            this.openChestListForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<LootChest>(BuildingSpawnType.Chest));
            this.openResourceListForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<Resource>(BuildingSpawnType.Resource));
            // this.openResourceListForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<Resource>(BuildingSpawnType.Resource));
            this.openTravelerCampListForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<Building>(BuildingSpawnType.TravelerCamp)); // they are just buildings
            this.openStationaryNpcListForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<Npc>(BuildingSpawnType.StationaryNpc));
            this.openPavingsForBuildingToolsButton.onClick.AddListener(() => OnClickBuildingSpawnItems<Paving>(BuildingSpawnType.Paving));
        }

        private void Start()
        {
            this.OpenInteriorShapeButton.onClick.Invoke();
        }

        private void Update()
        {
            // For Interior Tools
            this.openBuildingListButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode2 == InteriorToolMode2.InteriorInstance);
            this.openResourceClumpListButtonAsInteriorSpawn.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode2 == InteriorToolMode2.InteriorInstance);
            this.openLootChestButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode2 == InteriorToolMode2.InteriorInstance);
            this.openPavingButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode2 == InteriorToolMode2.InteriorInstance);
            this.openResourceListButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode2 == InteriorToolMode2.ResourceClumps);

            // For Building Spawns
            this.openBuildingListForBuildingToolsButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode1 == InteriorToolMode1.PlaceBuildingSpawnBuilding);
            this.openChestListForBuildingToolsButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode1 == InteriorToolMode1.PlaceBuildingSpawnBuilding);
            this.openResourceListForBuildingToolsButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode1 == InteriorToolMode1.PlaceBuildingSpawnBuilding);
            this.openTravelerCampListForBuildingToolsButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode1 == InteriorToolMode1.PlaceBuildingSpawnBuilding);
            this.openStationaryNpcListForBuildingToolsButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode1 == InteriorToolMode1.PlaceBuildingSpawnBuilding);
            this.openPavingsForBuildingToolsButton.gameObject.SetActive(this.interiorToolSceneManager.CurrentMode1 == InteriorToolMode1.PlaceBuildingSpawnBuilding);
        }

        private void OnClickOpenInteriorShapeButton()
        {
            this.interiorToolSceneManager.ResetAllData();

            CloseAll();
            this.interiorShapeToolCardPanelManager.Display();
        }

        private void OnClickOpenInteriorInstanceButton()
        {
            this.interiorToolSceneManager.ResetAllData();

            CloseAll();
            this.interiorInstanceToolCardPanelManager.Display();
        }

        private void OnClickOpenBuildingListButton()
        {
            CloseAll();

            this.interiorInstanceToolBuildingListPanelManager.Display();
        }

        private void OnClickOpenResourceClumpListButtonAsCategory()
        {
            this.interiorToolSceneManager.ResetAllData();

            CloseAll();

            this.interiorInstanceToolResourceClumpsListPanelManager.DisplayAsCategory();
        }

        private void OnClickOpenResourceClumpListButtonAsInteriorSpawn()
        {
            CloseAll();

            this.interiorInstanceToolResourceClumpsListPanelManager.DisplayAsInteriorSpawn();
        }

        private void OnClickOpenResourceListButton()
        {
            CloseAll();

            this.interiorInstanceToolResourcesListPanelManager.Display();
        }

        private void OnClickLootChestListButton()
        {
            CloseAll();

            this.interiorInstanceToolLootChestListPanelManager.Display();
        }

        private void OnClickPavingListButton()
        {
            CloseAll();

            this.interiorInstanceToolPavingListPanelManager.Display();
        }

        private void OnClickBuildingSpawnsCategory()
        {
            CloseAll();

            this.buildingSpawnBuildingCategoryManager.Display();
        }

        private void OnClickBuildingSpawnItems<T>(BuildingSpawnType buildingSpawnType) where T : StaticDataScriptableObject
        {
            CloseAll();

            this.interiorBuildingSpawnItemsListPanelManager.DisplayItems<T>(buildingSpawnType);
        }

        public void CloseAll()
        {
            this.interiorShapeToolCardPanelManager.HidePanel();
            this.interiorInstanceToolCardPanelManager.HidePanel();
            this.interiorInstanceToolBuildingListPanelManager.HidePanel();
            this.interiorInstanceToolResourceClumpsListPanelManager.HidePanel();
            this.interiorInstanceToolResourcesListPanelManager.HidePanel();
            this.interiorInstanceToolLootChestListPanelManager.HidePanel();
            this.interiorInstanceToolPavingListPanelManager.HidePanel();

            this.buildingSpawnBuildingCategoryManager.HidePanel();
            this.interiorBuildingSpawnItemsListPanelManager.HidePanel();

            // Clear previews when showing other UIs
            this.interiorToolSceneManager.PreviewManager.ClearAll();
        }
    }
}