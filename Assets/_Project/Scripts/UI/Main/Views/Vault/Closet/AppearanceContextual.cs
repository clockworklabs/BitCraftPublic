using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class AppearanceContextual : RishElement<AppearanceContextualProps, AppearanceContextualState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetupEntries();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => SimpleContextual.Create(
                content: Props.content,
                entries: State.entries);

            private void SetupEntries()
            {
                using (ManagedContext.New())
                {
                    var entries = new RishList<ContextualEntry>();

                    if (LocalPlayerAction.CanEquipCollectible(Props.index, Props.isActivated))
                    {
                        entries.Add(new ContextualEntry { label = "Activate", action = ToggleCollectible });
                    }
                    else if (LocalPlayerAction.CanUnequipCollectible(Props.index, Props.isActivated))
                    {
                        entries.Add(new ContextualEntry { label = "Deactivate", action = ToggleCollectible });
                    }

                    entries.Add(new ContextualEntry
                    {
                        label = "Convert to deed",
                        disabled = Props.locked || (Props.isActivated && Props.quantity <= 1),
                        tooltip = Props.locked
                            ? "This collectible can't be converted"
                            : Props.isActivated && Props.quantity <= 1
                                ? "Can't convert a collectible that is equipped"
                                : "Convert to an item deed in your inventory",
                        action = ConvertIntoDeed
                    });

                    SetEntries(entries);
                }
            }

            private void ToggleCollectible() => LocalPlayerAction.ToggleCollectible(Props.index);

            private void ConvertIntoDeed() => LocalPlayerAction.ConvertCollectibleIntoDeed(Props.index);
        }

        [RishValueType]
        public struct AppearanceContextualProps
        {
            public Element content;
            public int index;
            public int quantity;
            public bool isActivated;
            public bool locked;
        }

        [RishValueType]
        public struct AppearanceContextualState
        {
            public RishList<ContextualEntry> entries;
        }
    }
}