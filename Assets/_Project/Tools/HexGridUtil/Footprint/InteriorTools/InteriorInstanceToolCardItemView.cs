using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using static BitCraft.StaticData.ResourceClump;

namespace HexGridUtil
{
    public delegate void OnInteriorInstanceSelected(InteriorInstanceToolCardItemView sender, InteriorInstance data);

    public class InteriorInstanceToolCardItemView : MonoBehaviour
    {
        public event OnInteriorInstanceSelected OnInteriorInstanceSelected;

        public Button CardButton { get => this.cardButton; }

        [SerializeField]
        private Button cardButton;

        [SerializeField]
        private InteriorToolSearchKeyComponent searchKeyComponent;

        [SerializeField]
        private TMP_InputField nameField;

        [SerializeField]
        private TMP_InputField idField;

        [SerializeField]
        private TMP_InputField shapeIdReadonlyField;

        [SerializeField]
        private TMP_Dropdown shapeNameField;

        [SerializeField]
        private TMP_InputField tierField;

        [SerializeField]
        private TMP_Text tilesCountText;

        [SerializeField]
        private TMP_Text buildingsCountText;

        [SerializeField]
        private TMP_Text resourcesCountText;

        private GameObject warningContainer;
        private TMP_Text warningText;
        private InteriorInstance data;
        private Color defaultTextColor;
        private bool didAddListeners;
        private bool didSeedInitialData;
        private IEnumerable<InteriorShape> shapes => StaticDataCache<InteriorShape>.Get();
        private IEnumerable<InteriorSpawn> interiorSpawns => StaticDataCache<InteriorSpawn>.Get();
        private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();
        private IEnumerable<ResourceClump> resourceClumps => StaticDataCache<ResourceClump>.Get();

        private void Awake()
        {
            Assert.IsNotNull(this.searchKeyComponent);
            this.shapeIdReadonlyField.interactable = false; // readonly, displayed reactively to shapeId
            this.defaultTextColor = this.idField.textComponent.color;

            InteriorShapeToolCardItemView.OnInteriorShapeChanged += OnInteriorShapeChanged;
        }

        private void OnDestroy()
        {
            InteriorShapeToolCardItemView.OnInteriorShapeChanged -= OnInteriorShapeChanged;
        }

        private void UpdateSearchKeyComponent()
        {
            this.searchKeyComponent.SetKeys(this.data.id.ToString(), this.data.DisplayName, this.data.shape.DisplayName, this.data.shape.id.ToString(), this.tilesCountText.text, this.buildingsCountText.text, this.resourcesCountText.text);
        }

        private void OnClickCardButton()
        {
            if (this.data != null)
            {
                this.OnInteriorInstanceSelected?.Invoke(this, this.data);
            }
        }

        private void OnNameValueChanged(string newName)
        {
            Debug.Log($"InteriorInstanceToolCardItemView.OnNameValueChanged(): {newName}");

            this.data.instanceName = newName;
            InteriorDataTool.SaveItem(this.data, true);

            UpdateSearchKeyComponent();
        }

        /// <summary>
        /// Will check for duplicate IDs
        /// Will still save it even when duplicate IDs exist, but will show a warning text.
        /// </summary>
        private void OnIdValueChanged(string newIdString)
        {
            Debug.Log($"InteriorInstanceToolCardItemView.OnIdValueChanged(): {newIdString}");

            bool isInt = int.TryParse(newIdString, out int newId);

            if (!isInt)
            {
                Debug.LogError($"InteriorInstanceToolCardItemView.OnIdValueChanged(): {newIdString} is not an integer!");
            }

            this.data.id = newId;
            int resultId = InteriorDataTool.SaveItem(this.data, true);

            // this will include this.data, but this is intended to show all items with same id in the warning text.
            // so instead we check if duplicates.count >= 2
            IEnumerable<InteriorInstance> duplicates = StaticDataCache<InteriorInstance>.Get().Where(x => x.id == newId);

            if (resultId != newId)
            {
                this.idField.textComponent.color = Color.red;
                this.warningContainer.SetActive(true);
                this.warningText.text = $"Assigned {resultId}! Duplicate ID '{newId}' found in {JsonConvert.SerializeObject(duplicates.Select(x => x.DisplayName))}";
                Debug.LogError($"InteriorInstanceToolCardItemView.OnIdValueChanged() : Will assign ID to {this.data.id} because of duplicates!");
            }
            else
            {
                this.idField.textComponent.color = this.defaultTextColor;
                this.warningContainer.SetActive(false);
            }

            UpdateSearchKeyComponent();
        }

