using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications
    {
        public partial class ItemLoot : RishElement<ItemLootProps>
        {
            protected override Element Render()
            {
                if (!ItemDesc.TryGet(Props.itemId, out var itemDesc))
                {
                    return Element.Null;
                }

                var content = SimpleContainer.Create(
                    className: "pointer-detection",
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
                            Image.Create(className: "item-loot-sprite", scaleMode: ScaleMode.ScaleToFit, spriteAddress: itemDesc.GetSpriteAddress()),
                            TierBadge.Create(tier: itemDesc.Tier),
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H6.Create(text: itemDesc.Name),
                                    P.Create(text: $"{Props.totalQuantity}")
                                }),
                            Props.deployable
                                ? Icon.Create(
                                    size: 4,
                                    symbol: SimplifiedIcons.Cart)
                                : Element.Null,
                            Image.Create(className: new ClassName
                            {
                                "item-loot-arrow",
                                "tint-wine--1"
                            }, spriteAddress: "UI/item-loot-arrow"),
                            H5.Create(text: $"{Props.delta}")
                        }));

                return AbstractButton.Create(action: Sappy.OpenCompendium, normal: content);
            }

            [SapTarget]
            private void OpenCompendium()
            {
                if (!UIState.IsInspectEntityModifierDown) return;
                UIState.Open(ModalType.Compendium, new CompendiumModalProps
                {
                    initialTab = CompendiumModal.Tab.Items,
                    initialSelectedEntityId = Props.itemId
                });
            }
        }

        [RishValueType]
        public struct ItemLootProps
        {
            public int itemId;
            public int totalQuantity;
            public int delta;
            public bool deployable;
        }
    }
}