using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class ClaimStatusResearch : RishElement<ClaimStatusResearchProps>
        {
            protected override Element Render() => InteractableSimpleContainer.Create(
                className: new ClassName
                {
                    "claim-status-interactable-element",
                    "p-3"
                },
                action: Sappy.OpenResearch,
                content: HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Icon.Create(size: 5, symbol: BasicIcons.Research),
                        VStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                H6.Create(text: "Research"),
                                P.Create(className: "text-ellipsis", text: $"{{0}} claim|~{TierFormat.LongName(Props.tier)}")
                            })
                    }));

            [SapTarget]
            private void OpenResearch()
            {
                using (ManagedContext.New())
                {
                    FullScreenContext.Show(Research.Create(entityId: Props.entityId, canInteract: Props.canInteract));
                }
            }
        }

        [RishValueType]
        public struct ClaimStatusResearchProps
        {
            public ulong entityId;
            public Tier tier;
            public bool canInteract;
        }
    }
}