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
        public partial class ResearchTile : RishElement<ResearchTileProps, ResearchTileState>, IMountingListener, IPropsListener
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
                if (!ClaimTechDesc.TryGet(Props.techId, out var techDesc)) return Element.Null;

                CreateLines(techDesc, out var inLine, out var outLine);
                var tile = Div.Create(
                    children: new Children
                    {
                        inLine,
                        MediumTile.Create(
                            boldSquare: State.learned,
                            type: MediumTile.TileType.Icon,
                            title: ClaimModalCommon.GetResearchEffectText(techDesc),
                            icon: ClaimModalCommon.GetResearchTileIcon(techDesc),
                            badge: State.learned
                                ? SmallBadgeProps.Sufficient
                                : default,
                            //disabled if researching, requirements not met, or not owner
                            disabled:  Props.researchingId != 0 || State.blocked || Props.localPlayerPermissions < ClaimMemberPermissionsCode.CoOwner,
                            action: OnAction),
                        outLine
                    });

                if (Props.researchingId == techDesc.Id)
                {
                    tile = Div.Create(
                        children: new Children
                        {
                            tile,
                            ResearchTileTimer.Create(
                                startTime: State.researchingTimestamp / 1000000,
                                duration: techDesc.ResearchTime)
                        });
                }

                //flex grow so that out line can grow
                if (techDesc.Id != ClaimModalCommon.GetResearchToolsTechId(Props.tier) && Props.tier < ClaimModalCommon.MaxResearchTiers && Props.unlockedTechId == 0)
                {
                    tile = Div.Create(
                        className: "flex-grow-1",
                        children: new Children
                        {
                            tile,
                            CreateLine(LineType.NonTierTechOut, State.unlockedTechIdLearned)
                        });
                }

                var techName = ClaimModalCommon.GetResearchTechName(techDesc);

                return LargeTooltip.Create(
                    content: tile,
                    tooltip: new LargeTooltip.Details
                    {
                        borderDetails = RTLDetails.Balanced(),
                        content = ResearchTileTooltip.Create(
                            claimEntityId: Props.claimEntityId,
                            claimTechId: Props.techId,
                            claimTechName: techName)
                    },
                    anchor: TooltipAnchor.RightTop,
                    showTip: true);
            }

            // TODO: Refactor
            [RequiresManagedContext]
            private void CreateLines(ClaimTechDesc techDesc, out Element inLine, out Element outLine)
            {
                inLine = Element.Null;
                outLine = Element.Null;

                var toolsTierTechId = ClaimModalCommon.GetResearchToolsTechId(Props.tier);
                var tierTechId = ClaimModalCommon.GetResearchTierTechId(Props.tier);
                if (techDesc.Id == toolsTierTechId)
                {
                    //tier in
                    if (Props.tier > 1)
                    {
                        inLine = CreateLine(LineType.TierIn, State.requirementLearned);
                    }

                    //tier out handled externally
                }
                else
                {
                    //tech connect
                    if (Props.requiredTechId != 0)
                    {
                        //dashed line to connect top
                        if (Props.requiredTechId == tierTechId)
                        {
                            inLine = CreateLine(LineType.NonTierTechIn, State.learned);
                        }
                        //connecting with previous tile
                        else
                        {
                            inLine = CreateLine(LineType.NonTierTechConnect, State.requirementLearned);
                        }
                    }
                }
            }

            // TODO: Refactor
            [RequiresManagedContext]
            private static Element CreateLine(LineType lineType, bool learned)
            {
                var spriteAddress = "";
                var className = new ClassName
                {
                    "themed",
                    learned ? "tint-azure" : "tint-azure--2",
                    "position-absolute",
                };

                switch (lineType)
                {
                    case LineType.TierIn:
                        {
                            className.Add("res-tile-line-tier-in");
                            spriteAddress = "UI/claim-line-solid";
                            break;
                        }
                    case LineType.NonTierTechIn:
                        {
                            className.Add("res-tile-non-tier-in");
                            spriteAddress = "UI/claim-line-incoming";
                            break;
                        }
                    case LineType.NonTierTechConnect:
                        {
                            className.Add("res-tile-non-tier-connect");
                            spriteAddress = "UI/claim-line-solid";
                            break;
                        }
                    case LineType.NonTierTechOut:
                        {
                            className.Add("res-tile-non-tier-out");
                            spriteAddress = "UI/claim-line-outgoing";
                            break;
                        }
                }

                return Image.Create(className: className, spriteAddress: spriteAddress);
            }

            private void OnAction() => Props.action?.Invoke(Props.techId);

            private void OnClaimTechUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimTechState state)
            {
                if (state == null || !ClaimTechDesc.TryGet(Props.techId, out var techDesc))
                {
                    ResetState();
                    return;
                }

                SetLearned(state.Learned.Contains(Props.techId));
                SetRequirementLearned(state.Learned.Contains(Props.requiredTechId));
                SetResearchingTimestamp((ulong)state.StartTimestamp.MicrosecondsSinceUnixEpoch);
                SetBlocked(techDesc.Requirements.Any(a => !state.Learned.Contains(a)));
                SetUnlockedTechIdLearned(state.Learned.Contains(Props.unlockedTechId));
            }

            public enum LineType
            {
                TierIn = 1,
                TierOut = 2,
                NonTierTechIn = 3,
                NonTierTechOut = 4,
                NonTierTechConnect = 5,
            }
        }

        [RishValueType]
        public struct ResearchTileProps
        {
            public ulong claimEntityId;
            public int techId;
            public ClaimMemberPermissionsCode localPlayerPermissions;
            public int researchingId;
            public int techTypeIndex;
            public int requiredTechId;
            public int unlockedTechId;
            public int tier;

            [IgnoreComparison]
            public Action<int> action;
        }

        [RishValueType]
        public struct ResearchTileState
        {
            public bool learned;
            public bool requirementLearned;
            public bool blocked;
            public ulong researchingTimestamp;
            public bool unlockedTechIdLearned;
        }
    }
}