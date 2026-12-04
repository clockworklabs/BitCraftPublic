using BitCraft.Global;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class ShardsWalletScreen : RishElement<NoProps, ShardsWalletScreenState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.PlayerShardState.OnUpdate += OnPlayerShardUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.PlayerShardState.OnUpdate += OnPlayerShardUpdate;
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "pt-3"
                },
                gap: 2,
                children: new Children
                {
                    ComplexContainer.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "justify-content-center",
                            "align-items-center"
                        },
                        borderDetails: RTLDetails.Complex(),
                        content: VStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "p-5",
                                "justify-content-center",
                                "align-items-center"
                            },
                            gap: 3,
                            children: new Children
                            {
                                Image.Create(
                                    className: new ClassName
                                    {
                                        "themed",
                                        "tint-sand--5",
                                        "position-absolute",
                                        "shard-wallet-pattern"
                                    },
                                    spriteAddress: "UI/vault-shards-wallet-background"),
                                Image.Create(className: "shard-wallet-shard", spriteAddress: "UI/hexite-shard"),
                                H1.Create(text: $"{State.shards:n0}"),
                                H5.Create(text: "Your Hexite Shards")
                            })),
                    SmallButton.Create(
                        type: SmallButton.Type.Primary,
                        label: "Purchase Shards",
                        action: Sappy.Purchase)
                });

            [SapTarget]
            private static void Purchase()
            {
                using (ManagedContext.New())
                {
                    FullScreenContext.Show(HexiteExchange.Create(initialTab: HexiteExchange.Tab.HexiteShards));
                }
            }

            private void OnPlayerShardUpdate(EventContext ctx, PlayerShardState oldValue, PlayerShardState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetShards(newValue.Shards);
            }
        }

        [RishValueType]
        public struct ShardsWalletScreenState
        {
            public uint shards;

            [Default]
            private static ShardsWalletScreenState Default => new() { shards = PlayerShardState.Get(Player.LocalEntityId)?.Shards ?? 0 };
        }
    }
}