using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications
    {
        public partial class NewCollectable : RishElement<NewCollectableProps>
        {
            protected override Element Render()
            {
                if (!CollectibleDesc.TryGet(Props.collectibleId, out var collectibleDesc))
                {
                    return Element.Null;
                }

                var content = Div.Create(
                    className: "pointer-detection",
                    children: new Children
                    {
                        ComplexContainer.Create(
                        context: UIContext.HUD,
                        borderDetails: 3,
                        content: Div.Create(children: HStack.Create(
                            className: new ClassName
                            {
                                "p-4",
                                "align-items-center",
                                "themed",
                                "text-azure"
                            },
                            gap: 2,
                            children: new Children
                            {
                                Image.Create(className: "new-collectable-sprite", scaleMode: ScaleMode.ScaleToFit, spriteAddress: collectibleDesc.IconAssetName),
                                VStack.Create(
                                    gap: 1,
                                    children: new Children
                                    {
                                        H6.Create(text: collectibleDesc.Name),
                                        P.Create(text: "View Vault <style=inline-icon-2>'</style>", enableRichText: true)
                                    })
                            }))),
                        Square.Create(
                            className: new ClassName
                            {
                                "new-collectable-tag",
                                "position-absolute",
                                "px-2",
                                "py-1",
                                "tint-yellow",
                                "text-white"
                            },
                            radius: 1,
                            children: HStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    Icon.Create(size: 2, symbol: BasicIcons.Unlocked),
                                    H6.Create(text: "Added to Vault")
                                }))
                    });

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
                    initialTab = CompendiumModal.Tab.Collection,
                    initialSelectedEntityId = Props.collectibleId
                });
            }
        }

        [RishValueType]
        public struct NewCollectableProps
        {
            public int collectibleId;
        }
    }
}