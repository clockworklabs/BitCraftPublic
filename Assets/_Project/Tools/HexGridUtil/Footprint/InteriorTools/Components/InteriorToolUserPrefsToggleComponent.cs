using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace HexGridUtil
{
    public delegate void BoolDelegate(object sender, bool value);

    public class InteriorToolUserPrefsToggleComponent : MonoBehaviour
    {
        public event BoolDelegate OnValueChangedEvent;
        public bool CurrentValue;

        [SerializeField]
        private Toggle toggleShowModelOnStart;

        [SerializeField]
        private string userPrefsKey;
        
        private void Awake()
        {
            bool defaultShowModelValue = PlayerPrefs.GetInt(this.userPrefsKey, 1) == 1;
            this.toggleShowModelOnStart.isOn = defaultShowModelValue;
            this.toggleShowModelOnStart.onValueChanged.AddListener(OnToggleShowModelValueChanged);
        }

        private void Start()
        {
            bool defaultShowModelValue = PlayerPrefs.GetInt(this.userPrefsKey, 1) == 1;
            OnToggleShowModelValueChanged(defaultShowModelValue);
        }

        private void OnToggleShowModelValueChanged(bool newValue)
        {
            Debug.Log($"FootprintOptionDropdown.OnToggleShowModelValueChanged(): {this.gameObject.name} newValue: {newValue}");

            int newValueAsInt = newValue ? 1 : 0; // true if 1
            PlayerPrefs.SetInt(this.userPrefsKey, newValueAsInt);
            
            this.CurrentValue = newValue;
            this.OnValueChangedEvent?.Invoke(this, newValue);
        }
    }
}
