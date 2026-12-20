using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers : RishElement<ClaimTrackersProps>, IMountingListener
    {
        private const int RuinedTownBuildingId = 292245080;
        private const int RuinedWaystoneBuildingId = 359099015;

        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static List<RuinedTownData> RuinedTowns { get; } = new();
        private static HashSet<ulong> PlayerSettlements { get; } = new();
        public static ulong LocalPlayerHomeClaimEntityId { get; set; }
        public static ulong LocalPlayerQuickTeleportClaimEntityId { get; set; }

        private static int _instancesCount;
        private static int InstancesCount
        {
            get => _instancesCount;
            set
            {
                if (_instancesCount == value) return;

                var subscribed = _instancesCount > 0;

                _instancesCount = value;

                if (value > 0)
                {
                    if (subscribed) return;
                    Setup();
                    SpacetimeService.conn.Db.ClaimState.OnInsert += SappyGroup.ClaimState_OnInsert;
                    SpacetimeService.conn.Db.ClaimState.OnDelete += SappyGroup.ClaimState_OnDelete;
                    SpacetimeService.conn.Db.PlayerState.OnUpdate += SappyGroup.PlayerState_OnUpdate;
                    SpacetimeService.global.Db.PlayerHousingState.OnInsert += SappyGroup.PlayerHousingState_OnInsert;
                    SpacetimeService.global.Db.PlayerHousingState.OnDelete += SappyGroup.PlayerHousingState_OnDelete;
                    SpacetimeService.global.Db.PlayerHousingState.OnUpdate += SappyGroup.PlayerHousingState_OnUpdate;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.conn.Db.ClaimState.OnInsert -= SappyGroup.ClaimState_OnInsert;
                    SpacetimeService.conn.Db.ClaimState.OnDelete -= SappyGroup.ClaimState_OnDelete;
                    SpacetimeService.conn.Db.PlayerState.OnUpdate -= SappyGroup.PlayerState_OnUpdate;
                    SpacetimeService.global.Db.PlayerHousingState.OnInsert -= SappyGroup.PlayerHousingState_OnInsert;
                    SpacetimeService.global.Db.PlayerHousingState.OnDelete -= SappyGroup.PlayerHousingState_OnDelete;
                    SpacetimeService.global.Db.PlayerHousingState.OnUpdate -= SappyGroup.PlayerHousingState_OnUpdate;
                    RuinedTowns.Clear();
                    PlayerSettlements.Clear();
                    LocalPlayerHomeClaimEntityId = 0;
                    LocalPlayerQuickTeleportClaimEntityId = 0;
                }
            }
        }

        void IMountingListener.ElementDidMount()
        {
            InstancesCount++;
            OnDirty.Add(Sappy.MakeDirty);
        }
        void IMountingListener.ElementWillUnmount()
        {
            OnDirty.Remove(Sappy.MakeDirty);
            InstancesCount--;
        }

        protected override Element Render()
        {
            var children = new Children();
            if (!Props.hidePlayerClaims)
            {
                foreach (var entityId in PlayerSettlements)
                {
                    children.Add(AbstractTracker.Create(
                        key: entityId,
                        entityId: entityId,
                        show: Props.showTrackers,
                        hideHomesteads: Props.hideHomesteads,
                        tierRange: Props.tierRange,
                        isLocalPlayerHome: LocalPlayerHomeClaimEntityId == entityId,
                        isLocalPlayerTeleport: LocalPlayerQuickTeleportClaimEntityId == entityId));
                }
            }

            foreach (var data in RuinedTowns)
            {
                children.Add(ClaimTracker.Create(
                    key: data.entityId,
                    entityId: data.entityId,
                    buildingEntityId: data.buildingEntityId,
                    show: Props.showTrackers,
                    hexTile: data.hexTile,
                    name: data.name,
                    supplied: true,
                    isLocalPlayerHome: LocalPlayerHomeClaimEntityId == data.entityId,
                    isLocalPlayerTeleport: LocalPlayerQuickTeleportClaimEntityId == data.entityId,
                    waystoneEntityId: data.waystoneEntityId,
                    waystoneHexTile: data.waystoneHexTile,
                    discovered: true));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimState>.RowEventHandler))]
        private static void ClaimState_OnInsert(EventContext context, ClaimState row)
        {
            Add(row);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ClaimState>.RowEventHandler))]
        private static void ClaimState_OnDelete(EventContext context, ClaimState row)
        {
            Remove(row.EntityId);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerState>.UpdateEventHandler))]
        private static void PlayerState_OnUpdate(EventContext context, PlayerState oldRow, PlayerState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;

            Setup(newRow);
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.PlayerHousingState>.RowEventHandler))]
        private static void PlayerHousingState_OnInsert(Global.EventContext context, Global.PlayerHousingState row)
        {
            if (row.EntityId != Player.LocalEntityId) return;

            Setup(row);
        }
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.PlayerHousingState>.RowEventHandler))]
        private static void PlayerHousingState_OnDelete(Global.EventContext context, Global.PlayerHousingState row)
        {
            if (row.EntityId != Player.LocalEntityId) return;

            Setup((Global.PlayerHousingState)null);
        }
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.PlayerHousingState>.UpdateEventHandler))]
        private static void PlayerHousingState_OnUpdate(Global.EventContext context, Global.PlayerHousingState oldRow, Global.PlayerHousingState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;

            Setup(newRow);
        }

        // Run one-off query. If the connection is down, return null.
        private static async Task<T[]> RemoteQueryOrNull<T>(Func<Task<T[]>> query)
        {
            if (SpacetimeService.conn == null || !SpacetimeService.conn.IsActive ||
                SpacetimeService.global == null || !SpacetimeService.global.IsActive)
            {
                return null;
            }

            try
            {
                return await query();
            }
            catch (Exception e) when (e is InvalidOperationException or OperationCanceledException or UnknownResultException)
            {
                return null;
            }
        }

        private static async void LoadRuinedTowns()
        {
            var ruinedTownBuildings = await RemoteQueryOrNull(() => SpacetimeService.conn.Db.BuildingState.RemoteQuery($"WHERE building_description_id = {RuinedTownBuildingId}"));
            if (ruinedTownBuildings == null)
            {
                return;
            }
            var ruinedWaystoneBuildings = await RemoteQueryOrNull(() => SpacetimeService.conn.Db.BuildingState.RemoteQuery($"WHERE building_description_id = {RuinedWaystoneBuildingId}"));
            if (ruinedWaystoneBuildings == null)
            {
                return;
            }

            var claimsCount = ruinedTownBuildings.Length;

            var locationTasks = new List<Task<LocationState[]>>();
            var claimTasks = new List<Task<Global.ClaimState[]>>();

            var localClaimEntityIds = new HashSet<ulong>();

            foreach (var building in ruinedTownBuildings)
            {
                var claimEntityId = building.ClaimEntityId;

                locationTasks.Add(SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE entity_id = {building.EntityId}"));
                claimTasks.Add(SpacetimeService.global.Db.ClaimState.RemoteQuery($"WHERE entity_id = {claimEntityId}"));

                localClaimEntityIds.Add(claimEntityId);
            }
            foreach (var building in ruinedWaystoneBuildings)
            {
                locationTasks.Add(SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE entity_id = {building.EntityId}"));
                claimTasks.Add(SpacetimeService.global.Db.ClaimState.RemoteQuery($"WHERE entity_id = {building.ClaimEntityId}"));
            }

            LocationState[][] locationResults;
            Global.ClaimState[][] claimResults;
            try
            {
                locationResults = await Task.WhenAll(locationTasks);
                claimResults = await Task.WhenAll(claimTasks);
            }
            catch (Exception e) when (e is InvalidOperationException or OperationCanceledException or UnknownResultException)
            {
                return; //Disconnected mid-load; the next Setup reloads the towns.
            }

            var waystoneLocations = new Dictionary<ulong, SmallHexTile>();
            var waystoneEntityIdByClaimEntityId = new Dictionary<ulong, ulong>();

            for (int i = 0, n = ruinedWaystoneBuildings.Length; i < n; i++)
            {
                var ruinedWaystone = ruinedWaystoneBuildings[i];
                var location = locationResults[i + claimsCount][0];

                waystoneLocations.Add(ruinedWaystone.EntityId, location.SmallHexTileCoordinates);
                waystoneEntityIdByClaimEntityId.Add(ruinedWaystone.ClaimEntityId, ruinedWaystone.EntityId);
            }

            RuinedTowns.Clear();
            for (int i = 0, n = locationResults.Length; i < n; i++)
            {
                var isRuinedTown = i < claimsCount;

                var claim = claimResults[i][0];
                var claimEntityId = claim.EntityId;

                if (!isRuinedTown && localClaimEntityIds.Contains(claimEntityId)) continue;

                var claimName = claim.Name;
                var claimLocation = locationResults[i][0].SmallHexTileCoordinates;

                BuildingState building;
                ulong waystoneEntityId;
                SmallHexTile waystoneLocation;

                if (isRuinedTown)
                {
                    building = ruinedTownBuildings[i];
                    waystoneEntityId = waystoneEntityIdByClaimEntityId[claimEntityId];
                    waystoneLocation = waystoneLocations[waystoneEntityId];
                }
                else
                {
                    building = ruinedWaystoneBuildings[i - claimsCount];
                    waystoneEntityId = building.EntityId;
                    waystoneLocation = claimLocation;
                }

                var buildingEntityId = building.EntityId;

                RuinedTowns.Add(new RuinedTownData
                {
                    entityId = claimEntityId,
                    buildingEntityId = buildingEntityId,
                    hexTile = claimLocation,
                    name = claimName,
                    waystoneEntityId = waystoneEntityId,
                    waystoneHexTile = waystoneLocation
                });

                OnDirtyStem.Send();
            }
        }

        private static void Setup()
        {
            LoadRuinedTowns();
            foreach (var state in ClaimState.Enumerator)
            {
                Add(state);
            }
            Setup(PlayerState.Get(Player.LocalEntityId));
            Setup(Global.PlayerHousingState.Get(Player.LocalEntityId));
        }

        private static void Add(ClaimState state)
        {
            if (state == null)
            {
                return;
            }

            if (state.Neutral)
            {
                return;
            }

            if (PlayerSettlements.Add(state.EntityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            if (PlayerSettlements.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        // TODO: We can probably improve the Remote Queries
        private static async void Setup(PlayerState state)
        {
            if (state == null)
            {
                SetLocalPlayerQuickTeleportClaimEntityId(0);
                return;
            }

            var teleport = state.TeleportLocation;
            var teleportType = teleport.LocationType;
            if (teleportType is TeleportLocationType.BirthLocation or TeleportLocationType.CustomLocation)
            {
                SetLocalPlayerQuickTeleportClaimEntityId(0);
                return;
            }

            var teleportLocation = teleport.Location;
            var teleportCoordinates = teleportLocation.ToOffsetCoordinates();
            var locationResult = await RemoteQueryOrNull(() => SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE x = {teleportCoordinates.X} AND z = {teleportCoordinates.Z} AND chunk_index = {teleportLocation.Coordinates.ChunkCoordinates.ChunkIndex}"));
            if (locationResult == null)
            {
                return; //Disconnected; keep the last known claim until the next player state update.
            }
            if (locationResult.Length <= 0)
            {
                SetLocalPlayerQuickTeleportClaimEntityId(0);
                return;
            }

            ulong claimEntityId = 0;
            foreach (var location in locationResult)
            {
                var claimTileResult = await RemoteQueryOrNull(() => SpacetimeService.conn.Db.ClaimTileState.RemoteQuery($"WHERE entity_id = {location.EntityId}"));
                if (claimTileResult == null)
                {
                    return;
                }
                if (claimTileResult.Length > 0)
                {
                    claimEntityId = claimTileResult[0].ClaimId;
                    break;
                }
            }

            SetLocalPlayerQuickTeleportClaimEntityId(claimEntityId);
        }

        private static async void Setup(Global.PlayerHousingState state)
        {
            ulong claimEntityId;
            if (state != null)
            {
                var buildingEntityId = state.EntranceBuildingEntityId;
                if (!BuildingState.TryGet(buildingEntityId, out var buildingState))
                {
                    var results = await RemoteQueryOrNull(() => SpacetimeService.conn.Db.BuildingState.RemoteQuery($"WHERE entity_id = {buildingEntityId}"));
                    if (results == null)
                    {
                        return; //Disconnected; keep the last known home claim.
                    }
                    buildingState = results.Length > 0 ? results[0] : null;
                }
                claimEntityId = buildingState?.ClaimEntityId ?? 0;
            }
            else
            {
                claimEntityId = 0;
            }

            SetLocalPlayerHomeClaimEntityId(claimEntityId);
        }

        private static void SetLocalPlayerQuickTeleportClaimEntityId(ulong value)
        {
            if (LocalPlayerQuickTeleportClaimEntityId == value) return;
            LocalPlayerQuickTeleportClaimEntityId = value;
            OnDirtyStem.Send();
        }

        private static void SetLocalPlayerHomeClaimEntityId(ulong value)
        {
            if (LocalPlayerHomeClaimEntityId == value) return;
            LocalPlayerHomeClaimEntityId = value;
            OnDirtyStem.Send();
        }
    }

    [RishValueType]
    public struct ClaimTrackersProps
    {
        public bool showTrackers;
        public bool hidePlayerClaims;
        public bool hideHomesteads;
        public Vector2Int? tierRange;
    }

    public struct RuinedTownData
    {
        public ulong entityId;
        public ulong buildingEntityId;
        public SmallHexTile hexTile;
        public RishString name;
        public ulong waystoneEntityId;
        public SmallHexTile waystoneHexTile;
    }
}