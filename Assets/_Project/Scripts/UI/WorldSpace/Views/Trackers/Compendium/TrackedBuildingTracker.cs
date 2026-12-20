using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TrackedBuildingTracker : RishElement<TrackedBuildingTrackerProps, TrackedBuildingTrackerState>, IMountingListener, IPropsListener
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
                icon: BasicIcons.Castle,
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

        [SapTarget]
        private void OnTargetChanged(CompendiumTrackingState.CompendiumTrackedEntity entity)
        {
            if (entity.EntityType != EntityType.Building || entity.DescriptionId != Props.descriptionId) return;

            UpdateState();
        }

        private void UpdateState()
        {
            if (!BuildingDesc.TryGet(Props.descriptionId, out var description) ||
                !CompendiumTrackedTargets.TryGet(EntityType.Building, Props.descriptionId, out var target))
            {
                SetEntityId(0);
                return;
            }

            SetEntityId(target.EntityId);
            SetName(description.Name);
            SetHexTile(target.HexTile);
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