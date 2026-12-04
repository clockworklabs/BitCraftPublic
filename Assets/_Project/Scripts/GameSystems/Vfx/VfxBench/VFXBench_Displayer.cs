using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.VFX.Emitters;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using Object = System.Object;

namespace BitCraft.VFX
{
    [SelectionBase]
    public partial class VFXBench_Displayer : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("treeRoot")]
        private Transform resourceRoot;

        [SerializeField]
        private TMP_Text text;

        [SerializeField]
        private TMP_Text subText;

        [SerializeField]
        private GameObject quad;

        private static VFXBench_Displayer[] _allDisplays;
        private VFXSource[] _allVfx;

        public GameObject SpawnedPrefab { get; private set; }

        private void Awake()
        {
            _allVfx = GetComponentsInChildren<VFXSource>();
        }

        private void Start()
        {
            _allDisplays ??= FindObjectsByType<VFXBench_Displayer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        public void Setup(GameObject obj, float displaySize, string displayName = null, string subText = null)
        {
            if (string.IsNullOrEmpty(displayName))
            {
                displayName = obj != null ? obj.name : "Null Obj";
            }

            text.text = displayName;
            var textPos = text.transform.localPosition;
            textPos.z = 2 - displaySize / 2.0f;
            text.transform.localPosition = textPos;

            this.subText.gameObject.SetActive(!string.IsNullOrEmpty(subText));
            this.subText.text = subText;
            this.subText.transform.localPosition = textPos + Vector3.forward * 3;

            if (obj != null)
            {
                obj.transform.SetParent(resourceRoot);
                obj.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            quad.transform.localScale = Vector3.one * displaySize / 10.0f;

            gameObject.name = $"Display - {displayName}";
            SpawnedPrefab = obj;
        }
    }
}