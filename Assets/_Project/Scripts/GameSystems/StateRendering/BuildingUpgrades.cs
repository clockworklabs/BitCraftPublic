using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft
{
    public class BuildingUpgrades : MonoBehaviour
    {
        [Serializable]
        public struct Upgrade
        {
            [HorizontalGroup] public int Tier;
            [HorizontalGroup] public GameObject Model;
        }

        [SerializeField, Required]
        private GameObject tier1Model;

        [SerializeField]
        private List<Upgrade> upgrades;

        [SerializeField]
        private VfxReference upgradeVfx;

        private ulong _claimEntityId;
        private int _currentTier;

        private void Start()
        {
            if (SpacetimeService.conn == null)
            {
                return;
            }

            var entity = GetComponentInParent<IEntity>();
            if (entity == null)
            {
                Debug.LogError($"The BuildingUpgrades script needs to be on a building with an IEntity component. Full scene path: {transform.GetFullScenePath()}");
                return;
            }

            var entityId = entity.EntityId;
            if (!BuildingState.TryGet(entityId, out var buildingState))
            {
                return;
            }

            _claimEntityId = buildingState.ClaimEntityId;
            SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechStateOnUpdate;

            if (ClaimTechState.TryGet(_claimEntityId, out var claimState))
            {
                CheckForUpgrades(claimState);
            }
        }

        private void OnDestroy()
        {
            SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechStateOnUpdate;
        }

        private void ClaimTechStateOnUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
        {
            if (_claimEntityId == 0 || newValue.EntityId != _claimEntityId)
            {
                return;
            }

            CheckForUpgrades(newValue);
        }

        private void CheckForUpgrades(ClaimTechState claimTechState)
        {
            var tier = claimTechState.Tier;
            var playUpgradeFx = _currentTier != 0;

            if (tier > _currentTier)
            {
                var oldModel = FindModelForTier(_currentTier);
                var newModel = FindModelForTier(tier);

                if (oldModel != newModel)
                {
                    oldModel.SetActive(false);
                    newModel.SetActive(true);
                    if (playUpgradeFx)
                    {
                        Vfx.PlayOneShot(upgradeVfx, transform.position, gameObject);
                    }
                }

                _currentTier = tier;
            }
        }

        private GameObject FindModelForTier(int tier)
        {
            var upgrade = upgrades?.Where(u => u.Tier <= tier)
                              .OrderByDescending(u => u.Tier)
                              .FirstOrDefault() ?? default;
            return upgrade.Model == null ? tier1Model : upgrade.Model;
        }
    }
}