        private void OnValueChangedShapeNameDropdownField(int newShapeNameDropdownIndex)
        {
            InteriorShape shape = this.shapes.ElementAt(newShapeNameDropdownIndex);

            this.data.shape = shape;
            InteriorDataTool.SaveItem(this.data, true);

            this.shapeIdReadonlyField.text = ShapeIdOrIdNotFoundMessage(this.data);

            UpdateCounts();

            UpdateSearchKeyComponent();
        }

        private void OnValueChangedTierField(string newTierString)
        {
            bool isInt = int.TryParse(newTierString, out int newTier);

            if (!isInt)
            {
                Debug.LogError($"InteriorInstanceToolCardItemView.OnValueChangedTierField(): {newTierString} is not an integer!");
            }


            this.data.tier = newTier;
            InteriorDataTool.SaveItem(this.data, true);

            UpdateSearchKeyComponent();
        }

        public void SetData(InteriorInstance data, GameObject warningContainer, TMP_Text warningText)
        {
            this.data = data;
            this.warningContainer = warningContainer;
            this.warningText = warningText;

            this.idField.text = data.id.ToString();
            this.nameField.text = data.DisplayName;
            this.shapeIdReadonlyField.text = ShapeIdOrIdNotFoundMessage(data);
            this.tierField.text = data.tier.ToString();

            UpdateCounts();
            UpdateDropdownData();
            UpdateSearchKeyComponent();

            // Add the initialization logic here
            if (this.didAddListeners == false)
            {
                this.didAddListeners = true;

                this.cardButton.onClick.AddListener(OnClickCardButton);
                this.idField.onValueChanged.AddListener(OnIdValueChanged);
                this.nameField.onValueChanged.AddListener(OnNameValueChanged);
                this.shapeNameField.onValueChanged.AddListener(OnValueChangedShapeNameDropdownField);
                this.tierField.onValueChanged.AddListener(OnValueChangedTierField);
            }
        }

        private static string ShapeIdOrIdNotFoundMessage(InteriorInstance data)
        {
            if (StaticDataCache<InteriorShape>.Get().FirstOrDefault(x => x.id == data.shape?.id) == null)
            {
                return $"{data.shape.id} (Not Found!)";
            }
            else
            {
                return data.shape.id.ToString();
            }
        }

        public void UpdateDropdownData()
        {
            if (this.data == null)
            {
                return;
            }

            int index = this.shapes.TakeWhile(x => x != this.data.shape).Count();

            this.shapeNameField.ClearOptions();
            this.shapeNameField.AddOptions(this.shapes.Select(x => x.DisplayName).ToList());
            this.shapeNameField.SetValueWithoutNotify(index);
            this.shapeIdReadonlyField.text = ShapeIdOrIdNotFoundMessage(this.data);

            UpdateSearchKeyComponent();
        }

        public void OnInteriorShapeChanged(InteriorShapeToolCardItemView sender, InteriorShape updatedShape)
        {
            if (this.data == null)
            {
                return;
            }

            if (this.data.shape != updatedShape)
            {
                return;
            }
            
            UpdateDropdownData();
        }

        private void UpdateCounts()
        {
            InteriorShape shape = this.shapes.FirstOrDefault(x => x == this.data.shape);

            IEnumerable<ResourceClump> resourceClumps = this.interiorSpawns.Where(x => x.interiorInstance.id == this.data.id && x.resource != null).Select(x => x.resource);
            IEnumerable<Placement> placements = resourceClumps.SelectMany(x => x.placements);

            this.tilesCountText.text = shape?.footprint.tiles.Count.ToString() ?? 0.ToString();
            this.buildingsCountText.text = this.interiorSpawns.Where(x => x.interiorInstance.id == this.data.id && x.building != null).Count().ToString();
            this.resourcesCountText.text = placements.Count().ToString();

            UpdateSearchKeyComponent();
        }
    }
}