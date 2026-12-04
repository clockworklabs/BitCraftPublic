using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class ShowSaveFootprintChangesButton : MonoBehaviour
    {
        [SerializeField]
        private FootprintCalculator footprintCalculator;

        [SerializeField]
        private FootprintOptionDropdown footprintOptionDropdown;

        private void Start()
        {
            this.footprintCalculator.FootprintBuildingTool.OnCenterTileChanged += (_, _2) => ShowButton();
            this.footprintCalculator.FootprintBuildingTool.OnMarkerAdded += (_, _2, _3) => ShowButton();
            this.footprintCalculator.FootprintBuildingTool.OnMarkerRemoved += (_, _2, _3) => ShowButton();
            this.footprintCalculator.FootprintBuildingTool.OnPortalMarkerAdded += (_, _2, _3) => ShowButton();
            this.footprintCalculator.FootprintBuildingTool.OnPortalMarkerRemoved += (_, _2, _3) => ShowButton();

            this.footprintOptionDropdown.AfterCsvSaved += HideButton;
            this.footprintOptionDropdown.AfterRefreshedModel += HideButton;

            this.GetComponentInChildren<Button>().onClick.AddListener(this.footprintOptionDropdown.SaveData);

            HideButton();
        }

        private void ShowButton()
        {
            this.gameObject.SetActive(true);
        }

        private void HideButton()
        {
            this.gameObject.SetActive(false);
        }
    }
}