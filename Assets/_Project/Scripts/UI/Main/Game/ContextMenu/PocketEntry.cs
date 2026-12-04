using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PocketContextual
    {
        private partial class Entry : RishElement<EntryProps>, IPropsListener
        {
            private IContextualAction ContextualAction { get; set; }

            void IPropsListener.PropsDidChange()
            {
                ContextualAction = PocketActions.GetAction(Props.pocket, Props.index);
                if (ContextualAction != null)
                {
                    ContextualAction.OnUpdate +=  Dirty;
                }
            }
            void IPropsListener.PropsWillChange()
            {
                if (ContextualAction != null)
                {
                    ContextualAction.OnUpdate -= Dirty;
                }
            }

            protected override Element Render()
            {
                if (!ContextualAction.IsValid())
                {
                    return Element.Null;
                }

                return Contextual.Entry.Create(
                    entry: new ContextualEntry
                    {
                        label = ContextualAction.GetTitle(),
                        disabled = !ContextualAction.IsActive(),
                        tooltip = ContextualAction.GetTooltip()
                    },
                    action: OnAction);
            }

            private void OnAction(int _) => ContextualAction.Action();
        }

        [RishValueType]
        public struct EntryProps
        {
            public int index;
            public UIPocketKey pocket;
        }
    }
}