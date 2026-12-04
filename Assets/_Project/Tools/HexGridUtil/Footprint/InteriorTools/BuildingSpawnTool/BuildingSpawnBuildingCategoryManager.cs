using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BitCraft.StaticData;
using System;

namespace HexGridUtil
{
	// Similar to class InteriorInstanceToolResourceClumpsListPanelManager
	public class BuildingSpawnBuildingCategoryManager : MonoBehaviour
	{
		[SerializeField]
		private TextImageCardItemView prefab;

		[SerializeField]
		private GridLayoutGroup content;

		[Header("Buttons for Selected Model")]

		[SerializeField]
		private Transform selectedModelButtonGroup;

		// [SerializeField]
		// private Button createButton;

		// [SerializeField]
		// private Button copyButton;

		// [SerializeField]
		// private Button deleteButton;

		// [SerializeField]
		// private Button sortButton;

		[SerializeField]
		private Button loadButton;

		[SerializeField]
		private TMP_Text selectedModelNameText;

		[SerializeField]
		private TMP_Text selectedModelIdText;

		private InteriorToolSceneManager interiorToolSceneManager;
		private Building selectedData;

		private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();
		private IEnumerable<BuildingSpawn> buildingSpawns => StaticDataCache<BuildingSpawn>.Get();

		private Dictionary<int, TextImageCardItemView> views = new Dictionary<int, TextImageCardItemView>();

		private void Awake()
		{
			this.loadButton.onClick.AddListener(OnClickLoadButton);
			BuildingSpawnToolManager.OnBuildingSpawnUpdated += HandleBuildingSpawnUpdated;
		}

		private void Destroy()
		{
			BuildingSpawnToolManager.OnBuildingSpawnUpdated -= HandleBuildingSpawnUpdated;
		}

		public void Initialize(InteriorToolSceneManager interiorToolSceneManager)
		{
			this.interiorToolSceneManager = interiorToolSceneManager;

			CleanInstantiateButtons();
			ResetSelectedModelView();
		}

		private void CleanInstantiateButtons()
		{
			foreach (Transform child in content.transform)
			{
				Destroy(child.gameObject);
			}

			this.views.Clear();

			// Each resource clump group share the same ResourceClumpId over multiple rows in ResourceClump.csv.
			foreach (Building building in this.buildings)
			{
				this.views[building.id] = CreateNewCardButton(building);
			}
		}

		private void HandleBuildingSpawnUpdated(int buildingId)
		{
			if (this.views.ContainsKey(buildingId))
			{
				Building building = StaticDataCache<Building>.Get().FirstOrDefault(x => x.id == buildingId);

				if (building != null)
				{
					UpdateCardView(building, this.views[buildingId]);
				}
			}
		}

		private TextImageCardItemView CreateNewCardButton(Building building)
		{
			TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
			cardItem.OnSelectedItemId += OnSelectedBuildingId;

			UpdateCardView(building, cardItem);

			return cardItem;
		}

		private void UpdateCardView(Building building, TextImageCardItemView cardItem)
		{
			cardItem.SetData(building.id, building.DisplayName, building.iconAssetName);

			// meta
			string numBuildingSpawns = buildingSpawns.Where(x => x.building.id == building.id).Count().ToString();
			string numTiles = building.footprint.tiles.Count.ToString();

			string[] labels = new string[] { "Tiles", "Spawns" };
			string[] values = new string[] { numTiles, numBuildingSpawns };

			cardItem.SetMeta(labels, values);
		}

		private void OnSelectedBuildingId(object sender, int id, string displayName)
		{
			DisplayCategoryInfo(sender, id, displayName);
		}

		private void DisplayCategoryInfo(object sender, int id, string displayName)
		{
			this.selectedData = this.buildings.FirstOrDefault(x => x.id == id);

			this.selectedModelNameText.text = displayName;
			this.selectedModelIdText.text = id.ToString();

			this.selectedModelButtonGroup.gameObject.SetActive(true);
		}

		private void OnClickLoadButton()
		{
			if (this.selectedData == null)
			{
				return;
			}

			if (this.interiorToolSceneManager.CenterCoordinates.HasValue == false)
			{
				this.interiorToolSceneManager.DisplayPressedKey.Show("Center Tile is required to load Resource Clumps!");
				return;
			}

			// Hide this view
			this.interiorToolSceneManager.EnterPlaceBuildingSpawnMode(this.selectedData.id);

			ResetSelectedModelView();
		}

		private void ResetSelectedModelView()
		{
			this.selectedData = null;

			this.selectedModelButtonGroup.gameObject.SetActive(false);
		}

		public void Display()
		{
			this.gameObject.SetActive(true);
		}

		public void HidePanel()
		{
			this.gameObject.SetActive(false);
		}
	}
}
