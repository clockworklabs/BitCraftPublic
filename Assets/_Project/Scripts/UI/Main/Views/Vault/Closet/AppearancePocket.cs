using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class AppearancePocket : RishElement<AppearancePocketProps>
        {
            protected override Element Render() => AppearanceContextual.Create(
                content: CollectibleInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    isActivated: Props.isActivated,
                    selectable: true,
                    buttonType: ButtonType.VaultCollectible,
                    tooltipAnchor: TooltipAnchor.Top,
                    action: OnCollectibleInstanceClicked),
                index: Props.index,
                quantity: Props.quantity,
                isActivated: Props.isActivated,
                locked: Props.locked);

            private void OnCollectibleInstanceClicked() => LocalPlayerAction.ToggleCollectible(Props.index);
        }

        [RishValueType]
        public struct AppearancePocketProps
        {
            public int index;
            public int id;
            public int quantity;
            public bool isActivated;
            public bool locked;
        }
    }
}