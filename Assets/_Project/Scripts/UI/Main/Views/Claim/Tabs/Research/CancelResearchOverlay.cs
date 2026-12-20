using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CancelResearchOverlay : RishElement<CancelResearchOverlayProps>
    {
        protected override Element Render()
        {
            if (!ClaimTechDesc.TryGet(Props.techId, out var techDesc)) return Element.Null;

            var inputChildren = new Children();
            foreach (var itemStack in techDesc.Input)
            {
                inputChildren.Add(itemStack.ItemType switch
                {
                    ItemType.Item => ItemInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity),
                    ItemType.Cargo => CargoInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity),
                });
            }

            return VStack.Create(
                gap: 3,
                className: new ClassName
                {
                    "claim-overlay",
                    "align-items-center",
                    "text-center"
                },
                children: new Children
                {
                    H4.Create(text: "Stop Research"),
                    H6.Create(className: "text-red", text: "If you stop this research, you will lose the progress and the supplies consumed."),
                    VStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: Icon.Create(size: 5, symbol: ClaimModalCommon.GetResearchTileIcon(techDesc))),
                    P.Create(text: techDesc.Description),
                    HStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            "text-middle-center",
                        },
                        gap: 2,
                        children: new Children
                        {
                            BadgeLabel.Create(
                                badge: BasicIcons.Supplies,
                                label: $"{{0}} supplies|~{techDesc.SuppliesCost}",
                                bold: true),
                            BadgeLabel.Create(
                                badge: BasicIcons.Timer,
                                label: $"{TimeFormat.Short(techDesc.ResearchTime)}",
                                bold: true)
                        }),
                    inputChildren.Count > 0
                        ? HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "text-middle-center",
                            },
                            gap: 2,
                            children: inputChildren)
                        : Element.Null,
                    HStack.Create(
                        className: "w-100",
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Primary,
                                label: "Stop",
                                irreversible: true,
                                action: Confirm),
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: CloseOverlay)
                        })
                });
        }

        private void Confirm()
        {
            RequestManager.Shared.ClaimTechCancel(Props.techId, Props.claimEntityId);

            CloseOverlay();
        }
        private void CloseOverlay() => Props.closeOverlayAction?.Invoke();
    }

    [RishValueType]
    public struct CancelResearchOverlayProps
    {
        public ulong claimEntityId;
        public int techId;

        [IgnoreComparison]
        public Action closeOverlayAction;
    }

}