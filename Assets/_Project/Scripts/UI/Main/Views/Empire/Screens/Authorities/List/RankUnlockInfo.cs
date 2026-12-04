using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RankUnlockInfo : RishElement<RankUnlockInfoProps, RankUnlockInfoState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                AuthoritiesState.EmpireTerritoryDescChanged += InitState;
            }
            void IMountingListener.ElementWillUnmount()
            {
                AuthoritiesState.EmpireTerritoryDescChanged -= InitState;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Info.Create(
                tooltipContent: VStack.Create(
                    className: "empire-authorities-info",
                    gap: 3,
                    children: new Children
                    {
                        H5.Create(text: $"Rank {Props.rank + 1} roles"),
                        State.rankUnlocks,
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        HStack.Create(
                            className: "justify-content-between",
                            children: new Children
                            {
                                H6.Create(text: "Current Territory"),
                                H6.Create(text: State.territorySize.ToString())
                            })
                    }),
                side: Info.TooltipSide.Right);

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var rankUnlocks = new Children();

                    foreach (var empireTerritoryDesc in EmpireTerritoryDesc.GetDistinctRankCounts(Props.rank))
                    {
                        var chunkCount = empireTerritoryDesc.Chunks;
                        var rankCount = empireTerritoryDesc.Ranks[Props.rank];

                        if (rankCount == 0)
                        {
                            continue;
                        }

                        rankUnlocks.Add(HStack.Create(
                            className: new ClassName
                            {
                                "justify-content-between",
                                chunkCount <= AuthoritiesState.TerritorySize ? "text-azure" : "text-red"
                            },
                            children: new Children
                            {
                                P.Create(text: $"{chunkCount} Territory"),
                                P.Create(text: rankCount == 1 ? $"{rankCount} Role" : $"{rankCount} Roles")
                            }
                        ));
                    }

                    SetRankUnlocks(rankUnlocks);
                }

                SetTerritorySize(AuthoritiesState.TerritorySize);
            }
        }

        [RishValueType]
        public struct RankUnlockInfoProps
        {
            public byte rank;
        }

        [RishValueType]
        public struct RankUnlockInfoState
        {
            public Children rankUnlocks;
            public int territorySize;
        }
    }
}