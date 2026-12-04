using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;

namespace HexGridUtil
{
    public class InteriorToolNameSearchFilter : MonoBehaviour
    {
        [SerializeField]
        private Transform contentParent;

        [SerializeField]
        private TMP_InputField searchFilterInput;

        [SerializeField]
        private StringComparison stringComparisonMethod = StringComparison.InvariantCultureIgnoreCase;

        private List<InteriorToolSearchKeyComponent> keys = new List<InteriorToolSearchKeyComponent>();

        private void Awake()
        {
            Assert.IsNotNull(this.contentParent);
            Assert.IsNotNull(this.searchFilterInput);

            this.searchFilterInput.onValueChanged.AddListener(this.OnValueChanged);
        }

        private void OnValueChanged(string newFilter)
        {
            this.keys.Clear();
            foreach (Transform item in this.contentParent)
            {
                InteriorToolSearchKeyComponent key = item.GetComponent<InteriorToolSearchKeyComponent>();

                if (key != null)
                {
                    this.keys.Add(key);
                }
            }

            if (string.IsNullOrWhiteSpace(newFilter))
            {
                keys.ForEach(key => key.gameObject.SetActive(true));
            }
            else
            {
                keys.ForEach(key => key.gameObject.SetActive(ShouldActivateKey(key, newFilter)));
            }
        }

        public bool ShouldActivateKey(InteriorToolSearchKeyComponent key, string newFilter)
        {
            bool toActivate = key.Keys.Any(x => x.Contains(newFilter, this.stringComparisonMethod));
            return toActivate;
        }
    }
}