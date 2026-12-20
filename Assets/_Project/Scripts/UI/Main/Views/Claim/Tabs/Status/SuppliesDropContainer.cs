using BitCraft.Spacetime;
using RishUI;
using System;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ClaimStatusTab
    {
        public partial class SuppliesDropContainer : RishElement<SuppliesDropContainerProps>, IPropsListener
        {
            public void PropsDidChange()
            {
                // This is needed otherwise Props.suppliesPurchasePrice doesn't get updated
            }
            public void PropsWillChange() { }

            protected override Element Render()
            {
                var nextTick = ServerTime.NextTickFromMilliseconds(ParametersDesc.Values.BuildingDecayTickMillis) / 1000;

                return ComplexDropContainer.Create(
                    title: "Supplies",
                    spriteAddress: Props.buildingEntityId != 0 ? "GeneratedIcons/Cargo/Supplies/SupplyPack" : string.Empty,
                    containerClassName: "claim-drop-container",
                    imageClassName: "claim-drop-container-image",
                    dividerSpriteAddress: "UI/claim-supplies-divider",
                    value: (int)Props.suppliesCount,
                    maxValue: Props.suppliesMax,
                    decay: Props.maintenance,
                    decayTickInSeconds: ParametersDesc.Values.BuildingDecayTickMillis * 0.001f,
                    startTime: ServerTime.CurrentTime,
                    nextTickInSeconds: nextTick,
                    remainingInfoText: "remaining before supplies run out",
                    takeOwnershipText: $"Co-owners can take over claim ownership if less than {{0}} of supplies remain|~{TimeFormat.Long(ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime)}",
                    disabled: Props.buildingEntityId == 0,
                    dropInstructions: Props.buildingEntityId != 0
                        ? "Drag and drop <b>Supplies</b> cargo here to charge your claim and prevent structure decay."
                        : $"<style=highlight>Interact with the Claim Totem</style> to be able to drag and drop <style=highlight><style=inline-icon>{{0}}</style>Supplies</style> cargo.|~{BasicIcons.Supplies}",
                    canDrop: CanDropToSupplies,
                    onDrop: OnDropToSupplies);
            }

            private bool CanDropToSupplies(UIPocketKey itemPocketKey)
            {
                //not near claim (i.e. opened from hotkey)
                if (Props.buildingEntityId == 0) return false;

                //verify dropped item is cargo and does repair buildings
                if (!itemPocketKey.IsCargo ||
                    !BuildingRepairsDesc.TryGet(itemPocketKey.GetContentsItemId(), out var buildingRepairsDesc)) return false;

                //check if claim isn't fully supplied
                var claim = ClaimState.Get(Props.claimEntityId);
                return claim.LocalState.Supplies < claim.MaxSupplies;
            }

            private void OnDropToSupplies(UIPocketKey itemPocketKey)
            {
                var claim = ClaimState.Get(Props.claimEntityId);
                if (Props.suppliesCount < Props.suppliesPurchaseThreshold)
                {
                    OfferPurchase(itemPocketKey);
                }
                else
                {
                    LocalPlayerAction.ResupplyClaim(claim.OwnerBuildingEntityId, itemPocketKey.inventoryEntityId, itemPocketKey.index);
                }
            }

            private void OfferPurchase(UIPocketKey itemPocketKey)
            {
                using (ManagedContext.New())
                {
                    OnOverlay(SuppliesPurchaseOverlay.Create(
                        buildingEntityId: Props.buildingEntityId,
                        fromPocket: itemPocketKey,
                        cargoId: itemPocketKey.GetContentsItemId(),
                        supplies: (int)Props.suppliesCount,
                        suppliesThreshold: Props.suppliesPurchaseThreshold,
                        treasury: (int)Props.treasury,
                        suppliesPurchasePrice: Props.suppliesPurchasePrice,
                        returnAction: Cancel
                    ));
                }
            }

            private void Cancel() => OnOverlay(Element.Null);
        }

        [RishValueType]
        public struct SuppliesDropContainerProps
        {
            public ulong claimEntityId;
            public ulong buildingEntityId;

            public uint treasury;
            public float suppliesCount;
            public int suppliesMax;
            public int suppliesPurchaseThreshold;
            public float suppliesPurchasePrice;
            public int maintenance;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }
    }
}