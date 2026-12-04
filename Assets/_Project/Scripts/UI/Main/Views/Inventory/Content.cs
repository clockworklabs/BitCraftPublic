using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener
        {
            private static ulong InventoryEntityId => Player.Local.Inventory.EntityId;

            private List<ulong> OtherInventoriesIds { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
                Setup(InventoryState.GetByOwner(Player.LocalEntityId));

                OpenOtherInventories();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;

                CloseOtherInventories();
            }

            protected override Element Render()
            {
                const string flourishAddress = "UI/inventory-cargo-flourish";
                var flourishClassName = new ClassName
                {
                    "flex-grow-1",
                    "themed",
                    "tint-wine--2"
                };

                var pockets = new Children();
                for (int i = 0, n = State.pocketsCount; i < n; i++)
                {
                    pockets.Add(InventoryItemPocket.Create(key: (ulong)i, index: i));
                }

                return Div.Create(
                    children: new Children
                    {
                        VStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "mx-n3",
                                        "align-items-center"
                                    },
                                    children: new Children
                                    {
                                        Image.Create(
                                            className: flourishClassName,
                                            spriteAddress: flourishAddress),
                                        InventoryCargoPocket.Create(),
                                        Image.Create(
                                            className: new ClassName
                                            {
                                                flourishClassName,
                                                "mirror-x"
                                            },
                                            spriteAddress: flourishAddress),
                                    }),
                                Grid.Create(gap: 1, children: pockets),
                                HStack.Create(
                                    gap: 1,
                                    children: new Children
                                    {
                                        SmallButton.Create(className: "flex-basis-50", action: Sort, label: "Sort"),
                                        SmallButton.Create(className: "flex-basis-50", label: "Transfer", action: Sappy.Transfer),
                                    }
                                ),
                                VStack.Create(
                                    gap: 1,
                                    children: new Children
                                    {
                                        Wallet.Create(onClickWithdrawButton: Withdraw, index: 0, itemId: ItemDesc.GetByName("Hex Coin").Id),
                                        Wallet.Create(onClickWithdrawButton: Withdraw, index: 1, itemId: ItemDesc.EmpireCurrencyId),
                                    })
                            }),
                        SmallButton.Create(
                            className: new ClassName
                            {
                                "inventory-settings-button",
                                "position-absolute",
                            },
                            type: SmallButton.Type.Secondary,
                            icon: BasicIcons.Cog,
                            action: OnSettingsButtonClicked),
                        State.showSettings ? Settings.Create() : Element.Null,
                    });
            }

            private void OnSettingsButtonClicked() => SetShowSettings(!State.showSettings);

            private void Sort()
            {
                SpacetimeService.conn.Reducers.InventorySort(InventoryEntityId);
            }

            [SapTarget]
            private void Transfer() => InventoryState.TransferAll(InventoryState.Get(Props.inventoryEntityId), UIState.GetFocusedInventories().FirstOrDefault(x => x != Props.inventoryEntityId));

            private void Withdraw(UIPocketKey pocketKey) => Props.onClickWithdrawButton?.Invoke(pocketKey);

            private void OnInventoryUpdated(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != Player.MainInventoryIndex) return;

                Setup(newValue);
            }

            private void Setup(InventoryState state) => SetPocketsCount(state?.CargoIndex ?? 0);

            private void OpenOtherInventories()
            {
                OtherInventoriesIds.Clear();

                if (!UserPrefs.AutoOpenStoragesInRange) return;

                var playerLocation = MobileEntityState.Get(Player.LocalEntityId).Location.ParentSmallTile;
                var radius = ParametersDesc.Values.DepositToDeployablesRange;

                foreach (var deployable in SpacetimeService.conn.Db.DeployableStateV2.Iter())
                {
                    if (deployable.OwnerId != Player.LocalEntityId) continue;
                    if (deployable.Description.Storage == 0 && deployable.Description.Stockpile == 0) continue;
                    var entityId = deployable.EntityId;
                    if (UIState.IsInteriorOpen(entityId) || InventoryState.GetByOwner(entityId) == null) continue;
                    SmallHexTile deployableLocation;
                    if (LocationState.TryGet(entityId, out var locationState))
                    {
                        deployableLocation = locationState.SmallHexTileCoordinates;
                    }
                    else if (MobileEntityState.TryGet(entityId, out var mobileEntityState))
                    {
                        deployableLocation = mobileEntityState.Location.ParentSmallTile;
                    }
                    else continue;

                    if (playerLocation.DistanceTo(deployableLocation) > radius) continue;

                    OtherInventoriesIds.Add(entityId);
                    UIState.OpenInterior(entityId);
                }
            }

            private void CloseOtherInventories()
            {
                foreach (var entityId in OtherInventoriesIds)
                {
                    UIState.CloseInterior(entityId);
                }

                OtherInventoriesIds.Clear();
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong inventoryEntityId;

            [IgnoreComparison]
            public Action<UIPocketKey> onClickWithdrawButton;
        }

        [RishValueType]
        public struct ContentState
        {
            public int pocketsCount;
            public bool showSettings;
        }
    }
}