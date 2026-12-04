using System.Collections.Generic;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class InteriorInstanceToolPavingListPanelManager : MonoBehaviour
    {
        private InteriorToolSceneManager interiorToolSceneManager;

        [SerializeField]
        private GridLayoutGroup content;

        [SerializeField]
        private TextImageCardItemView prefab;

        private IEnumerable<Paving> pavings => StaticDataCache<Paving>.Get();

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;

            CleanInstantiateButtons();
        }

        private void CleanInstantiateButtons()
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (Paving data in this.pavings)
            {
                CreateNewCardButton(data.id, data.DisplayName, data.iconAssetName);
            }
        }

        private void CreateNewCardButton(int id, string name, string iconKey)
        {
            TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(id, name, iconKey);

            cardItem.OnSelectedItemId += OnSelectedPavingId;
        }

        private void OnSelectedPavingId(object sender, int pavingId, string displayName)
        {
            this.interiorToolSceneManager.ResetSelectedInstanceSpawnData();
            this.interiorToolSceneManager.CurrentMode1 = InteriorToolMode1.PlacePaving;
            this.interiorToolSceneManager.PreviewManager.LoadPavingModel(pavingId);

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