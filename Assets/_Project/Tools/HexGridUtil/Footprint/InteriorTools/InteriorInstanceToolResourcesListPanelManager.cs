using System;
using System.Collections.Generic;
using BitCraft.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    public abstract class InteriorToolUIPanelManager : MonoBehaviour
    {

    }
    public class InteriorInstanceToolResourcesListPanelManager : MonoBehaviour
    {
        private InteriorToolSceneManager interiorToolSceneManager;
        private InteriorDataTool tool;

        [SerializeField]
        private GridLayoutGroup content;

        [SerializeField]
        private TextImageCardItemView prefab;

        private IEnumerable<Resource> resources => StaticDataCache<Resource>.Get();

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager, InteriorDataTool tool)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;

            this.tool = tool;

            CleanInstantiateButtons();
        }

        private void CleanInstantiateButtons()
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (Resource data in this.resources)
            {
                CreateNewCardButton(data.id, data.DisplayName, data.iconAssetName);
            }
        }

        private void CreateNewCardButton(int id, string name, string iconKey)
        {
            TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(id, name, iconKey);

            cardItem.OnSelectedItemId += OnSelectedResourceId;
        }

        private void OnSelectedResourceId(object sender, int resourceId, string displayName)
        {
            this.interiorToolSceneManager.ResetSelectedInstanceSpawnData();
            this.interiorToolSceneManager.CurrentMode1 = InteriorToolMode1.PlaceResource;
            this.interiorToolSceneManager.PreviewManager.LoadResourceModel(resourceId);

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