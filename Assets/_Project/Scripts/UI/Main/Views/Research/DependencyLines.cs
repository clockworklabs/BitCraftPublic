using System.Collections.Generic;
using System.Collections.ObjectModel;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class DependencyLines : RishElement<DependencyLinesProps, DependencyLinesState>, IPropsListener
        {
            private static List<Branch> Dependencies { get; } = new();

            void IPropsListener.PropsDidChange()
            {
                SetupChildren();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Div.Create(className: "absolute-fill", children: State.children);

            private static void Init()
            {
                if (Dependencies.Count > 0) return;

                Dependencies.Add(new HomesteadBranch());
                Dependencies.Add(new TownshipBranch());
                for (int i = ClaimTechDesc.GetMinTier(), n = ClaimTechDesc.GetMaxTier(); i <= n; i++)
                {
                    var starterTechId = ClaimTechDesc.GetStarterTech(i);
                    if (ClaimTechDesc.IsShownInUi(starterTechId))
                    {
                        AddStarterConnector(starterTechId, ClaimTechDesc.GetHomesteadUpgrade(i + 1));
                        AddStarterConnector(starterTechId, ClaimTechDesc.GetTownshipUpgrade(i + 1));
                    }

                    var townshipId = ClaimTechDesc.GetTownshipUpgrade(i);
                    if (townshipId <= 0) continue;
                    var upgrades = ClaimTechDesc.GetOneOffUpgrades(i);
                    if (upgrades != null && upgrades.Count > 0)
                    {
                        Dependencies.Add(new HorizontalBranch(townshipId, upgrades));
                    }
                }
            }

            private static void AddStarterConnector(int starterTechId, int destinationId)
            {
                if (!ClaimTechDesc.IsShownInUi(destinationId)) return;
                Dependencies.Add(new StarterConnector(starterTechId, destinationId));
            }

            private void SetupChildren()
            {
                Init();
                using (ManagedContext.New())
                {
                    var children = new Children();
                    foreach (var branch in Dependencies)
                    {
                        if (branch.Ids.Count < 2) continue;
                        children.Add(DependencyLine.Create(
                            key: (ulong)(children.Count + 1),
                            claimEntityId: Props.entityId,
                            type: branch.Type,
                            nodes: branch.Ids,
                            color: branch.Color));
                    }

                    SetChildren(children);
                }
            }

            private abstract class Branch
            {
                public DependencyType Type { get; }
                public List<int> Ids { get; }
                public string Color { get; }

                public Branch(DependencyType type, List<int> ids, string color = null)
                {
                    Type = type;
                    Ids = ids;
                    Color = color;
                }
            }

            private abstract class TierBasedBranch : Branch
            {
                public delegate int GetNodeId(int tier);

                public DependencyType Type { get; }
                public List<int> NodesIds { get; }

                public TierBasedBranch(GetNodeId getter, string color = null) : base(DependencyType.Vertical, GetIds(getter), color) { }

                private static List<int> GetIds(GetNodeId getter)
                {
                    var ids = new List<int>();
                    for (int i = ClaimTechDesc.GetMinTier(), n = ClaimTechDesc.GetMaxTier(); i <= n; i++)
                    {
                        var id = getter(i);
                        if (!ClaimTechDesc.IsShownInUi(id)) continue;
                        ids.Add(id);
                    }

                    return ids;
                }
            }

            private class MembersBranch : TierBasedBranch
            {
                public MembersBranch() : base(ClaimTechDesc.GetMembersUpgrade) { }
            }

            private class SuppliesBranch : TierBasedBranch
            {
                public SuppliesBranch() : base(ClaimTechDesc.GetSuppliesUpgrade) { }
            }

            private class AreaBranch : TierBasedBranch
            {
                public AreaBranch() : base(ClaimTechDesc.GetAreaUpgrade) { }
            }

            private class TownshipBranch : TierBasedBranch
            {
                public TownshipBranch() : base(ClaimTechDesc.GetTownshipUpgrade) { }
            }

            private class HomesteadBranch : TierBasedBranch
            {
                public HomesteadBranch() : base(ClaimTechDesc.GetHomesteadUpgrade) { }
            }

            private class StarterConnector : Branch
            {
                public StarterConnector(int starterTechId, int destinationId)
                    : base(DependencyType.Diagonal, new List<int> { starterTechId, destinationId }) { }
            }

            private class HorizontalBranch : Branch
            {
                public HorizontalBranch(int townshipId, ReadOnlyCollection<int> upgrades) : base(DependencyType.Horizontal, CreateIds(townshipId, upgrades)) { }

                private static List<int> CreateIds(int townshipId, ReadOnlyCollection<int> upgrades)
                {
                    var ids = new List<int>(upgrades.Count + 1);
                    if (ClaimTechDesc.IsShownInUi(townshipId)) ids.Add(townshipId);
                    foreach (var id in upgrades)
                    {
                        if (ClaimTechDesc.IsShownInUi(id)) ids.Add(id);
                    }

                    return ids;
                }
            }

        }

        [RishValueType]
        public struct DependencyLinesProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct DependencyLinesState
        {
            public Children children;
        }
    }
}