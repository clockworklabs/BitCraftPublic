using System;
using System.Linq;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class Entries : RishElement<EntriesProps>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SharedState.OnDirty += Dirty;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SharedState.OnDirty -= Dirty;
            }

            protected override Element Render()
            {
                if (Props.loading)
                {
                    return VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center",
                            "mt-3"
                        },
                        gap: 2,
                        children: new Children
                        {
                            LoadingSpinner.Create(),
                            H5.Create(className: "text-center", text: "Searching for waystones...")
                        });
                }

                var entries = SharedState.GetAllWaystones().Where(e => BitCraft.Global.RegionControlInfo.CanTransferToRegion(e.RegionIndex)).ToList();
                if (entries.Count <= 0)
                {
                    return Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "mt-3"
                        },
                        children: H5.Create(className: "text-center", text: "No nearby waystones found"));
                }

                if (!SharedState.IsVisible())
                {
                    return Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "mt-3"
                        },
                        children: H5.Create(className: "text-center", text: "No results"));
                }

                var children = new Children();
                foreach (var entry in entries)
                {
                    var waystoneEntityId = entry.EntityId;
                    if (!entry.Visible || Props.entityId == waystoneEntityId) continue;

                    children.Add(WaystoneEntry.Create(
                        key: waystoneEntityId,
                        fromEntityId: Props.entityId,
                        entityId: waystoneEntityId,
                        onOverlay: OnOverlay));
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 2,
                    children: new Children
                    {
                        HStack.Create(
                            className: new ClassName
                            {
                                "px-3",
                                "themed",
                                "text-sand"
                            },
                            gap: 3,
                            children: new Children
                            {
                                H6.Create(className: "flex-grow-1", text: "Location"),
                                H6.Create(className: "waystone-distance-column", text: "Distance (Hexes)"),
                                H6.Create(className: "waystone-cost-column", text: "Cost"),
                                Div.Create(className: "waystone-ghost-column")
                            }),
                        VScrollView.Create(className: "flex-grow-1", gap: 2, children: children)
                    });
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
        }

        [RishValueType]
        public struct EntriesProps
        {
            public bool loading;
            public ulong entityId;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }
    }
}