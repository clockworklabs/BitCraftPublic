using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SuppliesPurchaseOverlay : RishElement<SuppliesPurchaseOverlayProps, SuppliesPurchaseOverlayState>, IPropsListener
    {
        public void PropsDidChange()
        {
            Setup();
        }

        public void PropsWillChange() { }

        protected override Element Render()
        {
            return VStack.Create(
                className: "shop-trade-view",
                gap: 3,
                children: new Children
                {
                    H4.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure",
                            "text-center"
                        },
                        text: "Donate"),
                    RTL.Create(size: RTL.Size.S600, details: RTLDetails.Simple()),
                    CreateWarning(),
                    CreateSummaryElement(),
                    CreateButtons(),
                });
        }

        void Setup()
        {
            var cargoSupplies = SpacetimeService.conn.Db.BuildingRepairsDesc.CargoId.Find(Props.cargoId)?.RepairValue ?? 0;
            var paidSupplies = Mathf.Min(cargoSupplies, Props.suppliesThreshold - Props.supplies);
            var cargoQuantity = InventoryState.Get(Props.fromPocket.inventoryEntityId)?.GetPocketContents(Props.fromPocket.index)?.Quantity ?? 0;
            SetCargoSupplies(cargoSupplies);
            SetPaidSupplies(paidSupplies);
            SetCargoQuantity(cargoQuantity);
            SetPaidAmount(Mathf.CeilToInt(paidSupplies * Props.suppliesPurchasePrice));
        }

        [RequiresManagedContext]
        private Element CreateWarning()
        {
            var warning = "";

            if (Props.treasury < State.paidAmount)
            {
                warning = "Be warned that the claim treasury cannot cover the amount required.";
            }
            else if (State.paidSupplies < State.cargoSupplies)
            {
                warning = $"Be warned that the claim will only pay for {{0}} worth of supplies as the donated amount exceeds the claim threshold.|~{State.paidSupplies}";
            }
            else
            {
                return Element.Null;
            }

            return P.Create(text: warning);
        }

        [RequiresManagedContext]
        private Element CreateSummaryElement()
        {
            var children = new Children();
            var offeredAmount = Mathf.Min(State.paidAmount, Props.treasury);

            var requiredCargoStack = new ItemStack { ItemId = Props.cargoId, ItemType = ItemType.Cargo, Quantity = State.cargoQuantity };
            children.Add(ShopModalCommon.CreateItemElement(requiredCargoStack));

            if (offeredAmount > 0)
            {
                children.Add(Icon.Create(
                    size: 3,
                    symbol: BasicIcons.ArrowRight));

                var offeredItemStack = new ItemStack { ItemId = 1, ItemType = ItemType.Item, Quantity = offeredAmount };
                children.Add(ShopModalCommon.CreateItemElement(offeredItemStack));
            }

            return HStack.Create(
                gap: 1,
                className: new ClassName()
                {
                    "w-100",
                    "justify-content-center",
                    "align-items-center",
                    "themed",
                    "tint-azure"
                },
                children: children);
        }

        [RequiresManagedContext]
        private Element CreateButtons()
        {
            return VStack.Create(
                gap: 2,
                className: "w-100",
                children: new Children
                {
                    SmallButton.Create(
                        className: "w-100",
                        label: "Donate",
                        action: ConfirmDonation),

                    SmallButton.Create(
                        className: "w-100",
                        label: "Cancel",
                        action: ()=>Props.returnAction.Invoke()),
                });
        }

        private void ConfirmDonation()
        {
            LocalPlayerAction.DonateSupplies(
                Props.buildingEntityId,
                Props.fromPocket,
                Mathf.Min(State.cargoSupplies, Props.suppliesThreshold - Props.supplies),
                Props.suppliesPurchasePrice
            );
            Props.returnAction.Invoke();
        }

    }

    [RishValueType]
    public struct SuppliesPurchaseOverlayProps
    {
        public ulong buildingEntityId;
        public UIPocketKey fromPocket;
        public int cargoId;
        public int supplies;
        public int suppliesThreshold;
        public int treasury;
        public float suppliesPurchasePrice;

        [IgnoreComparison]
        public System.Action returnAction;
    }

    [RishValueType]
    public struct SuppliesPurchaseOverlayState
    {
        public int cargoQuantity;
        public int cargoSupplies;
        public int paidSupplies;
        public int paidAmount;
    }

}