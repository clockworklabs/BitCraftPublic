using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class InventoryConvertItemInsetOverlay : RishElement<InventoryConvertItemInsetOverlayProps, InventoryConvertItemInsetOverlayState>, IMountingListener, IPropsListener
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

            SetCount(State.step);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var recipe = ItemConversionRecipeDesc.Get(State.recipeId);
            var outputStack = recipe.OutputItem;

            var requestCount = State.count / State.step;
            var totalTimeCost = (float)recipe.TimeCost * requestCount;

            var maxRequestCount = GetMaxRequestCount(recipe);
            var range = new Vector2Int(State.step, State.step * maxRequestCount);

            // Item Entity
            var inputs = new Children();
            foreach (var inputItem in recipe.InputItems)
            {
                inputs.Add(inputItem.ItemType switch
                {
                    ItemType.Item => ItemInstance.Create(id: inputItem.ItemId, quantity: requestCount * inputItem.Quantity),
                    ItemType.Cargo => CargoInstance.Create(id: inputItem.ItemId, quantity: requestCount * inputItem.Quantity),
                });
            }

            var showCount = range.x < range.y && outputStack.ItemType == ItemType.Item && recipe.InputItems.All(i => i.ItemType != ItemType.Cargo);

            return VStack.Create(
                className: "convert-overlay",
                gap: 3,
                children: new Children
                {
                    H4.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure",
                            "align-self-center",
                            "text-center"
                        },
                        text: string.IsNullOrWhiteSpace(recipe.StringContext)
                            ? "Convert"
                            : recipe.StringContext),
                    RTL.Create(size: RTL.Size.S400, details: 4),
                    HStack.Create(
                        key: 1,
                        className: new ClassName {
                            "justify-self-center",
                            "align-items-center",
                            "justify-content-center"
                        },
                        gap: 1,
                        children: new Children {
                            VStack.Create(className: "align-items-center", gap: 1, children: inputs),
                            Icon.Create(size: 3, symbol: BasicIcons.ArrowRight),
                            outputStack.ItemType == ItemType.Item
                                ? ItemInstance.Create(listColsCount: 3, id: outputStack.ItemId, quantity: requestCount * outputStack.Quantity)
                                : CargoInstance.Create(id: outputStack.ItemId, quantity: requestCount * outputStack.Quantity)
                        }),
                    showCount
                        ? NumericInput.Create(
                            value: State.count,
                            range: range,
                            step: State.step,
                            showSlider: true,
                            showMax: true,
                            onChange: SappyState.SetCount)
                        : Element.Null,
                    BadgeLabel.Create(
                        badge: BasicIcons.Timer,
                        label: TimeFormat.Short(totalTimeCost, true, false, 2),
                        bold: true),
                    HStack.Create(
                        key: 2,
                        gap: 1,
                        children: new Children
                        {
                            SmallButton.Create(
                                key: 1,
                                className: "flex-basis-50",
                                action: Sappy.Confirm,
                                label: "Confirm",
                                disabled: State.count <= 0 || maxRequestCount <= 0 || State.count > range.y),
                            SmallButton.Create(
                                key: 2,
                                className: "flex-basis-50",
                                action: SappyProps.CloseAction,
                                label: "Cancel",
                                type: SmallButton.Type.Secondary)
                        })
                });
        }

        [SapTarget]
        private void Confirm()
        {
            var recipeId = (uint)State.recipeId;

            var requestCount = (uint)(State.count / State.step);

            LocalPlayerAction.ConvertItems(recipeId, (uint)ItemConversionRecipeDesc.GetLocationContext(Player.Local.LargeHexTileCoordinates), requestCount);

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
            if (contents == null)
            {
                CloseAction();
                return;
            }

            var itemId = contents.ItemId;
            if (itemId <= 0 || contents.Quantity <= 0)
            {
                CloseAction();
                return;
            }

            SetPocketItemId(itemId);
            SetCargo(contents.ItemType == ItemType.Cargo);
            SetPocketQuantity(contents.Quantity);

            SetupRecipe();
        }

        private void SetupRecipe()
        {
            var itemId = State.pocketItemId;
            var recipe = ItemConversionRecipeDesc.GetRecipes((uint)itemId, State.cargo)?.FirstOrDefault();
            if (recipe == null)
            {
                return;
            }
            var recipeId = recipe.Id;
            if (recipeId <= 0)
            {
                CloseAction();
                return;
            }

            var itemType = State.cargo ? ItemType.Cargo : ItemType.Item;
            var step = recipe.InputItems.FirstOrDefault(s => s.ItemId == itemId && s.ItemType == itemType)?.Quantity ?? 0;
            if (step <= 0 || State.pocketQuantity < step)
            {
                CloseAction();
                return;
            }

            SetRecipeId(recipeId);
            SetStep(step);

            var maxRequestCount = GetMaxRequestCount(recipe);
            if (maxRequestCount <= 0)
            {
                CloseAction();
                return;
            }

            var maxCount = step * maxRequestCount;
            if (State.count <= 0)
            {
                SetCount(step);
            }
            else if (State.count > maxCount)
            {
                SetCount(maxCount);
            }
        }

        private int GetMaxRequestCount(ItemConversionRecipeDesc recipe)
        {
            var inventory = Player.Local?.Inventory;
            if (inventory == null || recipe?.InputItems == null || recipe.InputItems.Count == 0)
            {
                return 0;
            }

            var maxRequestCount = int.MaxValue;
            foreach (var inputItem in recipe.InputItems)
            {
                if (inputItem == null || inputItem.Quantity <= 0)
                {
                    return 0;
                }

                var requiredQuantity = recipe.InputItems
                    .Where(item => item != null && item.ItemType == inputItem.ItemType && item.ItemId == inputItem.ItemId)
                    .Sum(item => item.Quantity);

                if (requiredQuantity <= 0)
                {
                    return 0;
                }

                var availableQuantity = inventory.QuantityOf(inputItem.ItemType, inputItem.ItemId);
                maxRequestCount = Math.Min(maxRequestCount, availableQuantity / requiredQuantity);
            }

            return maxRequestCount == int.MaxValue ? 0 : maxRequestCount;
        }

        private void SetCount(float v) => SetCount(Mathf.RoundToInt(v));
    }

    [RishValueType]
    public struct InventoryConvertItemInsetOverlayProps
    {
        public UIPocketKey pocket;

        [IgnoreComparison]
        public Action closeAction;
    }

    [RishValueType]
    public struct InventoryConvertItemInsetOverlayState
    {
        public int pocketItemId;
        public int pocketQuantity;
        public bool cargo;

        public int recipeId;
        public int step;

        public int count;
    }
}