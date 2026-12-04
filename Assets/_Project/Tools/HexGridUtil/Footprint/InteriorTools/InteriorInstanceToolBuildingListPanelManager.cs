using System;
using System.Collections.Generic;
using BitCraft.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    public delegate void StringDelegate1(object sender, string arg);
    public delegate void StringDelegate2(object sender, string arg1, string arg2);
    public delegate void IntStringDelegate2(object sender, int arg1, string arg2);
    public delegate void IntDelegate(object sender, int arg1);

    public class InteriorInstanceToolBuildingListPanelManager : MonoBehaviour
    {
        private InteriorToolSceneManager interiorToolSceneManager;
        private GameObject warningContainer;
        private TMP_Text warningText;
        private InteriorDataTool tool;
        private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();

        [SerializeField]
        private GridLayoutGroup content;

        [SerializeField]
        private TextImageCardItemView prefab;

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager, InteriorDataTool tool)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;
            this.warningContainer = this.interiorToolSceneManager.warningContainer;
            this.warningText = this.interiorToolSceneManager.warningText;

            this.tool = tool;

            CleanInstantiateButtons();
        }

        private void CleanInstantiateButtons()
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (Building data in this.buildings)
            {
                CreateNewCardButton(data.id, data.DisplayName, data.iconAssetName);
            }
        }

        private void CreateNewCardButton(int id, string name, string iconKey)
        {
            TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(id, name, iconKey);

            cardItem.OnSelectedItemId += OnSelectedBuildingId;
        }

        private void OnSelectedBuildingId(object sender, int buildingId, string displayName)
        {
            this.interiorToolSceneManager.ResetSelectedInstanceSpawnData();
            this.interiorToolSceneManager.CurrentMode1 = InteriorToolMode1.PlaceBuilding;
            this.interiorToolSceneManager.PreviewManager.LoadBuildingModel(buildingId);

            HidePanel();
        }

        public void HidePanel()
        {
            this.gameObject.SetActive(false);
        }

        public void Display()
        {
            this.gameObject.SetActive(true);
        }
    }
}