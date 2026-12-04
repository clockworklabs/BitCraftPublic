using RishUI;

namespace BitCraft.UI.Randy
{
    // TODO: We should revisit and delete after UI migration is done.
    public partial class PocketContextual : RishElement<PocketContextualProps>
    {
        protected override Element Render()
        {
            var entries = new Children();
            for (int i = 0, n = PocketActions.GetActionsCount(Props.pocketKey); i < n; i++)
            {
                entries.Add(Entry.Create(
                    key: (ulong)i,
                    index: i,
                    pocket: Props.pocketKey));
            }

            if (!entries.IsValid || entries.Count <= 0)
            {
                return Props.content;
            }

            return Contextual.Create(content: Props.content, entries: entries);
        }
    }

    [RishValueType]
    public struct PocketContextualProps
    {
        public Element content;
        public UIPocketKey pocketKey;
    }
}