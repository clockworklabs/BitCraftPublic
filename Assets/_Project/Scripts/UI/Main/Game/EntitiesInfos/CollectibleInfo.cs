using BitCraft.Spacetime;
using RishUI;
using System.Collections.Generic;
using System.Linq;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CollectibleInfo : RishElement<CollectibleInfoProps>
    {
        protected override Element Render()
        {
            if (!CollectibleDesc.TryGet(Props.id, out var collectibleDesc))
            {
                return Element.Null;
            }

            var children = new Children
            {
                EntityDescription.Create(description: $"{collectibleDesc.Description}"),
                collectibleDesc.CollectibleType switch
                {
                    CollectibleType.Deployable => DeployableInfo.Create(id: DeployableDesc.GetFromCollectible(Props.id).Id),
                    _ => Element.Null
                }
            };

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                frame: Props.showHeader && Props.showFrame ? CollectibleConcept.Create(id: Props.id) : Element.Null,
                title: collectibleDesc.Name,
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
                rarity: collectibleDesc.CollectibleRarity,
                children: children,
                hideOpenInCompendium: Props.hideOpenInCompendium,
                showActions: Props.showActions,
                primaryAction: Props.primaryAction);
        }

        [RequiresManagedContext]
        public static Children RequirementsToUse(CollectibleDesc collectibleDesc)
        {
            var requirements = new Children();
            foreach (var requirement in collectibleDesc.RequiredKnowledgesToUse)
            {
                var knowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(requirement);
                if (knowledgeDesc != null)
                {
                    var met = Discovery.AcquiredSecondaryKnowledge(requirement);
                    requirements.Add(EntityRequirement.Create(text: $"Requires {{0}} to use|~{knowledgeDesc.Name}", isRequirementMet: met));
                }
            }
            return requirements;
        }

        [SapTarget]
        private void OpenInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps { initialTab = CompendiumModal.Tab.Collection, initialSelectedEntityId = Props.id });

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyCollectibleHyperlink(Props.id);
    }

    [RishValueType]
    public struct CollectibleInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public RishString primaryAction;
    }
}