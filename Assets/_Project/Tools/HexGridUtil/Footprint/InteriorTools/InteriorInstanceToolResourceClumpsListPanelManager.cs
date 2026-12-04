using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using static BitCraft.StaticData.ResourceClump;

namespace HexGridUtil
{
    public class InteriorInstanceToolResourceClumpsListPanelManager : InteriorToolUIPanelManager
    {
        private InteriorToolSceneManager interiorToolSceneManager;
        private InteriorDataTool tool;

        [SerializeField]
        private GridLayoutGroup content;

        [SerializeField]
        private TextImageCardItemView prefab;

        [Header("Panel UI")]

        [SerializeField]
        private ScrollRect scrollRect;

        [Header("Buttons for Selected Model")]

        [SerializeField]
        private Transform selectedModelButtonGroup;

        [SerializeField]
        private Button createButton;

        [SerializeField]
        private Button copyButton;

        [SerializeField]
        private Button deleteButton;

        [SerializeField]
        private Button sortButton;

        [SerializeField]
        private Button loadResourceClumpsButton;

        [SerializeField]
        private TMP_Text selectedModelNameText;

        [SerializeField]
        private TMP_Text selectedModelIdText;

        [Header("Readonly")]

        [SerializeField, ReadOnly]
        private bool isOpenAsCategory;

        [SerializeField, ReadOnly]
        private bool isOpenAsInteriorSpawn;

        private TextImageCardItemView selectedDataView;
        private ResourceClump selectedData;

        // Repositories
        private IEnumerable<ResourceClump> resourceClumps => StaticDataCache<ResourceClump>.Get();

        private void Awake()
        {
            Assert.IsNotNull(this.scrollRect);

            this.createButton.onClick.AddListener(OnClickCreateButton);
            this.copyButton.onClick.AddListener(OnClickCopyButton);
            this.deleteButton.onClick.AddListener(OnClickDeleteButton);
            this.sortButton.onClick.AddListener(OnClickSortButton);
            this.loadResourceClumpsButton.onClick.AddListener(OnClickLoadResourceClumpButton);

            ResetSelectedModelView();
        }

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;

            this.tool = interiorToolSceneManager.InteriorDataTool;

            CleanInstantiateButtons();
            ResetSelectedModelView();
        }

