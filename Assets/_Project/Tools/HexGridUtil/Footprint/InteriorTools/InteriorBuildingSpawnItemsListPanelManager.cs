using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Unity.Assertions;
using UnityEngine;
using UnityEngine.UI;

namespace HexGridUtil
{
    /// <summary>
    /// Dynamically create items for Building Spawn Items
    /// - TravelerCamp
    /// - Chest
    /// - Building
    /// - Resource
    /// - StationaryNpc
    /// </summary>
    public class InteriorBuildingSpawnItemsListPanelManager : MonoBehaviour
    {
        private InteriorToolSceneManager interiorToolSceneManager;

        [SerializeField]
        private GridLayoutGroup content;

        [SerializeField]
        private TextImageCardItemView prefab;

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager)
        {
            this.interiorToolSceneManager = interiorToolSceneManager;
        }

        public void DisplayItems<T>(BuildingSpawnType buildingSpawnType) where T : StaticDataScriptableObject
        {
            foreach (Transform child in content.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (StaticDataScriptableObject data in StaticDataCache<T>.Get())
            {
                if (data is InteriorToolAsset item)
                {
                    InteriorToolAsset asset = data as InteriorToolAsset;

                    InteriorToolScenePreviewManager.InstanceTypeCode instanceTypeCode = data is Resource ? InteriorToolScenePreviewManager.InstanceTypeCode.Resource : InteriorToolScenePreviewManager.InstanceTypeCode.Building;

                    CreateNewCardButton(data.id, data.DisplayName, item.iconAssetName, item.prefabAssetName, instanceTypeCode, buildingSpawnType);
                }
                else
                {
                    throw new System.Exception($"InteriorBuildingSpawnItemsListPanelManager.DisplayItems<T>(): Unsupported type {data.GetType().ToString()} : Expected interface InteriorToolAsset");
                }
            }

            Display();
        }

        private void CreateNewCardButton(int id, string name, string iconKey, string prefabKey, InteriorToolScenePreviewManager.InstanceTypeCode instanceTypeCode, BuildingSpawnType buildingSpawnType)
        {
            TextImageCardItemView cardItem = Instantiate(this.prefab, this.content.transform);
            cardItem.SetData(id, name, iconKey);

            cardItem.OnSelectedItemId += (sender, id, displayName) => OnSelectedCardItemWithId(sender, id, displayName, prefabKey, instanceTypeCode, buildingSpawnType);
        }

        private void OnSelectedCardItemWithId(object sender, int id, string displayName, string prefabKey, InteriorToolScenePreviewManager.InstanceTypeCode instanceTypeCode, BuildingSpawnType buildingSpawnType)
        {
            this.interiorToolSceneManager.ResetSelectedInstanceSpawnData();
            this.interiorToolSceneManager.PreviewManager.LoadBuildingSpawnModel(id, displayName, prefabKey, instanceTypeCode, buildingSpawnType);

            // We clear the "placement actions on click" when selecting a different card.
            this.interiorToolSceneManager.PreviewManager.ResetOnClickPreview();

            // While the card is selected, we keep the selection until ESC button is pressed.
            // This is so that we don't have to select which item to place each time.
            this.interiorToolSceneManager.PreviewManager.OnClickPreview += (offset, hexDirection) =>
            {
                if (StaticDataCache<BuildingSpawn>
                    .Get()
                    .Any(x => this.interiorToolSceneManager.ActiveBuildingSpawnToolManager.ActiveBuilding.id == x.building?.id &&
                              x.direction == (int)hexDirection &&
                              x.spawnIds.Contains(id) &&
                              offset.EqualPositions(x.spawnOffset)))
                {
                    Debug.LogWarning($"Duplicate: Attempted to add duplicate {id} at position {offset}");
                    return;
                }

                var obj = ScriptableObject.CreateInstance<BuildingSpawn>();
                obj.id = obj.GenerateIdOrThrow();
                obj.type = buildingSpawnType;
                obj.building = this.interiorToolSceneManager.ActiveBuildingSpawnToolManager.ActiveBuilding;
                obj.spawnOffset = offset;
                obj.direction = (int)hexDirection;
                obj.spawnIds = new List<int>() { id };

                if (buildingSpawnType == BuildingSpawnType.StationaryNpc)
                {
                    obj.travelerType = StaticDataCache<Npc>.Get().Single(x => x.id == id).npcType;
                }
                else
                {
                    obj.travelerType = NpcType.None;
                }

                this.interiorToolSceneManager.ActiveBuildingSpawnToolManager.BeforeSpawnInstance(obj);

                obj.SaveToFile();
                StaticDataCache<BuildingSpawn>.Refresh();

                Assert.AreNotEqual(obj.id, 0);

                this.interiorToolSceneManager.ActiveBuildingSpawnToolManager.SpawnInstance(obj);

                BuildingSpawnToolManager.OnBuildingSpawnUpdated?.Invoke(obj.building.id);
            };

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