using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimResearchTab
    {
        public partial class TierContainerTiles : RishElement<TierContainerTilesProps>
        {
            protected override Element Render()
            {
                var researchColumns = new Children();

                //all tier techs are 100, 200, 300 . . .
                var tierTech = ClaimModalCommon.GetResearchTierTechId(Props.tier);
                var toolsTierTechId = ClaimModalCommon.GetResearchToolsTechId(Props.tier);
                var techsInTier = ClaimTechDesc.Enumerator.Where(a => a.Tier == Props.tier).ToArray();
                for (int i = 0; i < 5; i++)
                {
                    var techsByType = ClaimModalCommon.FilterTechsByType(i, Props.tier, techsInTier);

                    //sort by required
                    var count = 0;
                    var techsCount = techsByType.Length;

                    var currentTechId = tierTech;
                    var prevTechId = 0;

                    var researchElements = new Children();
                    while (count <= techsCount)
                    {
                        var nextTech = techsByType.FirstOrDefault(a => a.Requirements.Contains(currentTechId));
                        var unlockedTechId = nextTech?.Id ?? 0;

                        if (currentTechId != tierTech)
                        {
                            //tier lines
                            if (currentTechId == toolsTierTechId)
                            {
                                if (Props.tier < ClaimModalCommon.MaxResearchTiers)
                                {
                                    researchElements.Add(Image.Create(
                                        className: new ClassName
                                        {
                                            "res-tile-line-tier-out",
                                            "themed",
                                            "position-absolute",
                                            Props.nextLearned ? "tint-azure" : "tint-azure--2",
                                        },
                                        spriteAddress: "UI/claim-line-solid"));
                                }
                            }

                            //add tile to column
                            researchElements.Add(ResearchTile.Create(
                                claimEntityId: Props.claimEntityId,
                                techId: currentTechId,
                                localPlayerPermissions: Props.localPlayerPermissions,
                                researchingId: Props.researchingId,
                                requiredTechId: prevTechId,
                                unlockedTechId: unlockedTechId,
                                tier: Props.tier,
                                techTypeIndex: i,
                                action: OnAction));
                        }

                        if (nextTech == null)
                        {
                            break;
                        }

                        //get next
                        prevTechId = currentTechId;
                        currentTechId = nextTech.Id;
                        count++;
                    }

                    researchColumns.Add(VStack.Create(
                        gap: i == 2 ? 0 : 2,
                        className: new ClassName()
                        {
                            "research-tech-column",
                            "align-items-center",
                        },
                        children: researchElements));
                }

                //fifth column is blank
                researchColumns.Add(VStack.Create(className: "research-tech-column"));

                return HStack.Create(
                    gap: 2,
                    className: "justify-content-center",
                    children: researchColumns);
            }

            private void OnAction(int id) => Props.action?.Invoke(id);
        }

        [RishValueType]
        public struct TierContainerTilesProps
        {
            public ulong claimEntityId;
            public ClaimMemberPermissionsCode localPlayerPermissions;
            public int researchingId;
            public int tier;
            public bool nextLearned;

            [IgnoreComparison]
            public Action<int> action;
        }
    }
}