        private void CleanInstantiateButtons()
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            // Each resource clump group share the same ResourceClumpId over multiple rows in ResourceClump.csv.
            foreach (ResourceClump resourceClump in this.resourceClumps)
            {
                CreateNewCardButton(resourceClump);
            }
        }

        private TextImageCardItemView CreateNewCardButton(ResourceClump resourceClump)
        {
            Placement? firstPlacement = resourceClump.placements.FirstOrDefault();
            string iconKey = firstPlacement?.resource.iconAssetName;

            TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(resourceClump.id, resourceClump.DisplayName, iconKey);
            cardItem.OnDisplayNameValueChanged.AddListener(newValue => this.OnResourceClumpDisplayNameValueChanged(resourceClump.id, newValue));

            // meta
            string numResources = resourceClump.placements.Count.ToString();
            IEnumerable<Resource> resourcesInClumps = resourceClump.placements.Select(x => x.resource);
            string numTiles = resourcesInClumps.Sum(x => x.footprint.tiles.Count).ToString();

            string[] labels = new string[] { "Resources", "Tiles" };
            string[] values = new string[] { numResources, numTiles };

            cardItem.SetMeta(labels, values);

            cardItem.OnSelectedItemId += OnSelectedResourceClumpsId;

            return cardItem;
        }

        private void OnResourceClumpDisplayNameValueChanged(int resourceClumpId, string newValue)
        {
            Debug.Log($"OnResourceClumpDisplayNameValueChanged(): {resourceClumpId}, {newValue}, {this.interiorToolSceneManager.SaveEnabled} -> Found {this.resourceClumps.Where(x => x.id == resourceClumpId).Count()} items");

            ResourceClump resourceClump = this.resourceClumps.FirstOrDefault(x => x.id == resourceClumpId);

            if (resourceClump == null)
            {
                return;
            }

            resourceClump.clumpName = newValue;

            InteriorDataTool.SaveItem(resourceClump, this.interiorToolSceneManager.SaveEnabled);
        }

        private void OnSelectedResourceClumpsId(object sender, int resourceClumpsId, string displayName)
        {
            // Hide this view
            if (this.isOpenAsCategory)
            {
                DisplayCategoryInfo(sender, resourceClumpsId.ToString(), displayName);
            }

            if (this.isOpenAsInteriorSpawn)
            {
                this.interiorToolSceneManager.ResetSelectedInstanceSpawnData();
                this.interiorToolSceneManager.CurrentMode1 = InteriorToolMode1.PlaceResourceClumps;
                this.interiorToolSceneManager.PreviewManager.LoadResourceClumpModel(resourceClumpsId);

                HidePanel();
            }
        }

        private void DisplayCategoryInfo(object sender, string resourceClumpsIdString, string displayName)
        {
            this.selectedDataView = (TextImageCardItemView)sender;

            bool isInt = int.TryParse(resourceClumpsIdString, out int resourceClumpsId);

            if (!isInt)
            {
                Debug.LogError($"InteriorInstanceToolCardItemView.DisplayCategoryInfo(): {resourceClumpsIdString} is not an integer!");
                return;
            }

            this.selectedData = this.resourceClumps.FirstOrDefault(x => x.id == resourceClumpsId);

            this.selectedModelNameText.text = displayName;
            this.selectedModelIdText.text = resourceClumpsId.ToString();

            this.selectedModelButtonGroup.gameObject.SetActive(true);
        }

        private void OnClickCreateButton()
        {
            ResourceClump newItem = CopyDataFrom(this.resourceClumps.First(), 1);

            CreateNewCardButton(newItem);

            TimerUtilities.PerformDelayedActionByFrames(this, () => this.scrollRect.verticalNormalizedPosition = 0, 2);
        }

        private void OnClickCopyButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            ResourceClump newItem = CopyDataFrom(this.selectedData, 1);

            int index = this.resourceClumps.TakeWhile(x => x != this.selectedData).Count();

            TextImageCardItemView view = CreateNewCardButton(newItem);
            view.transform.SetSiblingIndex(index);

            TimerUtilities.PerformDelayedActionByFrames(this, () =>
            {
                // 10 of 10 -> 10/2/10 -> 5/10 - 
                // 0,1 should both be 0
                // 2,3 should both be 2
                // 9,10 should be both 10
                float verticalPosition = 1 - (((float)index + (index % this.content.constraintCount)) / this.resourceClumps.Count()); // 2f because 2 items per row
                this.scrollRect.verticalNormalizedPosition = verticalPosition;
            }, 2);
        }

        private ResourceClump CopyDataFrom(ResourceClump source, int startingId)
        {
            ResourceClump newItem = InteriorDataTool.CreateAssetByCopy(source);

            int newId = startingId;

            IEnumerable<int> existingIds = this.resourceClumps.Select(x => x.id);

            while (existingIds.Contains(newId))
            {
                newId = newId + 1;
            }

            newItem.id = newId;
            newItem.clumpName = $"ResourceClump {newId}";

            InteriorDataTool.SaveItem(newItem, true);

            return newItem;
        }

        private void OnClickDeleteButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            Destroy(this.selectedDataView.gameObject);

            InteriorDataTool.DeleteAsset<ResourceClump>(this.selectedData, true);

            ResetSelectedModelView();
        }

        private void OnClickSortButton()
        {
            this.interiorToolSceneManager.SaveEnabled = false;

            CleanInstantiateButtons(); // will run validation and save csv on instantiation

            this.interiorToolSceneManager.SaveEnabled = true;
        }

        private void OnClickLoadResourceClumpButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            if (this.interiorToolSceneManager.CenterCoordinates.HasValue == false)
            {
                this.interiorToolSceneManager.DisplayPressedKey.Show("Center Tile is required to load Resource Clumps!");
                return;
            }

            // Hide this view
            this.interiorToolSceneManager.EnterResourceClumpsEditMode(this.selectedData.id);

            ResetSelectedModelView();
        }

        public void HidePanel()
        {
            this.gameObject.SetActive(false);
        }

        public void DisplayAsInteriorSpawn()
        {
            this.gameObject.SetActive(true);
            ResetSelectedModelView();

            this.isOpenAsCategory = false;
            this.isOpenAsInteriorSpawn = true;
        }

        public void DisplayAsCategory()
        {
            this.gameObject.SetActive(true);
            ResetSelectedModelView();

            this.isOpenAsCategory = true;
            this.isOpenAsInteriorSpawn = false;
        }

        private void ResetSelectedModelView()
        {
            this.selectedDataView = null;
            this.selectedData = null;

            this.selectedModelButtonGroup.gameObject.SetActive(false);
        }
    }
}