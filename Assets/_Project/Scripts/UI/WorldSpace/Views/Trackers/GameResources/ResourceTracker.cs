using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    // TODO: We can improve performance by following a pattern similar to DungeonTrackers
    public partial class ResourceTracker : RishElement<ResourceTrackerProps, ResourceTrackerState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            Player.Local.OnPlayerLargeTileChanged += Sappy.OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert += Sappy.ResourceState_OnInsert;
            SpacetimeService.conn.Db.ResourceState.OnDelete += Sappy.ResourceState_OnDelete;

        }
        void IMountingListener.ElementWillUnmount()
        {
            Player.Local.OnPlayerLargeTileChanged -= Sappy.OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert -= Sappy.ResourceState_OnInsert;
            SpacetimeService.conn.Db.ResourceState.OnDelete -= Sappy.ResourceState_OnDelete;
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

        [SapTarget(typeof(RemoteTableHandle<EventContext, ResourceState>.RowEventHandler))]
        private void ResourceState_OnInsert(EventContext context, ResourceState row)
        {
            if (row.ResourceId != TrackedResourceDescId) return;

            UpdateState();
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ResourceState>.RowEventHandler))]
        private void ResourceState_OnDelete(EventContext context, ResourceState row)
        {
            if (row.EntityId != State.entityId) return;

            UpdateState();
        }

        [SapTarget(typeof(Player.PlayerLargeTileChangedDelegate))]
        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            UpdateState();
        }

        private void UpdateState()
        {
            var resourceDescId = TrackedResourceDescId;
            if (resourceDescId == 0 || !ResourceDesc.TryGet(resourceDescId, out var desc))
            {
                SetEntityId(0);
                return;
            }

            var playerMobileEntity = MobileEntityState.Get(Player.LocalEntityId);
            var playerLocation = playerMobileEntity.Location;
            var playerDimension = playerLocation.Dimension;
            var playerCoordinates = playerLocation.ParentSmallTile;

            ulong nearestId = 0;
            var nearestDist = int.MaxValue;
            var nearestCoord = new SmallHexTile();

            foreach (var r in SpacetimeService.conn.Db.ResourceState.ResourceId.Filter(resourceDescId))
            {
                if (!LocationState.TryGet(r.EntityId, out var location) || location.Dimension != playerDimension) continue;

                var dist = playerCoordinates.DistanceTo(location.SmallHexTileCoordinates);
                if (dist >= nearestDist) continue;

                nearestId = r.EntityId;
                nearestDist = dist;
                nearestCoord = location.SmallHexTileCoordinates;
            }

            SetEntityId(nearestId);
            SetName(desc.Name);
            SetHexTile(nearestCoord);
        }

        [SapTarget]
        private void Clear() => CompendiumTrackingState.Clear(EntityType.Resource, TrackedResourceDescId);

        private int TrackedResourceDescId => Props.descriptionId;
    }

    [RishValueType]
    public struct ResourceTrackerProps
    {
        public bool show;
        public int descriptionId;
    }

    [RishValueType]
    public struct ResourceTrackerState
    {
        public ulong entityId;
        public RishString name;
        public SmallHexTile hexTile;
    }
}