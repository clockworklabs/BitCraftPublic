using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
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
                            H5.Create(className: "text-center", text: "Searching for trade orders...")
                        });
                }

                var entries = SharedState.GetAllClaims();
                if (entries.Count <= 0)
                {
                    return Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "mt-3"
                        },
                        children: H5.Create(className: "text-center", text: "No nearby trade orders found"));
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
                for (int i = 0, n = entries.Count; i < n; i++)
                {
                    var entry = entries[i];
                    if (!entry.Visible) continue;

                    var entityId = entry.EntityId;
                    children.Add(ClaimEntry.Create(key: entityId, entityId: entityId));
                }

                return StickyContainer.Create(
                    className: "flex-grow-1",
                    children: VScrollView.Create(
                        key: (ulong)UnityEngine.Time.frameCount,
                        className: "flex-grow-1",
                        gap: 2,
                        children: children));
            }
        }

        [RishValueType]
        public struct EntriesProps
        {
            public bool loading;
        }
    }
}