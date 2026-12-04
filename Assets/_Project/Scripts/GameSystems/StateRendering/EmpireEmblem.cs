using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace BitCraft
{
    public class EmpireEmblem : MonoBehaviour
    {
        #region SerializeFields

        [SerializeField]
        private FontAsset _fontAsset;

        [SerializeField]
        private Renderer _renderer;

        [SerializeField]
        private Material _material;

        #endregion

        private List<Material> _materials;
        private int _materialIndex;
        private ulong _entityId;
        private ulong _claimTotemEntityId;

        #region Unity Messages

        private void OnEnable()
        {
            StartCoroutine(InitNextFrame());
        }

        private void OnDisable()
        {
            if (SpacetimeService.global == null)
            {
                return;
            }

            SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= EmpireNodeState_OnUpdate;
            SpacetimeService.global.Db.EmpireSettlementState.OnInsert -= EmpireSettlementState_OnInsert;
            SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= EmpireSettlementState_OnUpdate;
            SpacetimeService.global.Db.EmpireSettlementState.OnDelete -= EmpireSettlementState_OnDelete;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
        }

        #endregion

        private IEnumerator InitNextFrame()
        {
            yield return null;
            Init();
        }

        public void Init()
        {
            _materials = new List<Material>(_renderer.sharedMaterials);
            _materialIndex = -1;

            for (var i = 0; i < _materials.Count; i++)
            {
                if (_materials[i].name == _material.name)
                {
                    _materialIndex = i;
                    break;
                }
            }

            if (_materialIndex == -1)
            {
                return;
            }

            var buildingEntity = GetComponentInParent<BuildingEntity>();
            if (buildingEntity != null)
            {
                InitBuilding(buildingEntity);
                return;
            }

            var player = GetComponentInParent<Player>();
            if (player != null)
            {
                InitPlayer(player);
            }
        }

        private void InitBuilding(BuildingEntity buildingEntity)
        {
            _entityId = buildingEntity.EntityId;

            if (Global.EmpireNodeState.TryGet(buildingEntity.EntityId, out var empireNodeState))
            {
                InitWatchtower(empireNodeState.EmpireEntityId);
            }
            else if (ClaimState.TryGetByOwnerBuilding(buildingEntity.EntityId, out _))
            {
                _claimTotemEntityId = buildingEntity.EntityId;
                InitSettlementBuilding(buildingEntity.EntityId);
            }
            else if (BuildingState.TryGet(buildingEntity.EntityId, out var buildingState))
            {
                InitBuilding(buildingState);
            }
        }

        private void InitWatchtower(ulong empireEntityId)
        {
            SetEmpireEmblemMaterial(empireEntityId);

            SpacetimeService.global.Db.EmpireNodeState.OnUpdate += EmpireNodeState_OnUpdate;
        }

        private void InitSettlementBuilding(ulong claimTotemEntityId)
        {
            if (Global.EmpireSettlementState.TryGet(claimTotemEntityId, out var empireSettlementState))
            {
                SetEmpireEmblemMaterial(empireSettlementState.EmpireEntityId);
            }

            SpacetimeService.global.Db.EmpireSettlementState.OnInsert += EmpireSettlementState_OnInsert;
            SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += EmpireSettlementState_OnUpdate;
            SpacetimeService.global.Db.EmpireSettlementState.OnDelete += EmpireSettlementState_OnDelete;
        }

        private void InitBuilding(BuildingState buildingState)
        {
            if (ClaimState.TryGet(buildingState.ClaimEntityId, out var claimState))
            {
                _claimTotemEntityId = claimState.OwnerBuildingEntityId;
                InitSettlementBuilding(claimState.OwnerBuildingEntityId);
            }

            SpacetimeService.conn.Db.BuildingState.OnUpdate += BuildingState_OnUpdate;
        }

        private void InitPlayer(Player player)
        {
            _entityId = player.EntityId;

            if (Global.EmpirePlayerDataState.TryGet(player.EntityId, out var empirePlayerDataState))
            {
                SetEmpireEmblemMaterial(empirePlayerDataState.EmpireEntityId);
            }

            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
        }

        private void SetEmpireEmblemMaterial(ulong empireEntityId)
        {
            if (_renderer == null) { return; } //Object likely got despawned

            if (empireEntityId == 0)
            {
                _materials[_materialIndex] = _material;
                _renderer.SetSharedMaterials(_materials);
                return;
            }

            if (!Global.EmpireEmblemState.TryGet(empireEntityId, out var empireEmblemState))
            {
                Debug.LogError($"Failed to get EmpireEmblemState for entityId: {_entityId} empireEntityId: {empireEntityId}");
                return;
            }

            _materials[_materialIndex] = EmpireEmblemMaterialCache.GetOrCreateMaterialInstance(_fontAsset, empireEmblemState, _material);
            _renderer.SetSharedMaterials(_materials);
        }

        #region Event Handlers

        private void EmpireNodeState_OnUpdate(Global.EventContext context, Global.EmpireNodeState oldRow, Global.EmpireNodeState newRow)
        {
            if (newRow.EntityId == _entityId && oldRow.EmpireEntityId != newRow.EmpireEntityId)
            {
                SetEmpireEmblemMaterial(newRow.EmpireEntityId);
            }
        }

        private void EmpireSettlementState_OnInsert(Global.EventContext context, Global.EmpireSettlementState row)
        {
            if (row.BuildingEntityId == _claimTotemEntityId)
            {
                SetEmpireEmblemMaterial(row.EmpireEntityId);
            }
        }

        private void EmpireSettlementState_OnUpdate(Global.EventContext context, Global.EmpireSettlementState oldRow, Global.EmpireSettlementState newRow)
        {
            if (newRow.BuildingEntityId == _claimTotemEntityId && oldRow.EmpireEntityId != newRow.EmpireEntityId)
            {
                SetEmpireEmblemMaterial(newRow.EmpireEntityId);
            }
        }

        private void EmpireSettlementState_OnDelete(Global.EventContext context, Global.EmpireSettlementState row)
        {
            if (row.BuildingEntityId == _claimTotemEntityId)
            {
                SetEmpireEmblemMaterial(0);
            }
        }

        private void BuildingState_OnUpdate(EventContext context, BuildingState oldRow, BuildingState newRow)
        {
            if (newRow.EntityId != _entityId || oldRow.ClaimEntityId == newRow.ClaimEntityId)
            {
                return;
            }

            SpacetimeService.global.Db.EmpireSettlementState.OnInsert -= EmpireSettlementState_OnInsert;
            SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= EmpireSettlementState_OnUpdate;
            SpacetimeService.global.Db.EmpireSettlementState.OnDelete -= EmpireSettlementState_OnDelete;

            if (ClaimState.TryGet(newRow.ClaimEntityId, out var claimState))
            {
                _claimTotemEntityId = claimState.OwnerBuildingEntityId;
                InitSettlementBuilding(claimState.OwnerBuildingEntityId);
                return;
            }

            _claimTotemEntityId = 0;
        }

        private void EmpirePlayerDataState_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId == _entityId)
            {
                SetEmpireEmblemMaterial(row.EmpireEntityId);
            }
        }

        private void EmpirePlayerDataState_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
        {
            if (newRow.EntityId == _entityId && oldRow.EmpireEntityId != newRow.EmpireEntityId)
            {
                SetEmpireEmblemMaterial(newRow.EmpireEntityId);
            }
        }

        private void EmpirePlayerDataState_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId == _entityId)
            {
                SetEmpireEmblemMaterial(0);
            }
        }

        #endregion
    }
}