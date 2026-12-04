using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class InventorySplitStackInsetOverlay : RishElement<InventorySplitStackInsetOverlayProps, InventorySplitStackInsetOverlayState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;

            CloseAction();
        }

        void IPropsListener.PropsDidChange()
        {
            var inventory = InventoryState.Get(Props.pocket.inventoryEntityId);

            SetupPocket(inventory.Pockets[Props.pocket.index]);

            SetCount(State.pocketQuantity / 2);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var range = new Vector2Int(1, State.pocketQuantity - 1);

            return VStack.Create(
                gap: 3,
                children: new Children
                {
                    H4.Create(className: new ClassName { "themed", "text-azure", "align-self-center" },
                        text: "Split Stacks"),
                    RTL.Create(size: RTL.Size.S400, details: 4),
                    Div.Create(
                        className: "align-items-center",
                        children: State.pocketItemType == ItemType.Cargo
                            ? CargoInstance.Create(id: State.pocketItemId, quantity: State.pocketQuantity)
                            : ItemInstance.Create(id: State.pocketItemId, quantity: State.pocketQuantity)),
                    NumericInput.Create(
                        context: UIContext.Modal,
                        value: State.count,
                        range: range,
                        autoFocus: true,
                        step: 1,
                        showSlider: true,
                        showMax: true,
                        onChange: SappyState.SetCount),

                    // Buttons
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Split",
                                action: Sappy.ConfirmSplit,
                                disabled: State.count < range.x || State.count > range.y),
                            SmallButton.Create(type: SmallButton.Type.Secondary, label: "Cancel", action: SappyProps.CloseAction),
                        })
                });
        }

        [SapTarget]
        private void ConfirmSplit()
        {
            var pocket = Props.pocket;

            var inventory = InventoryState.Get(pocket.inventoryEntityId);
            var pocketContent = inventory.GetPocketContents(pocket.index);

            RequestManager.Shared.PlayerInventorySplitStacks(pocket, pocketContent, State.count);

            CloseAction();
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.EntityId == Props.pocket.inventoryEntityId)
            {
                SetupPocket(newValue.Pockets[Props.pocket.index]);
            }
        }

        private void SetupPocket(BitCraft.Spacetime.Pocket pocket)
        {
            if (pocket == null)
            {
                CloseAction();
                return;
            }

            if (pocket.Locked)
            {
                CloseAction();
                return;
            }

            var contents = pocket.Contents;
            if (contents.ItemId <= 0 || contents.Quantity <= 1)
            {
                CloseAction();
                return;
            }

            SetPocketItemId(contents.ItemId);
            SetPocketQuantity(contents.Quantity);
            SetPocketItemType(contents.ItemType);
        }

        private void SetCount(float v) => SetCount(Mathf.RoundToInt(v));
    }

    [RishValueType]
    public struct InventorySplitStackInsetOverlayProps
    {
        public UIPocketKey pocket;

        [IgnoreComparison]
        public Action closeAction;
    }

    [RishValueType]
    public struct InventorySplitStackInsetOverlayState
    {
        public int pocketItemId;
        public int pocketQuantity;

        public int count;
        public ItemType pocketItemType;
    }
}