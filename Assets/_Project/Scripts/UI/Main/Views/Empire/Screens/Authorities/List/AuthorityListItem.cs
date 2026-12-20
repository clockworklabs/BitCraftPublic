using System;
using BitCraft.Internationalization;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AuthorityListItem : RishElement<AuthorityListItemProps, AuthorityListItemState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += EmpireRankState_OnUpdate;
                AuthoritiesState.EmpirePlayerDataStateByRankChanged += AuthoritiesState_OnEmpirePlayerDataStateByRankChanged;
                AuthoritiesState.EmpireTerritoryDescChanged += AuthoritiesState_OnEmpireTerritoryDescChanged;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= EmpireRankState_OnUpdate;
                AuthoritiesState.EmpirePlayerDataStateByRankChanged -= AuthoritiesState_OnEmpirePlayerDataStateByRankChanged;
                AuthoritiesState.EmpireTerritoryDescChanged -= AuthoritiesState_OnEmpireTerritoryDescChanged;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }
            
            protected override Element Render() => SimpleContainer.Create(
                className: "p-3",
                content: VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                SimpleContextual.Create(
                                content: SmallButton.Create(
                                    className: "flex-grow-1",
                                    label: $"Rank {{0}} - {{1}}|~{Props.rank + 1}|~{I18N.DontLocalize(State.title)}",
                                    defaultVisualState: Props.isSelected
                                        ? SmallButton.VisualState.Pressed
                                        : SmallButton.VisualState.Normal,
                                    action: OnRankButtonClicked),
                                entries: new RishList<ContextualEntry>()
                                {
                                    new()
                                    {
                                        label = "Report Empire Rank",
                                        action = () =>
                                        {
                                            UIState.ShowTakeover(new PlayerReport.Takeover
                                            {
                                                entityId = Props.empireRankStateEntityId,
                                                message = I18N.DontLocalize(State.title),
                                                reportContextTypeCode = ReportContextTypeCode.EmpireRankName
                                            });
                                        }
                                    }
                                }),
                                SmallButton.Create(
                                    icon: State.isExpanded ? BasicIcons.ChevronUp : BasicIcons.ChevronDown,
                                    action: OnExpandButtonClicked)
                            }),
                        State.isExpanded
                            ? MemberList.Create(
                                rank: Props.rank,
                                selectedPlayerEntityId: Props.selectedPlayerEntityId,
                                memberSelectedAction: OnMemberSelected)
                            : Element.Null,
                        State.isExpanded && State.localPlayerHasPromotePermissions && Props.localPlayerRank < Props.rank
                            ? HStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    SmallButton.Create(
                                        className: "flex-grow-1",
                                        type: SmallButton.Type.Secondary,
                                        label: State.availableRankCount == 1
                                            ? "Add Authority (1 opening)"
                                            : $"Add Authority ({{0}} openings)|~{State.availableRankCount}",
                                        disabled: State.availableRankCount == 0,
                                        action: OnAddAuthorityButtonClicked),
                                    RankUnlockInfo.Create(rank: Props.rank)
                                })
                            : Element.Null,
                    })
            );

            private void InitState()
            {
                if (!Global.EmpireRankState.TryGet(Props.empireRankStateEntityId, out var empireRankState))
                {
                    return;
                }

                if (Props.localPlayerRank.HasValue && Global.EmpireRankState.TryGet(Props.empireEntityId, Props.localPlayerRank.Value, out var localPlayerRankState))
                {
                    SetLocalPlayerHasPromotePermissions(localPlayerRankState.HasPermission(Global.EmpirePermission.PromoteLesserRanks));
                }

                SetTitle(empireRankState.CensoredTitle);
                SetAvailableRankCount(AuthoritiesState.GetAvailableRankCount(Props.rank));
            }

            private void EmpireRankState_OnUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue, Global.EmpireRankState newValue)
            {
                if (newValue.EntityId == Props.empireRankStateEntityId)
                {
                    SetTitle(newValue.CensoredTitle);
                }

                if (newValue.Rank == Props.localPlayerRank)
                {
                    SetLocalPlayerHasPromotePermissions(newValue.HasPermission(Global.EmpirePermission.PromoteLesserRanks));
                }
            }

            private void AuthoritiesState_OnEmpirePlayerDataStateByRankChanged(byte rank)
            {
                if (rank == Props.rank)
                {
                    SetAvailableRankCount(AuthoritiesState.GetAvailableRankCount(Props.rank));
                }
            }

            private void AuthoritiesState_OnEmpireTerritoryDescChanged()
            {
                SetAvailableRankCount(AuthoritiesState.GetAvailableRankCount(Props.rank));
            }

            private void OnRankButtonClicked() => Props.rankSelectedAction?.Invoke(Props.empireRankStateEntityId);

            private void OnExpandButtonClicked() => SetIsExpanded(!State.isExpanded);

            private void OnMemberSelected(ulong playerEntityId) => Props.memberSelectedAction?.Invoke(playerEntityId);

            private void OnAddAuthorityButtonClicked() => Props.addAuthorityAction?.Invoke(Props.empireRankStateEntityId);
        }

        [RishValueType]
        public struct AuthorityListItemProps
        {
            public byte? localPlayerRank;
            public ulong empireEntityId;
            public ulong empireRankStateEntityId;
            public byte rank;
            public bool isSelected;
            public ulong selectedPlayerEntityId;

            [IgnoreComparison]
            public Action<ulong> rankSelectedAction;

            [IgnoreComparison]
            public Action<ulong> memberSelectedAction;

            [IgnoreComparison]
            public Action<ulong> addAuthorityAction;
        }

        [RishValueType]
        public struct AuthorityListItemState
        {
            public RishString title;
            public bool isExpanded;
            public bool localPlayerHasPromotePermissions;
            public int availableRankCount;
        }
    }
}