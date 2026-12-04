using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using SpacetimeDB;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft
{
    public class HouseCustomization : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            [HorizontalGroup] public int CollectibleId;
            [HorizontalGroup] public GameObject Model;
        }

        [SerializeField, Required]
        private GameObject defaultWalls;
        [SerializeField, Required]
        private GameObject defaultFloor;

        [SerializeField]
        private List<Entry> walls;
        [SerializeField]
        private List<Entry> floors;

        private void Start()
        {
            if (SpacetimeService.conn == null)
            {
                return;
            }

            InstantiateInterior();
            SpacetimeService.conn.Db.PlayerHousingCustomizationState.OnInsert += PlayerHousingCustomizationState_OnInsert;
            SpacetimeService.conn.Db.PlayerHousingCustomizationState.OnUpdate += PlayerHousingCustomizationState_OnUpdate; ;
        }

        private void PlayerHousingCustomizationState_OnInsert(EventContext context, PlayerHousingCustomizationState row)
        {
            InstantiateInterior();
        }

        private void PlayerHousingCustomizationState_OnUpdate(EventContext context, PlayerHousingCustomizationState oldRow, PlayerHousingCustomizationState newRow)
        {
            InstantiateInterior();
        }

        private void OnDestroy()
        {
            //The connection is already gone when the scene is torn down as part of disconnecting.
            if (SpacetimeService.conn == null)
            {
                return;
            }

            SpacetimeService.conn.Db.PlayerHousingCustomizationState.OnInsert -= PlayerHousingCustomizationState_OnInsert;
            SpacetimeService.conn.Db.PlayerHousingCustomizationState.OnUpdate -= PlayerHousingCustomizationState_OnUpdate;
        }

        void InstantiateInterior()
        {
            var customization = PlayerHousingState.Current?.Customization;
            ShowFloor(customization?.FloorCollectibleId ?? 0);
            ShowWalls(customization?.WallCollectibleId ?? 0);
        }

        void ShowWalls(int collectibleId)
        {
            foreach (var entry in walls)
            {
                entry.Model.SetActive(entry.CollectibleId == collectibleId);
            }
            defaultWalls.SetActive(collectibleId == 0);
        }

        void ShowFloor(int collectibleId)
        {
            foreach (var entry in floors)
            {
                entry.Model.SetActive(entry.CollectibleId == collectibleId);
            }
            defaultFloor.SetActive(collectibleId == 0);
        }
    }
}