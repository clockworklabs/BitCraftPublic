using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public static class NodesState
        {
            public static event Action LoadingFinished;
            public static event Action EmpireNodesChanged;
            public static event Action SiegedEmpireNodesChanged;
            public static bool IsLoaded;
            public static IReadOnlyList<Global.EmpireSettlementState> EmpireSettlements => _empireSettlements;
            public static IReadOnlyList<Global.EmpireNodeState> EmpireNodes => _empireNodes;
            public static IReadOnlyList<Global.EmpireNodeSiegeState> SiegedEmpireNodes => _siegedEmpireNodes;

            private static ulong _empireEntityId;
            private static readonly List<Global.EmpireSettlementState> _empireSettlements = new();
            private static readonly List<Global.EmpireNodeState> _empireNodes = new();
            private static readonly List<Global.EmpireNodeSiegeState> _siegedEmpireNodes = new();
            private static readonly Dictionary<ulong, string> _nameByEmpireNodeEntityId = new();

            #region Private Methods

            private static async Task LoadNodeNames(ulong empireEntityId)
            {
                var getClaimStates = SpacetimeService.conn.Db.ClaimState.RemoteQuery($"JOIN empire_settlement_state ON claim_state.owner_building_entity_id = empire_settlement_state.building_entity_id WHERE empire_settlement_state.empire_entity_id = {empireEntityId}");
                var getBuildingStates = SpacetimeService.global.Db.BuildingNicknameState.RemoteQuery($"JOIN empire_node_state ON building_nickname_state.entity_id = empire_node_state.entity_id WHERE empire_node_state.empire_entity_id = {empireEntityId}");

                await Task.WhenAll(getClaimStates, getBuildingStates);

                foreach (var ClaimState in getClaimStates.Result)
                {
                    _nameByEmpireNodeEntityId.Add(ClaimState.OwnerBuildingEntityId, ClaimState.CensoredName);
                }

                foreach (var buildingState in getBuildingStates.Result)
                {
                    var name = !string.IsNullOrEmpty(buildingState.CensoredNickname) ? buildingState.CensoredNickname : "Watchtower";

                    _nameByEmpireNodeEntityId.Add(buildingState.EntityId, name);
                }
            }

            private static void EmpireNodeState_OnInsert(Global.EventContext dbEvent, Global.EmpireNodeState insertedValue)
            {
                if (insertedValue.EmpireEntityId != _empireEntityId)
                {
                    return;
                }

                AddEmpireNodeState(insertedValue);
            }

            private static void EmpireNodeState_OnUpdate(Global.EventContext dbEvent, Global.EmpireNodeState oldValue, Global.EmpireNodeState newValue)
            {
                if (oldValue.EmpireEntityId != _empireEntityId && newValue.EmpireEntityId == _empireEntityId)
                {
                    AddEmpireNodeState(newValue);
                }
                else if (oldValue.EmpireEntityId == _empireEntityId && newValue.EmpireEntityId != _empireEntityId)
                {
                    RemoveEmpireNodeState(oldValue);
                }
            }

            private static void EmpireNodeState_OnDelete(Global.EventContext dbEvent, Global.EmpireNodeState deletedValue)
            {
                if (deletedValue.EmpireEntityId != _empireEntityId)
                {
                    return;
                }

                RemoveEmpireNodeState(deletedValue);
            }

            private static void EmpireSettlementState_OnInsert(Global.EventContext dbEvent, Global.EmpireSettlementState insertedValue)
            {
                if (insertedValue.EmpireEntityId != _empireEntityId)
                {
                    return;
                }

                AddEmpireSettlementState(insertedValue);
            }

            private static void EmpireSettlementState_OnUpdate(Global.EventContext dbEvent, Global.EmpireSettlementState oldValue, Global.EmpireSettlementState newValue)
            {
                if (oldValue.EmpireEntityId != _empireEntityId && newValue.EmpireEntityId == _empireEntityId)
                {
                    AddEmpireSettlementState(newValue);
                }
                else if (oldValue.EmpireEntityId == _empireEntityId && newValue.EmpireEntityId != _empireEntityId)
                {
                    RemoveEmpireSettlementState(oldValue);
                }
            }

            private static void EmpireSettlementState_OnDelete(Global.EventContext dbEvent, Global.EmpireSettlementState deletedValue)
            {
                if (deletedValue.EmpireEntityId != _empireEntityId)
                {
                    return;
                }

                RemoveEmpireSettlementState(deletedValue);
            }

            private static void EmpireNodeSiegeState_OnInsert(Global.EventContext dbEvent, Global.EmpireNodeSiegeState insertedValue)
            {
                if (insertedValue.EmpireEntityId != _empireEntityId)
                {
                    return;
                }

                _siegedEmpireNodes.Add(insertedValue);
                _siegedEmpireNodes.Sort((a, b) =>
                {
                    var activeComparison = b.Active.CompareTo(a.Active);

                    return activeComparison != 0 ? activeComparison : a.Energy.CompareTo(b.Energy);
                });
                SiegedEmpireNodesChanged?.Invoke();
            }

            private static void EmpireNodeSiegeState_OnDelete(Global.EventContext dbEvent, Global.EmpireNodeSiegeState deletedValue)
            {
                if (deletedValue.EmpireEntityId != _empireEntityId)
                {
                    return;
                }

                _siegedEmpireNodes.RemoveAt(_siegedEmpireNodes.FindIndex(x => x.EntityId == deletedValue.EntityId));
                SiegedEmpireNodesChanged?.Invoke();
            }

            private static void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                var settlement = _empireSettlements.Find(s => s.BuildingEntityId == newValue.OwnerBuildingEntityId);
                if (settlement != null)
                {
                    _nameByEmpireNodeEntityId[newValue.OwnerBuildingEntityId] = newValue.CensoredName;
                }
            }

            private static async void AddEmpireNodeState(Global.EmpireNodeState insertedValue)
            {
                _empireNodes.Add(insertedValue);
                _empireNodes.Sort((a, b) => a.Energy.CompareTo(b.Energy));

                var name = await QueryNodeName(insertedValue);
                _nameByEmpireNodeEntityId.Add(insertedValue.EntityId, name);

                EmpireNodesChanged?.Invoke();
            }

            private static void RemoveEmpireNodeState(Global.EmpireNodeState deletedValue)
            {
                _empireNodes.RemoveAt(_empireNodes.FindIndex(x => x.EntityId == deletedValue.EntityId));
                _nameByEmpireNodeEntityId.Remove(deletedValue.EntityId);

                EmpireNodesChanged?.Invoke();
            }

            private static async void AddEmpireSettlementState(Global.EmpireSettlementState insertedValue)
            {
                _empireSettlements.Add(insertedValue);

                var name = await QuerySettlementName(insertedValue);
                _nameByEmpireNodeEntityId.Add(insertedValue.BuildingEntityId, name);

                EmpireNodesChanged?.Invoke();
            }

            private static void RemoveEmpireSettlementState(Global.EmpireSettlementState deletedValue)
            {
                _empireSettlements.RemoveAt(_empireSettlements.FindIndex(x => x.BuildingEntityId == deletedValue.BuildingEntityId));
                _nameByEmpireNodeEntityId.Remove(deletedValue.BuildingEntityId);

                EmpireNodesChanged?.Invoke();
            }

            private static async Task<string> QueryNodeName(Global.EmpireNodeState empireNodeState)
            {
                var nicknameStates = await SpacetimeService.conn.Db.BuildingNicknameState.RemoteQuery($"WHERE entity_id = {empireNodeState.EntityId}");
                return nicknameStates.Length > 0 ? nicknameStates[0].CensoredNickname : string.Empty;
            }

            private static async Task<string> QuerySettlementName(Global.EmpireSettlementState empireSettlementState)
            {
                var claimStates = await SpacetimeService.conn.Db.ClaimState.RemoteQuery($"WHERE owner_building_entity_id = {empireSettlementState.BuildingEntityId}");
                return claimStates.Length > 0 ? claimStates[0].CensoredName : string.Empty;
            }

            #endregion

            #region Public Methods

            public static async void Load(ulong empireEntityId)
            {
                _empireEntityId = empireEntityId;
                _empireNodes.AddRange(SpacetimeService.global.Db.EmpireNodeState.EmpireEntityId.Filter(empireEntityId).OrderBy(x => x.Energy));
                _siegedEmpireNodes.AddRange(SpacetimeService.global.Db.EmpireNodeSiegeState.EmpireEntityId.Filter(empireEntityId).OrderByDescending(x => x.Active).ThenBy(x => x.Energy));
                _empireSettlements.AddRange(SpacetimeService.global.Db.EmpireSettlementState.EmpireEntityId.Filter(empireEntityId));

                await LoadNodeNames(empireEntityId);

                IsLoaded = true;
                LoadingFinished?.Invoke();

                SpacetimeService.global.Db.EmpireNodeState.OnInsert += EmpireNodeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate += EmpireNodeState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeState.OnDelete += EmpireNodeState_OnDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnInsert += EmpireSettlementState_OnInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += EmpireSettlementState_OnUpdate;
                SpacetimeService.global.Db.EmpireSettlementState.OnDelete += EmpireSettlementState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert += EmpireNodeSiegeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete += EmpireNodeSiegeState_OnDelete;
                SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            }

            public static void Dispose()
            {
                _empireEntityId = 0;
                _empireNodes.Clear();
                _empireSettlements.Clear();
                _siegedEmpireNodes.Clear();
                _nameByEmpireNodeEntityId.Clear();
                IsLoaded = false;

                SpacetimeService.global.Db.EmpireNodeState.OnInsert -= EmpireNodeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= EmpireNodeState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeState.OnDelete -= EmpireNodeState_OnDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnInsert -= EmpireSettlementState_OnInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= EmpireSettlementState_OnUpdate;
                SpacetimeService.global.Db.EmpireSettlementState.OnDelete -= EmpireSettlementState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert -= EmpireNodeSiegeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete -= EmpireNodeSiegeState_OnDelete;
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            }

            public static string GetName(ulong entityId)
            {
                if (_nameByEmpireNodeEntityId.TryGetValue(entityId, out var name) && !string.IsNullOrEmpty(name))
                {
                    return name;
                }

                return string.Empty;
            }

            #endregion
        }
    }
}