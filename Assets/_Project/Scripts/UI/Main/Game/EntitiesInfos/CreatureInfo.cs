using BitCraft.Spacetime;
using RishUI;
using System.Linq;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class CreatureInfo : RishElement<CreatureInfoProps>
    {
        protected override Element Render()
        {
            if (!EnemyDesc.TryGet(Props.type, out var enemyDesc))
            {
                return Element.Null;
            }

            var stats = new RishList<EntityStat>();
            stats.Add(EntityStat.Health((int)enemyDesc.MaxHealth));
            stats.Add(EntityStat.EnemySpeed((int)enemyDesc.MaxSpeed));

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: enemyDesc.Tier,
                frame: Element.Null,
                title: enemyDesc.Name,
                compendiumButton: Props.hideButtons || !Props.showHeader
                    ? Element.Null
                    : SmallButton.Create(
                        action: Sappy.OpenInCompendium,
                        icon: BasicIcons.Branch),
                hyperlinkButton: Props.hideButtons || !Props.showHeader
                    ? Element.Null
                    : SmallButton.Create(
                        action: Sappy.CopyHyperlink,
                        icon: BasicIcons.Link),
                rarity: enemyDesc.Rarity,
                hideOpenInCompendium: Props.hideOpenInCompendium,
                //type: tag,
                children: new Children
                {
                    EntityDescription.Create(
                        description: enemyDesc.Description
                    ),
                    (stats.Count > 0) ? EntityStats.Create(stats: stats) : Element.Null
                },
                showActions: Props.showActions,
                primaryAction: Props.primaryAction);
        }

        [SapTarget]
        private void OpenInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps { initialTab = CompendiumModal.Tab.Items, initialSelectedEntityId = (int)Props.type });

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyEnemyHyperlink(Props.type);
    }

    [RishValueType]
    public struct CreatureInfoProps
    {
        public EnemyType type;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public RishString primaryAction;
    }
}