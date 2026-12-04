using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class KnowledgeDetails : RishElement<KnowledgeDetailsProps, KnowledgeDetailsState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VScrollView.Create(
                className: "flex-grow-1",
                children: VStack.Create(
                    className: new ClassName
                    {
                        "align-items-center",
                        "text-center"
                    },
                    gap: 3,
                    children: new Children
                    {
                        Image.Create(className: "compendium-details-icon", spriteAddress: State.iconAddress),
                        H5.Create(text: State.tag),
                        H3.Create(text: State.name),
                        P.Create(className: "py-3", text: State.description),
                        Square.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "top-0",
                                "left-0",
                                "p-2",
                                "tint-sand--2"
                            },
                            radius: 2,
                            children: new Children
                            {
                                BadgeLabel.Create(
                                    badge: State.acquired ? SmallBadgeProps.Acquired : SmallBadgeProps.Unacquired,
                                    label: State.acquired ? "Acquired" : "Unacquired")
                            }),
                        SmallButton.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "top-0",
                                "right-0"
                            },
                            action: Sappy.CopyHyperlink,
                            icon: BasicIcons.Link)
                    }));

            [SapTarget]
            private void CopyHyperlink() => Hyperlinks.CopyKnowledgeHyperlink(Props.id);

            private void InitState()
            {
                var knowledgeScrollDesc = KnowledgeScrollDesc.Get(Props.id);

                SetAcquired(Discovery.AcquiredLore(Props.id) || knowledgeScrollDesc.KnownByDefault);
                SetIconAddress(knowledgeScrollDesc.Item.IconAssetName);
                SetTag(knowledgeScrollDesc.Tag);
                SetName(knowledgeScrollDesc.Title);
                SetDescription(knowledgeScrollDesc.Content);
            }
        }

        [RishValueType]
        public struct KnowledgeDetailsProps
        {
            public int id;
        }

        [RishValueType]
        public struct KnowledgeDetailsState
        {
            public bool acquired;
            public RishString iconAddress;
            public RishString tag;
            public RishString name;
            public RishString description;
        }
    }
}