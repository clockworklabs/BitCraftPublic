using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications
    {
        public partial class HexiteShardsLoot : RishElement<HexiteShardsLootProps>
        {
            protected override Element Render() => SimpleContainer.Create(
                context: UIContext.HUD,
                content: HStack.Create(
                    className: new ClassName
                    {
                        "px-2",
                        "align-items-center",
                        "themed",
                        "text-azure"
                    },
                    gap: 2,
                    children: new Children
                    {
                        Image.Create(
                            className: "item-loot-sprite",
                            scaleMode: ScaleMode.ScaleToFit,
                            spriteAddress: "UI/hexite-shard"),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                H6.Create(text: "Hexite Shards"),
                                P.Create(text: $"{Props.totalQuantity}")
                            }),
                        Image.Create(
                            className: new ClassName
                            {
                                "item-loot-arrow",
                                "tint-wine--1"
                            },
                            spriteAddress: "UI/item-loot-arrow"),
                        H5.Create(text: $"{Props.delta}")
                    }));
        }

        [RishValueType]
        public struct HexiteShardsLootProps
        {
            public int totalQuantity;
            public int delta;
        }
    }
}