using System.Collections.Generic;
using BitCraft.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.EventSystems;

namespace HexGridUtil
{
    public class FootprintMarker : MonoBehaviour
    {
        public TMP_Text Text { get => this._text; }

        public string CustomData
        {
            get { return this.customData; }
            set
            {
                this._text.text = value;
                this.customData = value;
            }
        }

        public ResourceClump.Placement? Placement;
        public List<GameObject> ResourceClumpsToDelete = new List<GameObject>();

        public bool AlwaysRenderOnTop
        {
            get => this.alwaysRenderOnTop;

            set
            {
                Color currentColor = this.Material.color;

                Material toReplaceSource = value ? this.noZTestMaterial : this.normalMaterial;
                this.Material = toReplaceSource;

                Material materialInstance = this.Material;
                materialInstance.color = currentColor;
                this.alwaysRenderOnTop = value;
            }
        }

        public string Id;

        [SerializeField]
        private string customData;

        public MeshRenderer Renderer => this._renderer;

        [SerializeField]
        private MeshRenderer _renderer;

        [SerializeField]
        private TMP_Text _text;

        public Material Material
        {
            get
            {
                return _renderer.material;
            }

            set
            {
                _renderer.material = value;
            }
        }

        [SerializeField]
        private Material normalMaterial;

        [SerializeField]
        private Material noZTestMaterial;

        [SerializeField]
        private bool alwaysRenderOnTop;
        public bool IsDebugTiles;

        private void Start()
        {
            int footprintLayer = LayerMask.NameToLayer("Footprint");

            var models = GetComponentsInChildren<Renderer>();
            foreach (var model in models)
            {
                model.gameObject.layer = footprintLayer;
            }
        }
    }
}