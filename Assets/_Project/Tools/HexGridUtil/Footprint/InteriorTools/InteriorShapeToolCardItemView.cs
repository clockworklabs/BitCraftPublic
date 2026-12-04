using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.StaticData;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace HexGridUtil
{
    public delegate void OnInteriorShapeSelected(InteriorShapeToolCardItemView sender, InteriorShape data);
    public delegate void OnInteriorShapeChanged(InteriorShapeToolCardItemView sender, InteriorShape data);

    public class InteriorShapeToolCardItemView : MonoBehaviour
    {
        public static event OnInteriorShapeChanged OnInteriorShapeChanged;
        public event OnInteriorShapeSelected OnInteriorShapeSelected;

        public Button CardButton { get => this.cardButton; }

        [SerializeField]
        private Button cardButton;

        [SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("keyComponent")]
        private InteriorToolSearchKeyComponent searchKeyComponent;

        [SerializeField]
        private TMP_InputField nameField;

        [SerializeField]
        private TMP_InputField idField;

        private GameObject warningContainer;
        private TMP_Text warningText;
        private InteriorShape data;
        // private InteriorShape data => StaticDataCache<InteriorShape>.Get().FirstOrDefault(x => x.id == this.dataId);
        // private int dataId;
        private Color defaultTextColor;

        private bool didAddListeners;

        private IEnumerable<InteriorShape> shapes => StaticDataCache<InteriorShape>.Get();

        private void Awake()
        {
            Assert.IsNotNull(this.searchKeyComponent);

            this.defaultTextColor = this.idField.textComponent.color;
        }

        private void OnClickCardButton()
        {
            if (this.data != null)
            {
                this.OnInteriorShapeSelected?.Invoke(this, this.data);
            }
        }

        private void OnNameValueChanged(string newName)
        {
            Debug.Log($"InteriorShapeToolCardItemView.OnNameValueChanged(): {newName}");

            // this.data.id = int.Parse(this.idField.text);
            this.data.shapeName = newName;
            InteriorDataTool.SaveItem(this.data, true);

            OnInteriorShapeChanged?.Invoke(this, this.data);

            this.searchKeyComponent.SetKeys(this.data.id.ToString(), this.data.DisplayName);
        }

        /// <summary>
        /// Will check for duplicate IDs
        /// Will still save it even when duplicate IDs exist, but will show a warning text.
        /// </summary>
        private void OnIdValueChanged(string newIdString)
        {
            Debug.Log($"InteriorShapeToolCardItemView.OnIdValueChanged(): {newIdString} with Name : {this.data.DisplayName} , {this.data.shapeName}");

            bool isInt = int.TryParse(newIdString, out int newId);

            if (!isInt)
            {
                Debug.LogError($"InteriorInstanceToolCardItemView.OnIdValueChanged(): {newIdString} is not an integer!");
            }

            this.data.id = newId;
            int resultId = InteriorDataTool.SaveItem(this.data, true);

            OnInteriorShapeChanged?.Invoke(this, this.data);

            // this will include this.data, but this is intended to show all items with same id in the warning text.
            // so instead we check if duplicates.count >= 2
            IEnumerable<InteriorShape> duplicates = this.shapes.Where(x => x.id == newId);

            if (resultId != newId)
            {
                this.idField.textComponent.color = Color.red;
                this.warningContainer.SetActive(true);
                this.warningText.text = $"Duplicate ID '{newId}' found in {JsonConvert.SerializeObject(duplicates.Select(x => x.DisplayName))}";
            }
            else
            {
                this.idField.textComponent.color = this.defaultTextColor;
                this.warningContainer.SetActive(false);
            }
        }

        public void SetData(InteriorShape data, GameObject warningContainer, TMP_Text warningText)
        {
            this.data = data;
            // this.dataId = data.id;
            this.warningContainer = warningContainer;
            this.warningText = warningText;

            this.idField.text = data.id.ToString();
            this.nameField.text = data.DisplayName.ToString();

            this.searchKeyComponent.SetKeys(this.data.id.ToString(), this.data.DisplayName);

            if (this.didAddListeners == false)
            {
                this.didAddListeners = true;
                this.cardButton.onClick.AddListener(OnClickCardButton);
                this.idField.onValueChanged.AddListener(OnIdValueChanged);
                this.nameField.onValueChanged.AddListener(OnNameValueChanged);
            }
        }
    }
}