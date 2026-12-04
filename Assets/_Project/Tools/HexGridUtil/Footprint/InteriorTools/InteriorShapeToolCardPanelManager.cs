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
    public class InteriorShapeToolCardPanelManager : MonoBehaviour
    {
        [SerializeField]
        private InteriorShapeToolCardItemView prefab;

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
        private Button deleteButton;

        [SerializeField]
        private Button sortButton;

        [SerializeField]
        private Button loadInteriorShapeButton;

        [SerializeField]
        private TMP_Text selectedModelNameText;

        [SerializeField]
        private TMP_Text selectedModelIdText;

        private InteriorShapeToolCardItemView selectedDataView;
        private InteriorShape selectedData;
        private InteriorToolSceneManager interiorToolSceneManager;

        private IEnumerable<InteriorShape> shapes => StaticDataCache<InteriorShape>.Get();

        public void HidePanel()
        {
            this.gameObject.SetActive(false);
        }

        private void Awake()
        {
            Assert.IsNotNull(this.scrollRect);

            this.createButton.onClick.AddListener(OnClickCreateButton);
            this.deleteButton.onClick.AddListener(OnClickDeleteButton);
            this.sortButton.onClick.AddListener(OnClickSortButton);
            this.loadInteriorShapeButton.onClick.AddListener(OnClickLoadInteriorShapeButton);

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

            foreach (InteriorShape data in this.shapes)
            {
                CreateNewCardButton(data);
            }
        }

        private void CreateNewCardButton(InteriorShape data)
        {
            InteriorShapeToolCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(data, this.warningContainer, this.warningText);

            cardItem.OnInteriorShapeSelected += OnInteriorShapeSelected;
        }

        private void OnInteriorShapeSelected(InteriorShapeToolCardItemView sender, InteriorShape data)
        {
            this.selectedDataView = sender;
            this.selectedData = data;

            this.selectedModelNameText.text = data.DisplayName;
            this.selectedModelIdText.text = data.id.ToString();

            this.selectedModelButtonGroup.gameObject.SetActive(true);
        }

        private void OnClickCreateButton()
        {
            InteriorShape newItem = InteriorDataTool.CreateInteriorShapeScriptableObjectAsset();

            var result = newItem.GenerateIdIfBad();
            if (result.Successful && newItem.id != result.Id)
            {
                newItem.id = result.Id;
            }

            newItem.shapeName = $"InteriorShape {result.Id}";
            newItem.footprint.tiles = new List<Footprint.Tile>();
            
            InteriorDataTool.SaveItem(newItem, true);

            CreateNewCardButton(newItem);

            TimerUtilities.PerformDelayedActionByFrames(this, () => this.scrollRect.verticalNormalizedPosition = 0, 2);
        }

        private void OnClickDeleteButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            Destroy(this.selectedDataView.gameObject);

            InteriorDataTool.DeleteAsset<InteriorShape>(this.selectedData, true);

            this.selectedData = null;

            ResetSelectedModelView();
        }

        private void OnClickSortButton()
        {
            this.interiorToolSceneManager.SaveEnabled = false;

            CleanInstantiateButtons(); // will run validation and save csv on instantiation

            this.interiorToolSceneManager.SaveEnabled = true;

        }

        private void OnClickLoadInteriorShapeButton()
        {
            if (this.selectedData == null)
            {
                return;
            }

            if (this.interiorToolSceneManager.CenterCoordinates.HasValue == false)
            {
                this.interiorToolSceneManager.DisplayPressedKey.Show("Center Tile is required to load Interior Shapes!");
                return;
            }

            // Hide this view
            this.interiorToolSceneManager.EnterInteriorShapeEditMode(this.selectedData, this.interiorToolSceneManager.CenterCoordinates.Value);

            ResetSelectedModelView();
        }

        private void ResetSelectedModelView()
        {
            this.selectedDataView = null;
            this.selectedData = null;

            this.selectedModelButtonGroup.gameObject.SetActive(false);
        }
    }
}