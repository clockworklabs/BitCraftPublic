using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuildingClaimTab : RishElement
    {
        protected override Element Render()
        {
            return HScrollView.Create(
                className: "building-entries",
                gap: 1,
                children: new Children
                {
                    SimpleTooltip.Create(
                        content: AbstractFrame.Create(
                            size: AbstractFrame.Size.Medium,
                            rarity: Rarity.Basic(),
                            icon: Icon.Create(
                                size: 6,
                                symbol: SimplifiedIcons.ClaimTileRemove),
                            selectable: true,
                            buttonType: ButtonType.RemoveClaimTile,
                            action: Remove),
                        text: "Remove Claim Tile",
                        showTip: true,
                        anchor: TooltipAnchor.Bottom),
                    SimpleTooltip.Create(
                        content: AbstractFrame.Create(
                            size: AbstractFrame.Size.Medium,
                            rarity: Rarity.Basic(),
                            icon: Icon.Create(
                                size: 6,
                                symbol: SimplifiedIcons.ClaimTileAdd),
                            selectable: true,
                            buttonType: ButtonType.AddClaimTile,
                            action: Add),
                        text: "Add Claim Tile",
                        showTip: true,
                        anchor: TooltipAnchor.Bottom)
                });
        }

        private static void Remove()
        {
            var claimState = ClaimState.GetClaimDescOnTile(Player.Local.SmallHexTileCoordinates);
            if (claimState == null)
            {
                return;
            }

            PlayerActionController.Shared.StartExpandingClaim(-1, claimState.EntityId);
        }

        private static void Add()
        {
            var claimState = ClaimState.GetClaimDescOnTile(Player.Local.SmallHexTileCoordinates);
            if (claimState == null)
            {
                return;
            }

            PlayerActionController.Shared.StartExpandingClaim(0, claimState.EntityId);
        }
    }
}