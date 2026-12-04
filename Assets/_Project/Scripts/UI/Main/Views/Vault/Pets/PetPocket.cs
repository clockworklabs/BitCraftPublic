using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class PetPocket : RishElement<PetPocketProps, PetPocketState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => SimpleContextual.Create(
                content: CollectibleInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    badges: Props.isActivated ? EntityBadges.Favorited : EntityBadges.None,
                    selectable: true,
                    buttonType: ButtonType.VaultCollectible,
                    tooltipAnchor: TooltipAnchor.Top,
                    action: OnCollectibleInstanceClicked),
                entries: State.contextualEntries);

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var contextualEntries = new RishList<ContextualEntry>();

                    if (Props.isActivated)
                    {
                        contextualEntries.Add(new ContextualEntry
                        {
                            label = "Store",
                            action = () => LocalPlayerAction.ToggleCollectible(Props.index)
                        });
                    }
                    else
                    {
                        contextualEntries.Add(new ContextualEntry
                        {
                            label = "Deploy",
                            action = () => LocalPlayerAction.ToggleCollectible(Props.index)
                        });
                    }

                    contextualEntries.Add(new ContextualEntry
                    {
                        label = "Convert to deed",
                        disabled = Props.locked || (Props.isActivated && Props.quantity <= 1),
                        tooltip = Props.locked
                            ? "This pet can't be converted"
                            : Props.isActivated && Props.quantity <= 1
                                ? "Can't convert a pet that is deployed"
                                : "Convert to an item deed in your inventory",
                        action = () => LocalPlayerAction.ConvertCollectibleIntoDeed(Props.index)
                    });

                    SetContextualEntries(contextualEntries);
                }
            }

            private void OnCollectibleInstanceClicked() => LocalPlayerAction.ToggleCollectible(Props.index);
        }

        [RishValueType]
        public struct PetPocketProps
        {
            public int index;
            public int id;
            public int quantity;
            public bool isActivated;
            public bool locked;
        }

        [RishValueType]
        public struct PetPocketState
        {
            public RishList<ContextualEntry> contextualEntries;
            public bool isDefaultPet;
        }
    }
}