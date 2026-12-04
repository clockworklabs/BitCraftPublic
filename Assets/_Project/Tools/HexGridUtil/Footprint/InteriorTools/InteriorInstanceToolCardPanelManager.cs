using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class InteriorInstanceToolCardPanelManager : MonoBehaviour
    {
        public InteriorInstance SelectedData => this.selectedData;

        public void OnScriptHotReload()
        {
            Debug.Log($"InteriorInstanceToolCardPanelManager.OnScriptHotReload() - changed 33 44 55 66 77 88 99");
        }

        [SerializeField]
        private InteriorInstanceToolCardItemView prefab;

        [SerializeField]
        private GridLayoutGroup content;
        private InteriorDataTool tool;
        private GameObject warningContainer;
        private TMP_Text warningText;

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
        private Button loadInteriorInstanceButton;

        [SerializeField]
        private TMP_Text selectedModelNameText;

        [SerializeField]
        private TMP_Text selectedModelIdText;

        private InteriorInstanceToolCardItemView selectedDataView;
        private InteriorInstance selectedData;
        private InteriorToolSceneManager interiorToolSceneManager;

        // Repositories
        private IEnumerable<InteriorInstance> interiorInstances => StaticDataCache<InteriorInstance>.Get();

        private void Awake()
        {
            Assert.IsNotNull(this.scrollRect);

            this.createButton.onClick.AddListener(OnClickCreateButton);
            this.copyButton.onClick.AddListener(OnClickCopyButton);
            this.deleteButton.onClick.AddListener(OnClickDeleteButton);
            this.sortButton.onClick.AddListener(OnClickSortButton);
            this.loadInteriorInstanceButton.onClick.AddListener(OnClickLoadInteriorInstanceButton);

            ResetSelectedModelView();
        }

        public void Display()
        {
            this.gameObject.SetActive(true);
            ResetSelectedModelView();
        }

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager, InteriorDataTool tool, GameObject warningContainer, TMPro.TMP_Text warningText)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;
            this.tool = tool;

            this.warningContainer = warningContainer;
            this.warningText = warningText;

            CleanInstantiateButtons();
        }

        private void CleanInstantiateButtons()
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (InteriorInstance data in this.interiorInstances)
            {
                CreateNewCardButton(data);
            }
        }

        private InteriorInstanceToolCardItemView CreateNewCardButton(InteriorInstance data)
        {
            // Debug.Log($"[Json Reload] InteriorShapeToolCardPanelManager.CreateNewCardButton(): Creating {data.InstanceName} with ID {data.Id}");
            InteriorInstanceToolCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(data, this.warningContainer, this.warningText);
            cardItem.OnInteriorInstanceSelected += OnInteriorInstanceSelected;

            return cardItem;
        }

        private void OnInteriorInstanceSelected(InteriorInstanceToolCardItemView sender, InteriorInstance data)
        {
            this.selectedDataView = sender;
            this.selectedData = data;

            this.selectedModelNameText.text = data.DisplayName;
            this.selectedModelIdText.text = data.id.ToString();

            this.selectedModelButtonGroup.gameObject.SetActive(true);
        }

        private void OnClickCreateButton()
        {
            InteriorInstance newItem = CopyDataFrom(this.interiorInstances.First(), 1);

            CreateNewCardButton(newItem);

            TimerUtilities.PerformDelayedActionByFrames(this, () => this.scrollRect.verticalNormalizedPosition = 0, 2);
        }

        private void OnClickCopyButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            InteriorInstance newItem = CopyDataFrom(this.selectedData, this.selectedData.id);

            int index = this.interiorInstances.Count(x => x.id < newItem.id);

            InteriorInstanceToolCardItemView view = CreateNewCardButton(newItem);
            view.transform.SetSiblingIndex(index);

            TimerUtilities.PerformDelayedActionByFrames(this, () =>
            {
                // 10 of 10 -> 10/2/10 -> 5/10 - 
                // 0,1 should both be 0
                // 2,3 should both be 2
                // 9,10 should be both 10
                float verticalPosition = 1 - (((float)index + (index % this.content.constraintCount)) / this.interiorInstances.Count()); // 2f because 2 items per row
                this.scrollRect.verticalNormalizedPosition = verticalPosition;
            }, 2);
        }

        private InteriorInstance CopyDataFrom(InteriorInstance source, int startingId)
        {
            InteriorInstance newItem = InteriorDataTool.CreateAssetByCopy(source);

            int newId = startingId;

            IEnumerable<int> existingIds = this.interiorInstances.Select(x => x.id);

            while (existingIds.Contains(newId))
            {
                newId = newId + 1;
            }

            newItem.id = newId;
            newItem.instanceName = $"InteriorInstance {newId}";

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

            InteriorDataTool.DeleteAsset<InteriorInstance>(this.selectedData, true);

            ResetSelectedModelView();
        }

        private void OnClickSortButton()
        {
            this.interiorToolSceneManager.SaveEnabled = false;

            CleanInstantiateButtons(); // will run validation and save csv on instantiation

            this.interiorToolSceneManager.SaveEnabled = true;
        }

        private void OnClickLoadInteriorInstanceButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            if (this.interiorToolSceneManager.CenterCoordinates.HasValue == false)
            {
                this.interiorToolSceneManager.DisplayPressedKey.Show("Center Tile is required to load Interior Instance!");
                return;
            }

            // Hide this view
            this.interiorToolSceneManager.EnterInteriorInstanceEditMode(this.selectedData);

            ResetSelectedModelView();
        }

        private void ResetSelectedModelView()
        {
            this.selectedDataView = null;
            this.selectedData = null;

            this.selectedModelButtonGroup.gameObject.SetActive(false);
        }

        public void HidePanel()
        {
            this.gameObject.SetActive(false);
        }
    }
}