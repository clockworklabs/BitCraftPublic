using System;
using System.Reflection;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;

namespace HexGridUtil
{
    public class OnChangeInputFieldUpdateProperty : MonoBehaviour
    {
        public bool useTyped = true;

        public UnityEvent<string> OnValueChangedEvent;

        [SerializeField]
        private TMP_InputField inputField;
        private object target;

        [SerializeField]
        private string propertyName = "Name";

        // For testing
        // private void Start()
        // {
        //     ResourceClumpsCsvData data = new ResourceClumpsCsvData();
        //     data.ResourceClumpName = "Default ResourceClumpName";
        //     data.ResourceClumpId = "51324";
        //     data.SpawnOffset = new HexCoordinateData(5, 1);

        //     StartSyncData(data, propertyName);
        // }

        // For testing
        // public void StartSyncData(object target, string propertyName)
        // {
        //     this.target = target;
        //     this.propertyName = propertyName;

        //     this.inputField.onValueChanged.AddListener(OnValueChanged);
        // }

        private void OnValueChanged(string newValue)
        {
            Debug.Log($"Value Update Before: {JsonConvert.SerializeObject(this.target)}");

            if (this.target != null)
            {
                if (this.useTyped) // is needed
                {
                    SetValue<ResourceClumpsCsvData>((ResourceClumpsCsvData) this.target, this.propertyName, newValue);
                }
                else
                {
                    SetValue(this.target, this.propertyName, newValue);
                }
            }

            Debug.Log($"Value Update After: {JsonConvert.SerializeObject(this.target)}");

            this.OnValueChangedEvent?.Invoke(newValue);
        }

        // https://stackoverflow.com/questions/9722525/update-a-property-on-an-object-knowing-only-its-name/9722676#9722676
        public static void SetValue<T>(T obj, string propertyName, object value)
        {
            Debug.Log($"Value Update : {propertyName}, {value}");

            // these should be cached if possible
            Type type = typeof(T);
            PropertyInfo pi = type.GetProperty(propertyName);

            if (pi == null)
            {
                SetProperty(obj, propertyName, value);
            }
            else
            {
                Debug.Log($"Value Update using PropertyInfo : {propertyName}, {value}");

                pi.SetValue(obj, Convert.ChangeType(value, pi.PropertyType), null);
            }
        }

        // https://stackoverflow.com/questions/9722525/update-a-property-on-an-object-knowing-only-its-name/9722696#9722696
        public static void SetProperty(object obj, string propertyName, object value)
        {
            Debug.Log($"Value Update using SetProperty : {propertyName}, {value}");
            Assert.IsNotNull(obj.GetType().GetProperty(propertyName), $"SetProperty(): propertyName '{propertyName}' not found from Type {obj.GetType().ToString()}");
            obj.GetType().GetProperty(propertyName).SetValue(obj, value, null);
        }
    }
}