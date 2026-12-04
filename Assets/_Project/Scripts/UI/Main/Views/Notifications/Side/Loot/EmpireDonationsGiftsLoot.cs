using System;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications
    {
        public partial class EmpireDonationsGiftsLoot : RishElement<EmpireDonationsGiftsLootProps>
        {
            protected override Element Render()
            {
                var content = SimpleContainer.Create(
                    className: "pointer-detection",
                    context: UIContext.HUD,
                    content: HStack.Create(
                        className: new ClassName { "px-2", "align-items-center", "themed", "text-azure" },
                        gap: 2,
                        children: new Children
                        {
                            Props.showPortrait
                                ? PortraitImage.Create(className: "item-loot-sprite", scaleMode: ScaleMode.ScaleToFit, username: Props.username)
                                : Element.Null,
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H6.Create(text: Props.username), P.Create(text: $"{Props.text}")
                                }),
                            Image.Create(className: new ClassName { "item-loot-arrow", "tint-wine--1" },
                                spriteAddress: "UI/item-loot-arrow"),
                            H5.Create(text: $"{Props.amount}")
                        }));

                return AbstractButton.Create(
                    action: Sappy.OpenContributions,
                    normal: content);
            }

            [SapTarget]
            private void OpenContributions() { } //todo
            //     UIState.Open(ModalType.Empire, new EmpireModalProps()
            // {
            //     initialTab = EmpireModal.Tab.Contributions,
            // });
        }

        [RishValueType]
        public struct EmpireDonationsGiftsLootProps
        {
            public RishString username;
            public int amount;
            public RishString text;
            public bool showPortrait;
        }
    }
}