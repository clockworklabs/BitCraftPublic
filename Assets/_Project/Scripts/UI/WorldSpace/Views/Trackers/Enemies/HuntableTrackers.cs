using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class HuntableTracker : RishElement<EnemyTrackerProps, EnemyTrackerState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            Player.Local.OnPlayerLargeTileChanged += Sappy.OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.EnemyState.OnInsert += Sappy.EnemyState_OnInsert;
            SpacetimeService.conn.Db.EnemyState.OnDelete += Sappy.EnemyState_OnDelete;
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;

        }
        void IMountingListener.ElementWillUnmount()
        {
            Player.Local.OnPlayerLargeTileChanged -= Sappy.OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.EnemyState.OnInsert -= Sappy.EnemyState_OnInsert;
            SpacetimeService.conn.Db.EnemyState.OnDelete -= Sappy.EnemyState_OnDelete;
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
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
                    title: State.name,
                    hexTile: State.hexTile,
                    customTracking: true,
                    actionLabel: "Stop Tracking",
                    action: Sappy.Clear))
            : Element.Null;

        [SapTarget]
        private void Clear() => CompendiumTrackingState.Clear(EntityType.Enemy, (int)TrackedEnemyDescId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, EnemyState>.RowEventHandler))]
        private void EnemyState_OnInsert(EventContext ctx, EnemyState insertedValue)
        {
            if (insertedValue.EnemyType != TrackedEnemyDescId)
            {
                return;
            }

            UpdateState();
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, EnemyState>.RowEventHandler))]
        private void EnemyState_OnDelete(EventContext ctx, EnemyState deletedValue)
        {
            if (deletedValue.EntityId != State.entityId) return;

            UpdateState();
        }

        [SapTarget(typeof(Player.PlayerLargeTileChangedDelegate))]
        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            UpdateState();
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
        private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState _previous, MobileEntityState newValue)
        {
            if (newValue.EntityId == State.entityId)
            {
                SetHexTile(newValue.Location.ParentSmallTile);
            }
        }

        private void UpdateState()
        {
            var enemyDescId = TrackedEnemyDescId;
            if (enemyDescId == 0 || !EnemyDesc.TryGet(enemyDescId, out var desc))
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

            foreach (var r in SpacetimeService.conn.Db.EnemyState.Iter())
            {
                if (!r.Description.Huntable || r.EnemyType != TrackedEnemyDescId)
                {
                    continue;
                }

                var mobileEntityState = SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(r.EntityId);
                if (mobileEntityState == null)
                {
                    continue;
                }

                if (mobileEntityState.Dimension != playerDimension)
                {
                    continue;
                }

                var location = mobileEntityState.Location.ParentSmallTile;
                var dist = playerCoordinates.DistanceTo(location);
                if (dist >= nearestDist) continue;

                nearestId = r.EntityId;
                nearestDist = dist;
                nearestCoord = location;
            }

            SetEntityId(nearestId);
            SetName(desc.Name);
            SetHexTile(nearestCoord);
        }

        private EnemyType TrackedEnemyDescId => (EnemyType)Props.descriptionId;
    }

    [RishValueType]
    public struct EnemyTrackerProps
    {
        public bool show;
        public int descriptionId;
    }

    [RishValueType]
    public struct EnemyTrackerState
    {
        public ulong entityId;
        public RishString name;
        public SmallHexTile hexTile;
    }
}