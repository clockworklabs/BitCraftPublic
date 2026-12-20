using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class EnemyTracker : RishElement<EnemyTrackerProps, EnemyTrackerState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            CompendiumTrackedTargets.Subscribe();
            CompendiumTrackedTargets.OnTargetChanged.Add(Sappy.OnTargetChanged);
        }
        void IMountingListener.ElementWillUnmount()
        {
            CompendiumTrackedTargets.OnTargetChanged.Remove(Sappy.OnTargetChanged);
            CompendiumTrackedTargets.Unsubscribe();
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
                icon: BasicIcons.Claw,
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

        [SapTarget]
        private void OnTargetChanged(CompendiumTrackingState.CompendiumTrackedEntity entity)
        {
            if (entity.EntityType != EntityType.Enemy || entity.DescriptionId != (int)TrackedEnemyDescId) return;

            UpdateState();
        }

        private void UpdateState()
        {
            var enemyDescId = TrackedEnemyDescId;
            if (enemyDescId == 0 || !EnemyDesc.TryGet(enemyDescId, out var desc) ||
                !CompendiumTrackedTargets.TryGet(EntityType.Enemy, (int)enemyDescId, out var target))
            {
                SetEntityId(0);
                return;
            }

            SetEntityId(target.EntityId);
            SetName(desc.Name);
            SetHexTile(target.HexTile);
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