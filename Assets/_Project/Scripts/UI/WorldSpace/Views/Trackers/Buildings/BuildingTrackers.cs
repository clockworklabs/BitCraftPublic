using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class BuildingTrackers : RishElement<BuildingTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;
        private static HashSet<ulong> Buildings { get; } = new();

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
                    SpacetimeService.conn.Db.BuildingState.OnInsert += SappyGroup.BuildingState_OnInsert;
                    SpacetimeService.conn.Db.BuildingState.OnDelete += SappyGroup.BuildingState_OnDelete;
                }
                else
                {
                    if (!subscribed) return;

                    SpacetimeService.conn.Db.BuildingState.OnInsert -= SappyGroup.BuildingState_OnInsert;
                    SpacetimeService.conn.Db.BuildingState.OnDelete -= SappyGroup.BuildingState_OnDelete;
                    Buildings.Clear();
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
            foreach (var entityId in Buildings)
            {
                children.Add(BuildingTracker.Create(
                    key: entityId,
                    entityId: entityId,
                    show: Props.showTrackers));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private static void BuildingState_OnInsert(EventContext context, BuildingState row) => SetIncluded(row.EntityId, HasMapIcon(row));

        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private static void BuildingState_OnDelete(EventContext context, BuildingState row) => Remove(row.EntityId);

        private static void Setup()
        {
            foreach (var buildingState in SpacetimeService.conn.Db.BuildingState.Iter())
            {
                SetIncluded(buildingState.EntityId, HasMapIcon(buildingState));
            }
        }

        private static bool HasMapIcon(BuildingState state) => state != null && BuildingMapIconDesc.TryGet(state.BuildingDescriptionId, out _);

        private static void SetIncluded(ulong entityId, bool included)
        {
            if (included)
            {
                Add(entityId);
            }
            else
            {
                Remove(entityId);
            }
        }

        private static void Add(ulong entityId)
        {
            if (Buildings.Add(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            if (Buildings.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }
    }

    [RishValueType]
    public struct BuildingTrackersProps
    {
        public bool showTrackers;
    }
}