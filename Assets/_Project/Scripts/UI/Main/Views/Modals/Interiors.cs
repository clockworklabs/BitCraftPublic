using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Modals
    {
        public partial class Interiors : RishElement<NoProps, InteriorsState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UIState.OnInteriorsStateChanged += SetupInteriors;

                SpacetimeService.conn.Db.LocationState.OnDelete += DirtyEntityId;
                SpacetimeService.conn.Db.MobileEntityState.OnDelete += DirtyEntityId;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UIState.OnInteriorsStateChanged -= SetupInteriors;

                SpacetimeService.conn.Db.LocationState.OnDelete -= DirtyEntityId;
                SpacetimeService.conn.Db.MobileEntityState.OnDelete -= DirtyEntityId;
            }

            protected override Element Render() => Div.Create(className: "absolute-fill", children: State.children);

            private void DirtyEntityId(EventContext _, LocationState val) => UIState.CloseInterior(val.EntityId);
            private void DirtyEntityId(EventContext _, MobileEntityState val) => UIState.CloseInterior(val.EntityId);

            private void SetupInteriors()
            {
                using (ManagedContext.New())
                {
                    var interiors = new Children();
                    for (int i = 0, n = UIState.InteriorsCount; i < n; i++)
                    {
                        var entityId = UIState.GetInterior(i);
                        interiors.Add(Interior.Create(key: entityId, entityId: entityId));
                    }

                    SetChildren(interiors);
                }
            }
        }

        [RishValueType]
        public struct InteriorsState
        {
            public Children children;
        }
    }
}