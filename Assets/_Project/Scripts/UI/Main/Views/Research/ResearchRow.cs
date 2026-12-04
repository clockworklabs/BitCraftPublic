using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class ResearchRow : RishElement<ResearchRowProps, ResearchRowState>, IPropsListener<ResearchRowProps>
        {
            void IPropsListener<ResearchRowProps>.PropsDidChange(ResearchRowProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.entityId == Props.entityId && prevValue.tier == Props.tier) return;
                }

                InitialSetup();
            }
            void IPropsListener<ResearchRowProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var generalNodes = new Children();
                foreach (var id in new[] { State.membersNodeId, State.areaNodeId, State.suppliesNodeId })
                {
                    if (id <= 0) continue;
                    generalNodes.Add(Node.Create(
                        (ulong)id,
                        claimEntityId: Props.entityId,
                        nodeId: id,
                        style: Node.Style.Small,
                        selected: id == Props.inspectedNodeId,
                        onInspection: SappyProps.OnInspection));
                }
                foreach (var id in State.generalNodeIds)
                {
                    if (!ClaimTechDesc.IsShownInUi(id)) continue;
                    generalNodes.Add(Node.Create(
                        (ulong)id,
                        claimEntityId: Props.entityId,
                        nodeId: id,
                        style: Node.Style.Small,
                        selected: id == Props.inspectedNodeId,
                        onInspection: SappyProps.OnInspection));
                }

                var oneOffNodes = new Children();
                foreach (var id in State.oneOffNodeIds)
                {
                    if (!ClaimTechDesc.IsShownInUi(id)) continue;
                    oneOffNodes.Add(Node.Create(
                        (ulong)id,
                        claimEntityId: Props.entityId,
                        nodeId: id,
                        style: Node.Style.Small,
                        selected: id == Props.inspectedNodeId,
                        onInspection: SappyProps.OnInspection));
                }

                return HStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "align-items-center"
                    },
                    gap: 4,
                    children: new Children
                    {
                        HStack.Create(
                            key: 2,
                            className: new ClassName
                            {
                                "general-column",
                                "justify-content-center"
                            },
                            gap: 2,
                            children: generalNodes),
                        Div.Create(
                            key: 4,
                            className: new ClassName
                            {
                                "position-relative",
                                "align-self-stretch"
                            },
                            children: new Children
                            {
                                HStack.Create(
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        Div.Create(
                                            className: new ClassName
                                            {
                                                "homestead-column",
                                                "align-items-center",
                                                "justify-content-center"
                                            },
                                            children: State.homesteadNodeId > 0
                                                ? Node.Create(
                                                    (ulong)State.homesteadNodeId,
                                                    claimEntityId: Props.entityId,
                                                    nodeId: State.homesteadNodeId,
                                                    style: Node.Style.Large,
                                                    selected: State.homesteadNodeId == Props.inspectedNodeId,
                                                    onInspection: SappyProps.OnInspection)
                                                : Element.Null),
                                        Gap.Create(spacer: 4),
                                        Div.Create(
                                            className: new ClassName
                                            {
                                                "township-column",
                                                "align-items-center",
                                                "justify-content-center"
                                            },
                                            children: State.townshipNodeId > 0
                                                ? Node.Create(
                                                    (ulong)State.townshipNodeId,
                                                    claimEntityId: Props.entityId,
                                                    nodeId: State.townshipNodeId,
                                                    style: Node.Style.Large,
                                                    selected: State.townshipNodeId == Props.inspectedNodeId,
                                                    onInspection: SappyProps.OnInspection)
                                                : Element.Null)
                                    }),
                                State.starterNodeId > 0
                                    ? Div.Create(
                                        key: (ulong)State.starterNodeId,
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "align-items-center",
                                            "justify-content-center"
                                        },
                                        children: Node.Create(
                                            claimEntityId: Props.entityId,
                                            nodeId: State.starterNodeId,
                                            style: Node.Style.Large,
                                            selected: State.starterNodeId == Props.inspectedNodeId,
                                            onInspection: SappyProps.OnInspection))
                                    : Element.Null
                            }),
                        HStack.Create(
                            key: 5,
                            className: new ClassName
                            {
                                "township-required-column",
                                "justify-content-center"
                            },
                            gap: 2,
                            children: oneOffNodes)
                    });
            }

            private void InitialSetup()
            {
                SetMembersNodeId(GetVisibleNodeId(ClaimTechDesc.GetMembersUpgrade(Props.tier)));
                SetAreaNodeId(GetVisibleNodeId(ClaimTechDesc.GetAreaUpgrade(Props.tier)));
                SetSuppliesNodeId(GetVisibleNodeId(ClaimTechDesc.GetSuppliesUpgrade(Props.tier)));
                SetHomesteadNodeId(GetVisibleNodeId(ClaimTechDesc.GetHomesteadUpgrade(Props.tier)));
                SetTownshipNodeId(GetVisibleNodeId(ClaimTechDesc.GetTownshipUpgrade(Props.tier)));
                SetStarterNodeId(GetVisibleNodeId(ClaimTechDesc.GetStarterTech(Props.tier)));
                using (ManagedContext.New())
                {
                    var generalUpgrades = ClaimTechDesc.GetGeneralUpgrades(Props.tier);
                    if (generalUpgrades == null || generalUpgrades.Count <= 0)
                    {
                        SetGeneralNodeIds(RishList<int>.Null);
                    }
                    else
                    {
                        var generalNodeIds = new RishList<int>();
                        foreach (var id in generalUpgrades)
                        {
                            generalNodeIds.Add(id);
                        }
                        SetGeneralNodeIds(generalNodeIds);
                    }

                    var oneOffUpgrades = ClaimTechDesc.GetOneOffUpgrades(Props.tier);
                    if (oneOffUpgrades == null || oneOffUpgrades.Count <= 0)
                    {
                        SetOneOffNodeIds(RishList<int>.Null);
                    }
                    else
                    {
                        var oneOffNodeIds = new RishList<int>();
                        foreach (var id in oneOffUpgrades)
                        {
                            oneOffNodeIds.Add(id);
                        }
                        SetOneOffNodeIds(oneOffNodeIds);
                    }
                }
            }

            private static int GetVisibleNodeId(int id) => ClaimTechDesc.IsShownInUi(id) ? id : 0;
        }

        [RishValueType]
        public struct ResearchRowProps
        {
            public ulong entityId;
            public Tier tier;
            public int inspectedNodeId;

            public Action<int> onInspection;
        }

        [RishValueType]
        public struct ResearchRowState
        {
            public int membersNodeId;
            public int areaNodeId;
            public int suppliesNodeId;
            public int homesteadNodeId;
            public int townshipNodeId;
            public int starterNodeId;
            public RishList<int> generalNodeIds;
            public RishList<int> oneOffNodeIds;
        }
    }
}
