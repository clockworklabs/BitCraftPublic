using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public static class AuthoritiesState
    {
        public static event Action<byte> EmpirePlayerDataStateByRankChanged;
        public static event Action EmpireTerritoryDescChanged;
        public static ulong EmpireEntityId { get; private set; }
        public static EmpireTerritoryDesc EmpireTerritoryDesc { get; private set; }
        public static int TerritorySize { get; private set; }

        private static readonly Dictionary<byte, List<Global.EmpirePlayerDataState>> EmpirePlayerDataStatesByRank = new();
        private static readonly Dictionary<ulong, string> PlayerNameByPlayerEntityId = new();

        #region Private Methods

        private static void LoadEmpirePlayerDataStateByRank()
        {
            foreach (var empireRankState in SpacetimeService.global.Db.EmpireRankState.EmpireEntityId.Filter(EmpireEntityId))
            {
                EmpirePlayerDataStatesByRank.Add(empireRankState.Rank, new List<Global.EmpirePlayerDataState>());
            }

            foreach (var empirePlayerDataState in SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(EmpireEntityId))
            {
                AddEmpirePlayerDataState(empirePlayerDataState);
            }
        }

        private static void AddEmpirePlayerDataState(Global.EmpirePlayerDataState empirePlayerDataState)
        {
            EmpirePlayerDataStatesByRank[empirePlayerDataState.Rank].Add(empirePlayerDataState);
            EmpirePlayerDataStateByRankChanged?.Invoke(empirePlayerDataState.Rank);
        }

        private static void RemoveEmpirePlayerDataState(Global.EmpirePlayerDataState empirePlayerDataState)
        {
            var empirePlayerDataStates = EmpirePlayerDataStatesByRank[empirePlayerDataState.Rank];
            empirePlayerDataStates.RemoveAt(empirePlayerDataStates.FindIndex(x => x.EntityId == empirePlayerDataState.EntityId));

            EmpirePlayerDataStateByRankChanged?.Invoke(empirePlayerDataState.Rank);
        }

        private static async Task LoadPlayerNames()
        {
            var playerNames = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"JOIN empire_player_data_state ON empire_player_data_state.entity_id = player_username_state.entity_id WHERE empire_player_data_state.empire_entity_id = {EmpireEntityId}");

            foreach (var playerName in playerNames)
            {
                PlayerNameByPlayerEntityId.Add(playerName.EntityId, playerName.CensoredUsername);
            }
        }

        private static async Task<string> QueryPlayerName(ulong playerEntityId)
        {
            var playerStates = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {playerEntityId}");

            return playerStates.FirstOrDefault()?.CensoredUsername;
        }

        private static async void EmpirePlayerDataState_OnInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
        {
            if (insertedValue.EmpireEntityId == EmpireEntityId)
            {
                AddEmpirePlayerDataState(insertedValue);
                PlayerNameByPlayerEntityId.Add(insertedValue.EntityId, await QueryPlayerName(insertedValue.EntityId));
            }
        }

        private static async void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
        {
            RemoveEmpirePlayerDataState(oldValue);
            AddEmpirePlayerDataState(newValue);

            if (oldValue.EmpireEntityId != EmpireEntityId && newValue.EmpireEntityId == EmpireEntityId)
            {
                PlayerNameByPlayerEntityId.Add(newValue.EntityId, await QueryPlayerName(newValue.EntityId));
            }
            else if (oldValue.EmpireEntityId == EmpireEntityId && newValue.EmpireEntityId != EmpireEntityId)
            {
                PlayerNameByPlayerEntityId.Remove(newValue.EntityId);
            }
        }

        private static void EmpirePlayerDataState_OnDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
        {
            if (deletedValue.EmpireEntityId == EmpireEntityId)
            {
                RemoveEmpirePlayerDataState(deletedValue);
                PlayerNameByPlayerEntityId.Remove(deletedValue.EntityId);
            }
        }

        private static void EmpireChunkState_OnInsert(Global.EventContext dbEvent, Global.EmpireChunkState insertedValue)
        {
            if (insertedValue.IsOwnedExclusively(EmpireEntityId))
            {
                TerritorySize++;
                UpdateEmpireTerritoryDesc();
            }
        }

        private static void EmpireChunkState_OnUpdate(Global.EventContext dbEvent, Global.EmpireChunkState oldValue, Global.EmpireChunkState newValue)
        {
            var wasOccupied = oldValue.IsOwnedExclusively(EmpireEntityId);
            var isOccupied = newValue.IsOwnedExclusively(EmpireEntityId);

            if (!wasOccupied && isOccupied)
            {
                TerritorySize++;
                UpdateEmpireTerritoryDesc();
            }
            else if (wasOccupied && !isOccupied)
            {
                TerritorySize--;
                UpdateEmpireTerritoryDesc();
            }
        }

        private static void EmpireChunkState_OnDelete(Global.EventContext dbEvent, Global.EmpireChunkState deletedValue)
        {
            if (deletedValue.IsOwnedExclusively(EmpireEntityId))
            {
                TerritorySize--;
                UpdateEmpireTerritoryDesc();
            }
        }

        private static void UpdateEmpireTerritoryDesc()
        {
            var empireTerritoryDesc = EmpireTerritoryDesc.Get(TerritorySize);
            if (EmpireTerritoryDesc == empireTerritoryDesc)
            {
                return;
            }

            EmpireTerritoryDesc = empireTerritoryDesc;
            EmpireTerritoryDescChanged?.Invoke();
        }

        #endregion

        #region Public Methods

        public static async void Load(ulong empireEntityId)
        {
            EmpireEntityId = empireEntityId;
            LoadEmpirePlayerDataStateByRank();
            TerritorySize = SpacetimeService.global.Db.EmpireChunkState.EmpireEntityId.Filter(empireEntityId).Count();
            EmpireTerritoryDesc = EmpireTerritoryDesc.Get(TerritorySize);
            await LoadPlayerNames();

            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
            SpacetimeService.global.Db.EmpireChunkState.OnInsert += EmpireChunkState_OnInsert;
            SpacetimeService.global.Db.EmpireChunkState.OnUpdate += EmpireChunkState_OnUpdate;
            SpacetimeService.global.Db.EmpireChunkState.OnDelete += EmpireChunkState_OnDelete;
        }

        public static void Dispose()
        {
            EmpireEntityId = 0;
            EmpirePlayerDataStatesByRank.Clear();
            PlayerNameByPlayerEntityId.Clear();
            EmpireTerritoryDesc = null;
            TerritorySize = 0;

            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
            SpacetimeService.global.Db.EmpireChunkState.OnInsert -= EmpireChunkState_OnInsert;
            SpacetimeService.global.Db.EmpireChunkState.OnUpdate -= EmpireChunkState_OnUpdate;
            SpacetimeService.global.Db.EmpireChunkState.OnDelete -= EmpireChunkState_OnDelete;
        }

        public static IReadOnlyList<Global.EmpirePlayerDataState> GetEmpirePlayerDataStates(byte rank) => EmpirePlayerDataStatesByRank[rank];

        public static string GetUsername(ulong entityId) => PlayerNameByPlayerEntityId.TryGetValue(entityId, out var playerName) ? playerName : string.Empty;

        public static int GetAvailableRankCount(byte rank)
        {
            var unlockedRankCount = EmpireTerritoryDesc.Ranks[rank];
            if (unlockedRankCount == 0)
            {
                return 0;
            }

            return unlockedRankCount - EmpirePlayerDataStatesByRank[rank].Count;
        }

        #endregion
    }
}