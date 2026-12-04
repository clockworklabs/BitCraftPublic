using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class HousingItemPocket : RishElement<HousingItemPocketProps, HousingItemPocketState>, IPropsListener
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
                    var contextualEntries = new RishList<ContextualEntry>()
                    {
                        new ContextualEntry
                        {
                            label = Props.isActivated ? "Store" : "Deploy",
                            action = () => RequestManager.Shared.ActivateCollectible(Props.index, !Props.isActivated),
                            priority = 2000,
                        },
                        new ContextualEntry
                        {
                            label = "Convert to deed",
                            disabled = Props.locked || (Props.isActivated && Props.quantity <= 1),
                            tooltip = Props.locked
                                ? "This can't be converted"
                                : Props.isActivated && Props.quantity <= 1
                                    ? "Can't convert a an housing item that is deployed"
                                    : "Convert to an item deed in your inventory",
                            action = () => LocalPlayerAction.ConvertCollectibleIntoDeed(Props.index)
                        }
                    };

                    SetContextualEntries(contextualEntries);
                }
            }

            private void OnCollectibleInstanceClicked() => RequestManager.Shared.ActivateCollectible(Props.index, !Props.isActivated);
        }

        [RishValueType]
        public struct HousingItemPocketProps
        {
            public int index;
            public int id;
            public int quantity;
            public bool isActivated;
            public bool locked;
        }

        [RishValueType]
        public struct HousingItemPocketState
        {
            public RishList<ContextualEntry> contextualEntries;
            public bool isDefaultHousingItem;
        }
    }
}