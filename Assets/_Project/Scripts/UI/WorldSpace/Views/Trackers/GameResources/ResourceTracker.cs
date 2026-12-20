using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ResourceTracker : RishElement<ResourceTrackerProps, ResourceTrackerState>, IMountingListener, IPropsListener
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
                icon: BasicIcons.DiamondTracking,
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
        private void OnTargetChanged(CompendiumTrackingState.CompendiumTrackedEntity entity)
        {
            if (entity.EntityType != EntityType.Resource || entity.DescriptionId != TrackedResourceDescId) return;

            UpdateState();
        }

        private void UpdateState()
        {
            var resourceDescId = TrackedResourceDescId;
            if (resourceDescId == 0 || !ResourceDesc.TryGet(resourceDescId, out var desc) ||
                !CompendiumTrackedTargets.TryGet(EntityType.Resource, resourceDescId, out var target))
            {
                SetEntityId(0);
                return;
            }

            SetEntityId(target.EntityId);
            SetName(desc.Name);
            SetHexTile(target.HexTile);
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