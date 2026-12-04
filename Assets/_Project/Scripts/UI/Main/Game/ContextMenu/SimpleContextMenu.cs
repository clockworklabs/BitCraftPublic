using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SimpleContextual
    {
        public partial class SimpleContextMenu : RishElement<SimpleContextMenuProps>
        {
            protected override Element Render()
            {
                var entries = new Children();
                for (int i = 0, n = Props.entries.Count; i < n; i++)
                {
                    var entry = Props.entries[i];
                    if (!entry.isValid)
                    {
                        continue;
                    }

                    entries.Add(Contextual.Entry.Create(
                        key: (ulong)entries.Count,
                        index: i,
                        entry: entry,
                        action: OnAction));
                }

                return Contextual.ContextMenu.Create(entries: entries);
            }

            private void OnAction(int index) => Props.entries[index].action?.Invoke();
        }

        [RishValueType]
        public struct SimpleContextMenuProps
        {
            public RishList<ContextualEntry> entries;
        }
    }
}