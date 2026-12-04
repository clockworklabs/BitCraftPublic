using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class Tasks : RishElement<TasksProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                foreach (var entityId in Props.tasks)
                {
                    children.Add(Task.Create(
                        key: entityId,
                        entityId: entityId,
                        travelerEntityId: Props.travelerEntityId,
                        withinTravelerProximity: Props.withinTravelerProximity,
                        credits: Props.credits,
                        overlayAction: Props.overlayAction));
                }

                return VScrollView.Create(className: "flex-grow-1", showOverflow: true, children: Grid.Create(gap: 2, alignment: Grid.Alignment.Left, children: children));
            }
        }

        [RishValueType]
        public struct TasksProps
        {
            public RishList<ulong> tasks;
            public ulong travelerEntityId;
            public bool withinTravelerProximity;
            public uint credits;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }
    }
}