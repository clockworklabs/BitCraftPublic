using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimResearchTab
    {
        public partial class TierContainer : RishElement<TierContainerProps, TierContainerState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += OnClaimTechUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= OnClaimTechUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(ClaimTechState.Get(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var children = new Children
                {
                    TierContainerHeader.Create(
                        claimEntityId: Props.claimEntityId,
                        tier: Props.tier,
                        localPlayerPermissions: Props.localPlayerPermissions,
                        researchingId: State.researchingId,
                        expanded: State.expanded,
                        nextLearned: State.nextLearned,
                        techLearned: State.techLearned,
                        onExpanded: SetExpanded,
                        action: StartResearch)
                };

                if (State.expanded)
                {
                    children.Add(TierContainerTiles.Create(
                        claimEntityId: Props.claimEntityId,
                        localPlayerPermissions: Props.localPlayerPermissions,
                        researchingId: State.researchingId,
                        tier: Props.tier,
                        nextLearned: State.nextLearned,
                        action: StartResearch));
                }

                return Div.Create(
                    className: "p-1",
                    children: new Children
                    {
                        SimpleContainer.Create(
                            className: new ClassName
                            {
                                "w-100",
                                "p-3"
                            },
                            content: VStack.Create(
                                gap: 3,
                                children: children)),
                        Props.tier > 1
                            ? Image.Create(
                                className: new ClassName
                                {
                                    "align-self-center",
                                    "res-tile-line-tier-in-nx",
                                    "themed",
                                    "position-absolute",
                                    State.nextLearned
                                        ? "tint-azure"
                                        : "tint-azure--2",
                                },
                                spriteAddress: "UI/claim-line-solid")
                            : Element.Null
                    });
            }

            private void StartResearch(int techId)
            {
                if (!ClaimTechState.TryGet(Props.claimEntityId, out var claimTechState) || claimTechState.Learned.Contains(techId) || claimTechState.Researching == techId)
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    OnOverlay(StartResearchOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        techId: techId,
                        closeOverlayAction: CloseOverlay));
                }
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
            private void CloseOverlay() => OnOverlay(Element.Null);

            private void OnClaimTechUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimTechState state)
            {
                SetResearchingId(state?.Researching ?? 0);
                SetNextLearned(state?.Learned.Contains(ClaimModalCommon.GetResearchToolsTechId(Props.tier + 1)) ?? false);

                using (ManagedContext.New())
                {
                    var techLearned = new RishList<bool>();
                    if (state != null)
                    {
                        var techsInTier = ClaimTechDesc.Enumerator.Where(a => a.Tier == Props.tier);
                        foreach (var tech in techsInTier)
                        {
                            techLearned.Add(state.Learned.Contains(tech.Id));
                        }
                    }

                    SetTechLearned(techLearned);
                }
            }
        }

        [RishValueType]
        public struct TierContainerProps
        {
            public ulong claimEntityId;
            public ClaimMemberPermissionsCode localPlayerPermissions;
            public int tier;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct TierContainerState
        {
            public int researchingId;
            public bool expanded;
            public RishList<bool> techLearned;
            public bool nextLearned;
        }
    }
}