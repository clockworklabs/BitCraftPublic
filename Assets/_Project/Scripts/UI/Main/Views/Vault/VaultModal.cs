using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal : RishElement<VaultModalProps>
    {

        protected override Element Render()
        {
            var tabs = new RishList<LargeTab>();
            for (var i = 0; i < (int)Tab.Count; i++)
            {
                var tab = (Tab)i;
                tabs.Add(new LargeTab
                {
                    icon = tab.GetIcon(),
                    label = tab.GetTitle(),
                    content = tab switch
                    {
                        Tab.Closet => ClosetScreen.Create(),
                        Tab.Travel => TravelScreen.Create(),
                        Tab.Shards => ShardsWalletScreen.Create(),
                        Tab.Pets => PetsScreen.Create(),
                        Tab.PremiumItems => PremiumItemsScreen.Create(),
                        Tab.Emotes => EmotesScreen.Create(),
                        Tab.Housing => HousingScreen.Create(),
                    }
                });
            }

            return UniqueModal.Create(
                type: ModalType.Vault,
                size: Modal.Size.LG,
                content: LargeTabsAutoNavigator.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "ml-n4"
                    },
                    tabs: tabs,
                    initialIndex: (int)Props.initialTab)
            );
        }
    }

    [RishValueType]
    public struct VaultModalProps
    {
        public VaultModal.Tab initialTab;
    }
}