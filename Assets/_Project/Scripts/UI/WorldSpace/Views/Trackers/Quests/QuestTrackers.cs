using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class QuestTrackers : RishElement<QuestTrackersProps>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            QuestTrackedEntities.OnEntityTrackStart.Add(Sappy.EntityTrackingUpdated);
            QuestTrackedEntities.OnEntityTrackEnd.Add(Sappy.EntityTrackingUpdated);
        }
        void IMountingListener.ElementWillUnmount()
        {
            QuestTrackedEntities.OnEntityTrackStart.Remove(Sappy.EntityTrackingUpdated);
            QuestTrackedEntities.OnEntityTrackEnd.Remove(Sappy.EntityTrackingUpdated);
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var entityInfo in QuestTrackedEntities.TrackedEntities)
            {
                var tracker = entityInfo.Value;
                children.Add(Tracker.Create(
                    key: entityInfo.Key,
                    entityId: entityInfo.Key,
                    entityName: tracker.EntityName,
                    expectedLocation: tracker.CenterLocation,
                    trackerOffset: tracker.LocationOffset,
                    show: Props.showTrackers));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void EntityTrackingUpdated(QuestTrackTarget target) => Dirty();
    }

    [RishValueType]
    public struct QuestTrackersProps
    {
        public bool showTrackers;
    }
}