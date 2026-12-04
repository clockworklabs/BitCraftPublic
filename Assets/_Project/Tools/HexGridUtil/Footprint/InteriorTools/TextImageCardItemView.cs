using System;
using System.Linq;
using BitCraft.GameSystems.AssetManagement;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class TextImageCardItemView : MonoBehaviour
    {
        public event IntStringDelegate2 OnSelectedItemId;

        public UnityEvent<string> OnDisplayNameValueChanged;

        [SerializeField]
        private InteriorToolSearchKeyComponent searchKeyComponent;

        [SerializeField]
        private Button cardButton;

        [SerializeField]
        private Image thumbnailImage;

        [SerializeField]
        private TMP_Text displayNameText;

        [SerializeField]
        private TMP_InputField displayNameInputField;

        [SerializeField]
        private TMP_Text[] labelTexts;

        [SerializeField]
        private TMP_Text[] valueTexts;

        private int? id;
        private string displayName;
        private string iconKey;
        private string[] additionalValues;

        private void Awake()
        {
            Assert.IsNotNull(this.searchKeyComponent);
            Assert.IsNotNull(this.cardButton);
            Assert.IsNotNull(this.thumbnailImage);
            Assert.IsTrue(this.displayNameText || this.displayNameInputField); // one of them is required

            this.cardButton.onClick.AddListener(OnClickCardButton);

            if (this.displayNameInputField)
            {
                this.displayNameInputField.onValueChanged.AddListener(newValue => this.OnDisplayNameValueChanged?.Invoke(newValue));
            }
        }

        public void SetData(int id, string name, string iconKey)
        {
            this.id = id;
            this.displayName = name;
            this.iconKey = iconKey;

            if (this.displayNameText)
            {
                this.displayNameText.text = name;
            }

            if (this.displayNameInputField)
            {
                this.displayNameInputField.text = name;
            }

			// Some icon keys are defined as 'char' and may cause exceptions.
			// Todo: Fix this code to properly load the icon assets
			// Example: Npc.icon
			try
			{
				if (string.IsNullOrWhiteSpace(iconKey) == false)
				{
					AddressableAssetsManager.LoadSprite(iconKey, (nullableSprite) =>
					{
						if (nullableSprite != null)
						{
							this.thumbnailImage.sprite = nullableSprite;
						}
					});
				}
			}
			catch (Exception ex)
			{
				// Do nothing if the icon could not be loaded from the iconKey
			}

            UpdateSearchKeyComponent();
        }

        private void UpdateSearchKeyComponent()
        {
            if (this.additionalValues?.Length > 0)
            {
                this.searchKeyComponent.SetKeys(this.additionalValues.Append(this.id.ToString()).Append(this.displayName).Append(this.iconKey).ToArray());
            }
            else
            {
                this.searchKeyComponent.SetKeys(this.id.ToString(), this.displayName, this.iconKey);
            }
        }

        /// <summary>
        /// Displays optional text information on the prefab.
        /// Specifically designed to work with TextImageCardItemViewMeta2.prefab, and will not work if called on TextImageCardItemView.prefab or other prefabs.
        /// </summary>
        public void SetMeta(string[] labels, string[] values)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                this.labelTexts[i].text = labels[i];
                this.valueTexts[i].text = values[i];
            }

            this.additionalValues = values;

            UpdateSearchKeyComponent();
        }

        private void OnClickCardButton()
        {
            if (this.id.HasValue)
            {
                this.OnSelectedItemId?.Invoke(this, this.id.Value, this.displayName);
            }
        }
    }
}