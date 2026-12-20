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
        public partial class TierContainerHeader : RishElement<TierContainerHeaderProps, TierContainerHeaderState>, IMountingListener, IPropsListener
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
                var tierTechId = ClaimModalCommon.GetResearchTierTechId(Props.tier);
                if (!ClaimTechDesc.TryGet(tierTechId, out var tierTech)) return Element.Null;

                Element titleElement;
                if (State.unlocked || State.blocked || Props.localPlayerPermissions < ClaimMemberPermissionsCode.CoOwner)
                {
                    var learnedTechCount = 0;
                    for (int i = 0, n = Props.techLearned.Count; i < n; i++)
                    {
                        learnedTechCount += Props.techLearned[i] ? 1 : 0;
                    }

                    titleElement = H5.Create(
                        className: new ClassName
                        {
                            "research-tier-header",
                            "text-middle-center",
                            "flex-grow-1"
                        },
                        text: $"Tier {{0}} ({{1}}/{{2}})|~{Props.tier}|~{learnedTechCount}|~{Props.techLearned.Count}");
                }
                else
                {
                    titleElement = LargeTooltip.Create(
                        tooltip: new LargeTooltip.Details
                        {
                            borderDetails = RTLDetails.Balanced(),
                            content = ResearchTileTooltip.Create(
                                claimEntityId: Props.claimEntityId,
                                claimTechId: tierTechId,
                                claimTechName: ClaimModalCommon.GetResearchTechName(tierTech))
                        },
                        content: SmallButton.Create(
                            className: new ClassName
                            {
                                "text-middle-center",
                                "flex-grow-1"
                            },
                            label: Props.researchingId == tierTechId
                                ? $"Unlocking Tier {{0}}|~{Props.tier}"
                                : $"Unlock Tier {{0}}|~{Props.tier}",
                            disabled: Props.researchingId != 0 || State.blocked,
                            action: OnAction));
                }

                var tierLineOut = !Props.expanded
                    ? Image.Create(
                        className: new ClassName
                        {
                            "align-self-center",
                            "res-tile-line-tier-out-nx",
                            "themed",
                            "position-absolute",
                            Props.nextLearned
                                ? "tint-azure"
                                : "tint-azure--2",
                        },
                        spriteAddress: "UI/claim-line-solid")
                    : Element.Null;

                return Div.Create(
                    children: new Children
                    {
                        HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                //empty
                                Icon.Create(size: 4),
                                titleElement,
                                SmallButton.Create(
                                    icon: Props.expanded ? BasicIcons.ChevronUp : BasicIcons.ChevronDown,
                                    action: ToggleExpanded)
                            }),
                        tierLineOut
                    });
            }

            private void ToggleExpanded() => Props.onExpanded?.Invoke(!Props.expanded);

            private void OnAction() => Props.action?.Invoke(ClaimModalCommon.GetResearchTierTechId(Props.tier));

            private void OnClaimTechUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimTechState state)
            {
                var tierTechId = ClaimModalCommon.GetResearchTierTechId(Props.tier);
                if (state == null || !ClaimTechDesc.TryGet(tierTechId, out var tierTech))
                {
                    ResetState();
                    return;
                }

                SetUnlocked(state.Learned.Contains(tierTechId));
                SetBlocked(!State.unlocked && tierTech.Requirements.Any(a => !state.Learned.Contains(a)));

                if (!State.blocked)
                {
                    using (ManagedContext.New())
                    {
                        var techLearned = new RishList<bool>();
                        var techsInTier = ClaimTechDesc.Enumerator.Where(a => a.Tier == Props.tier).ToArray();
                        for (var i = 0; i < techsInTier.Length; i++)
                        {
                            var tech = techsInTier[i];
                            techLearned.Add(state.Learned.Contains(tech.Id));
                        }
                    }
                }
            }
        }

        [RishValueType]
        public struct TierContainerHeaderProps
        {
            public ulong claimEntityId;
            public ClaimMemberPermissionsCode localPlayerPermissions;
            public int researchingId;
            public int tier;
            public bool expanded;
            public RishList<bool> techLearned;
            public bool nextLearned;

            [IgnoreComparison]
            public Action<bool> onExpanded;

            [IgnoreComparison]
            public Action<int> action;
        }

        [RishValueType]
        public struct TierContainerHeaderState
        {
            public bool unlocked;
            public bool blocked;
        }
    }
}