using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications
    {
        public partial class CargoLoot : RishElement<CargoLootProps>
        {
            protected override Element Render()
            {
                if (!CargoDesc.TryGet(Props.cargoId, out var cargoDesc))
                {
                    return Element.Null;
                }

                var content = SimpleContainer.Create(
                    className: "pointer-detection",
                    context: UIContext.HUD,
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "cargo-loot",
                            "px-2",
                            "align-items-center",
                            "themed",
                            "text-azure"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Image.Create(className: "cargo-loot-sprite", scaleMode: ScaleMode.ScaleToFit, spriteAddress: cargoDesc.IconAssetName),
                            TierBadge.Create(tier: cargoDesc.Tier),
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H6.Create(text: cargoDesc.Name),
                                    P.Create(text:  Props.totalQuantity > 1 ? $"{Props.totalQuantity}" : "View Inventory <style=inline-icon-2>!</style>", enableRichText: true)
                                }),
                            Props.deployable
                                ? Icon.Create(
                                    size: 4,
                                    symbol: SimplifiedIcons.Cart)
                                : Element.Null,
                            Props.totalQuantity > 1
                                ? new Children()
                                {
                                    Image.Create(className: new ClassName
                                    {
                                        "item-loot-arrow",
                                        "tint-wine--1"
                                    }, spriteAddress: "UI/item-loot-arrow"),
                                    H5.Create(text: $"{Props.delta}")
                                }
                                : Element.Null
                        }));

                return AbstractButton.Create(
                    action: Sappy.OpenCompendium,
                    normal: content);
            }

            [SapTarget]
            private void OpenCompendium()
            {
                if (!UIState.IsInspectEntityModifierDown) return;
                UIState.Open(ModalType.Compendium, new CompendiumModalProps
                {
                    initialTab = CompendiumModal.Tab.Cargo,
                    initialSelectedEntityId = Props.cargoId
                });
            }
        }

        [RishValueType]
        public struct CargoLootProps
        {
            public int cargoId;
            public int totalQuantity;
            public int delta;
            public bool deployable;
        }
    }
}