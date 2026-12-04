using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal : RishElement
    {
        protected override Element Render() => UniqueModal.Create(
            type: ModalType.Abilities,
            size: Modal.Size.LG,
            content: LargeTabsAutoNavigator.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "ml-n4"
                },
                tabs: new RishList<LargeTab>
                {
                    new()
                    {
                        title = "General",
                        content = GeneralTab.Create(),
                        icon = SimplifiedIcons.Ability
                    },
                    new()
                    {
                        title = "Combat",
                        content = AbilitiesCombatTab.Create(),
                        icon = SimplifiedIcons.ShortswordAutoattack
                    },
                    new()
                    {
                        title = "Deployables",
                        content = DeployablesTab.Create(),
                        icon = SimplifiedIcons.Cart
                    },
                    new()
                    {
                        title = "Prospecting",
                        content = ProspectingTab.Create(),
                        icon = SimplifiedIcons.Prospecting
                    },
                    new()
                    {
                        title = "Emotes",
                        content = EmotesTab.Create(),
                        icon = SimplifiedIcons.Face
                    },
                    new()
                    {
                        title = "Equipment Presets",
                        content = EquipmentPresetTab.Create(),
                        icon = BasicIcons.Equip
                    },
                }));
    }
}