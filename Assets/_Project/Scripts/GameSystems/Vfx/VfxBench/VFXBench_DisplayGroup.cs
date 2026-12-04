using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.VFX.Emitters;
using Sirenix.OdinInspector;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    [SelectionBase]
    public class VFXBench_DisplayGroup : MonoBehaviour
    {
#if UNITY_EDITOR
        [SerializeField]
        private GameObject displayPrefab;

        [SerializeField]
        private TMP_Text groupNameText;

        [SerializeField]
        private Transform displaysParent;
        
        private float _displaySpacing, _displaySize;

        public void Setup(float displaySize, float displaySpacing, string groupName)
        {
            groupNameText.text = groupName;
            _displaySize = displaySize;
            _displaySpacing = displaySpacing;
        }

        public VFXBench_Displayer AddDisplay(GameObject prefab, int slot, string displayName = null, string subText = null)
        {
            var obj = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : null;
            var displayObj = (GameObject)PrefabUtility.InstantiatePrefab(displayPrefab, displaysParent);
            var display = displayObj.GetComponent<VFXBench_Displayer>();

            display.Setup(obj, _displaySize, displayName, subText);
            
            display.transform.SetSiblingIndex(slot);
            display.transform.localPosition = new Vector3(30 + 0.5f * _displaySize + slot * (_displaySpacing + _displaySize), 0, 0);

            return display;
        }
        
#endif
    }
}