using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class CompendiumTrackers : RishElement<CompendiumTrackersProps>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            CompendiumTrackingState.OnChanged += Sappy.MakeDirty;
        }

        void IMountingListener.ElementWillUnmount()
        {
            CompendiumTrackingState.OnChanged -= Sappy.MakeDirty;
        }

        protected override Element Render()
        {
            if (!Props.showTrackers) return Element.Null;

            var children = new Children();
            foreach (var descriptionId in CompendiumTrackingState.GetTrackedDescriptionIds(EntityType.Resource))
            {
                children.Add(ResourceTracker.Create(
                    key: Key(EntityType.Resource, descriptionId),
                    show: Props.showTrackers,
                    descriptionId: descriptionId));
            }

            foreach (var descriptionId in CompendiumTrackingState.GetTrackedDescriptionIds(EntityType.Enemy))
            {
                children.Add(HuntableTracker.Create(
                    key: Key(EntityType.Enemy, descriptionId),
                    show: Props.showTrackers,
                    descriptionId: descriptionId));
            }

            foreach (var descriptionId in CompendiumTrackingState.GetTrackedDescriptionIds(EntityType.Building))
            {
                children.Add(TrackedBuildingTracker.Create(
                    key: Key(EntityType.Building, descriptionId),
                    show: Props.showTrackers,
                    descriptionId: descriptionId));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        private static ulong Key(EntityType entityType, int descriptionId) => ((ulong)entityType << 32) | (uint)descriptionId;
    }

    [RishValueType]
    public struct CompendiumTrackersProps
    {
        public bool showTrackers;
    }
}