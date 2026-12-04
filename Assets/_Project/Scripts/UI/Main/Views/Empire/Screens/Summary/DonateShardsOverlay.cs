using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class DonateShardsOverlay : RishElement<DonateShardsOverlayProps, DonateShardsOverlayState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.PlayerShardState.OnUpdate += PlayerShardState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.PlayerShardState.OnUpdate -= PlayerShardState_OnUpdate;
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-modal-overlays",
                    "text-center",
                    "themed",
                    "text-azure"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Donate Shards"),
                    RTL.Create(
                        size: RTL.Size.S400,
                        details: RTLDetails.Simple()),
                    SimpleContainer.Create(
                        className: "p-3",
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "text-left"
                            },
                            gap: 2,
                            children: new Children
                            {
                                Image.Create(
                                    className: "empire-shard-md",
                                    spriteAddress: "UI/hexite-shard"),
                                VStack.Create(
                                    className: "flex-grow-1",
                                    gap: 2,
                                    children: new Children
                                    {
                                        P.Create(text: "Hexite Shards"),
                                        H6.Create(text: State.inventoryShardCount.ToString())
                                    })
                            })),
                    NumericInput.Create(
                        value: State.shardCount,
                        range: new Vector2Int(0, State.inventoryShardCount),
                        step: 1,
                        showSlider: true,
                        showMax: true,
                        onChange: v => SetShardCount(Mathf.Clamp(v, 0, State.inventoryShardCount))),
                    // HStack.Create(
                    //     className: "align-items-center",
                    //     gap: 3,
                    //     children: new Children
                    //     {
                    //         P.Create(text: "Donate as a gift"),
                    //         FlexibleRTL.Create(className: "flex-grow-1"),
                    //         Toggle.Create(
                    //             on: State.isGift,
                    //             action: SetIsGift)
                    //     }),
                    // TextInput.Create(
                    //     value: State.onBehalfUsername,
                    //     displayValue: "Player name",
                    //     displayValueIsPlaceholder: true,
                    //     disabled: !State.isGift,
                    //     alignment: TextAnchor.MiddleCenter,
                    //     onChange: SetOnBehalfUsername),
                    // P.Create(text: $"({State.shardsUntilNobility} shards to gain Nobility)"),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Donate",
                                disabled: State.shardCount == 0 || (State.isGift && State.onBehalfUsername.IsEmpty),
                                action: Sappy.OnDonateButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Buy More Shards",
                                action: Sappy.OnBuyMoreShardsButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Sappy.OnCancelButtonClicked)
                        })
                });

            private void InitState()
            {
                if (!Global.EmpireState.TryGet(Props.empireEntityId, out var empireState) ||
                    !Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState) ||
                    !Global.PlayerShardState.TryGet(Player.LocalEntityId, out var vaultState))
                {
                    return;
                }

                SetInventoryShardCount((int)vaultState.Shards);
                SetShardsUntilNobility(Mathf.Max(0, empireState.NobilityThreshold - (int)empirePlayerDataState.DonatedShards - (int)empirePlayerDataState.DonatedEmpireCurrency));
            }

            private void PlayerShardState_OnUpdate(Global.EventContext dbEvent, Global.PlayerShardState oldValue, Global.PlayerShardState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    SetInventoryShardCount((int)newValue.Shards);
                }
            }

            [SapTarget]
            private void OnDonateButtonClicked()
            {
                if (State.isGift)
                {
                    RequestManager.Shared.EmpireDonateShards(State.shardCount, State.onBehalfUsername);
                }
                else
                {
                    RequestManager.Shared.EmpireDonateShards(State.shardCount, null);
                }

                Props.overlayChangedAction?.Invoke(Element.Null);
            }

            [SapTarget]
            private void OnBuyMoreShardsButtonClicked()
            {
                using (ManagedContext.New())
                {
                    FullScreenContext.Show(HexiteExchange.Create(initialTab: HexiteExchange.Tab.HexiteShards));
                }
            }

            [SapTarget]
            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct DonateShardsOverlayProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct DonateShardsOverlayState
        {
            public int inventoryShardCount;
            public int shardCount;
            public bool isGift;
            public RishString onBehalfUsername;
            public int shardsUntilNobility;
        }
    }
}