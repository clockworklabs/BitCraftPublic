using System.Collections.Generic;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class InteriorInstanceToolLootChestListPanelManager : MonoBehaviour
    {
        private InteriorToolSceneManager interiorToolSceneManager;
        private InteriorDataTool tool;

        [SerializeField]
        private GridLayoutGroup content;

        [SerializeField]
        private TextImageCardItemView prefab;

        // Repositories
        private IEnumerable<LootChest> lootChests => StaticDataCache<LootChest>.Get();

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;

            this.tool = interiorToolSceneManager.InteriorDataTool;

            CleanInstantiateButtons();
        }

        private void CleanInstantiateButtons()
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (LootChest data in this.lootChests)
            {
                CreateNewCardButton(data.id, data.DisplayName, null);
            }
        }

        private void CreateNewCardButton(int id, string name, string iconKey)
        {
            TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(id, name, iconKey);

            cardItem.OnSelectedItemId += OnSelectedLootChestId;
        }

        private void OnSelectedLootChestId(object sender, int lootChestId, string displayName)
        {
            this.interiorToolSceneManager.ResetSelectedInstanceSpawnData();
            this.interiorToolSceneManager.CurrentMode1 = InteriorToolMode1.PlaceLootChest;
            this.interiorToolSceneManager.PreviewManager.LoadLootChestModel(lootChestId);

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