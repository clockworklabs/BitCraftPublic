using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TrackedBuildingTracker : RishElement<TrackedBuildingTrackerProps, TrackedBuildingTrackerState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            Player.Local.OnPlayerLargeTileChanged += Sappy.OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert += Sappy.BuildingState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete += Sappy.BuildingState_OnDelete;

        }

        void IMountingListener.ElementWillUnmount()
        {
            Player.Local.OnPlayerLargeTileChanged -= Sappy.OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert -= Sappy.BuildingState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete -= Sappy.BuildingState_OnDelete;
        }

        void IPropsListener.PropsDidChange()
        {
            UpdateState();
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Props.show && State.entityId > 0
            ? IconTracker.Create(
                layer: 3,
                forceTracking: true,
                trackingEntityId: State.entityId,
                hexTile: State.hexTile,
                icon: BasicIcons.Track,
                detailedMapZoom: MapZoom.Map | MapZoom.Minimap,
                title: State.name,
                menu: Tracker.SimpleMenu.Create(
                    entityId: State.entityId,
                    hexTile: State.hexTile,
                    title: State.name,
                    customTracking: true,
                    actionLabel: "Stop Tracking",
                    action: Clear))
            : Element.Null;

        [SapTarget]
        private void Clear() => CompendiumTrackingState.Clear(EntityType.Building, Props.descriptionId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private void BuildingState_OnInsert(EventContext context, BuildingState row)
        {
            if (row.BuildingDescriptionId == Props.descriptionId)
            {
                UpdateState();
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private void BuildingState_OnDelete(EventContext context, BuildingState row)
        {
            if (row.EntityId == State.entityId)
            {
                UpdateState();
            }
        }

        [SapTarget(typeof(Player.PlayerLargeTileChangedDelegate))]
        private void OnPlayerLargeTileChanged(Player player, LargeHexTile previousTile, LargeHexTile newTile)
        {
            UpdateState();
        }

        private void UpdateState()
        {
            if (!BuildingDesc.TryGet(Props.descriptionId, out var description))
            {
                SetEntityId(0);
                return;
            }

            var playerMobileEntity = MobileEntityState.Get(Player.LocalEntityId);
            var playerLocation = playerMobileEntity.Location;
            var playerDimension = playerLocation.Dimension;
            var playerCoordinates = playerLocation.ParentSmallTile;

            ulong nearestId = 0;
            var nearestDistance = int.MaxValue;
            var nearestCoordinates = new SmallHexTile();

            foreach (var building in SpacetimeService.conn.Db.BuildingState.BuildingDescriptionId.Filter(Props.descriptionId))
            {
                if (!LocationState.TryGet(building.EntityId, out var location) || location.Dimension != playerDimension) continue;

                var distance = playerCoordinates.DistanceTo(location.SmallHexTileCoordinates);
                if (distance >= nearestDistance) continue;

                nearestId = building.EntityId;
                nearestDistance = distance;
                nearestCoordinates = location.SmallHexTileCoordinates;
            }

            SetEntityId(nearestId);
            SetName(description.Name);
            SetHexTile(nearestCoordinates);
        }
    }

    [RishValueType]
    public struct TrackedBuildingTrackerProps
    {
        public bool show;
        public int descriptionId;
    }

    [RishValueType]
    public struct TrackedBuildingTrackerState
    {
        public ulong entityId;
        public RishString name;
        public SmallHexTile hexTile;
    }
}