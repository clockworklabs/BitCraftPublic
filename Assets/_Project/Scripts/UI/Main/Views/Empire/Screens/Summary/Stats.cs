using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class Stats : RishElement<StatsProps, StatsState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireRankState.OnInsert += EmpireRankState_OnInsert;
                SpacetimeService.global.Db.EmpireRankState.OnDelete += EmpireRankState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeState.OnInsert += EmpireNodeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeState.OnDelete += EmpireNodeState_OnDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnInsert += EmpireSettlementState_OnInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnDelete += EmpireSettlementState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert += EmpireNodeSiegeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete += EmpireNodeSiegeState_OnDelete;
                SpacetimeService.global.Db.EmpireChunkState.OnInsert += EmpireChunkState_OnInsert;
                SpacetimeService.global.Db.EmpireChunkState.OnUpdate += EmpireChunkState_OnUpdate;
                SpacetimeService.global.Db.EmpireChunkState.OnDelete += EmpireChunkState_OnDelete;
                ContributionsState.OnContributionsUpdate += SetupContributions;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireRankState.OnInsert -= EmpireRankState_OnInsert;
                SpacetimeService.global.Db.EmpireRankState.OnDelete -= EmpireRankState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeState.OnInsert -= EmpireNodeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeState.OnDelete -= EmpireNodeState_OnDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnInsert -= EmpireSettlementState_OnInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnDelete -= EmpireSettlementState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert -= EmpireNodeSiegeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete -= EmpireNodeSiegeState_OnDelete;
                SpacetimeService.global.Db.EmpireChunkState.OnInsert -= EmpireChunkState_OnInsert;
                SpacetimeService.global.Db.EmpireChunkState.OnUpdate -= EmpireChunkState_OnUpdate;
                SpacetimeService.global.Db.EmpireChunkState.OnDelete -= EmpireChunkState_OnDelete;
                ContributionsState.OnContributionsUpdate -= SetupContributions;
            }

            protected override Element Render() => HStack.Create(
                gap: 3,
                children: new Children
                {
                    SimpleContainer.Create(
                        className: new ClassName
                        {
                            "p-4",
                            "flex-basis-33"
                        },
                        content: VStack.Create(
                            gap: 4,
                            children: new Children
                            {
                                H4.Create(text: "Authorities"),
                                VStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        StatContent.Create(
                                            icon: BasicIcons.Authority,
                                            label: "Authorities",
                                            text: State.authorities.ToString()
                                        ),
                                        StatContent.Create(
                                            icon: BasicIcons.Rank,
                                            label: "Ranks",
                                            text: State.ranks.ToString())
                                    }),
                            })),
                    SimpleContainer.Create(
                        className: new ClassName
                        {
                            "p-4",
                            "flex-basis-33"
                        },
                        content: VStack.Create(
                            gap: 4,
                            children: new Children
                            {
                                H4.Create(text: "Contributions"),
                                VStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        StatContent.Create(
                                            icon: BasicIcons.Gem,
                                            label: "Today",
                                            text: State.dayContributions.ToString()
                                        ),
                                        StatContent.Create(
                                            icon: BasicIcons.Gem,
                                            label: "This week",
                                            text: State.weekContributions.ToString()
                                        ),
                                        StatContent.Create(
                                            icon: BasicIcons.Gem,
                                            label: "This month",
                                            text: State.monthContributions.ToString()
                                        )
                                    }),
                            })),
                    SimpleContainer.Create(
                        className: new ClassName
                        {
                            "p-4",
                            "flex-basis-33"
                        },
                        content: VStack.Create(
                            gap: 4,
                            children: new Children
                            {
                                H4.Create(text: "Nodes"),
                                VStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        StatContent.Create(
                                            icon: BasicIcons.Claim,
                                            label: "Settlements",
                                            text: State.settlements.ToString()),
                                        StatContent.Create(
                                            icon: BasicIcons.Watchtower,
                                            label: "Watchtowers",
                                            text: State.watchTowers.ToString()),
                                        StatContent.Create(
                                            icon: BasicIcons.CrossSwords,
                                            label: "Disputes",
                                            text: State.disputes.ToString()),
                                        StatContent.Create(
                                            icon: BasicIcons.Hexagon,
                                            label: "Territory Size",
                                            text: State.territorySize.ToString()),
                                    }),
                            })),
                });

            private void InitState()
            {
                SetAuthorities(SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(Props.empireEntityId).Count(x => x.IsAuthority));
                SetRanks(SpacetimeService.global.Db.EmpireRankState.EmpireEntityId.Filter(Props.empireEntityId).Count());
                SetupContributions();
                SetSettlements(SpacetimeService.global.Db.EmpireSettlementState.EmpireEntityId.Filter(Props.empireEntityId).Count());
                SetWatchTowers(SpacetimeService.global.Db.EmpireNodeState.EmpireEntityId.Filter(Props.empireEntityId).Count());
                SetDisputes(SpacetimeService.global.Db.EmpireNodeSiegeState.EmpireEntityId.Filter(Props.empireEntityId).Count());
                SetTerritorySize(SpacetimeService.global.Db.EmpireChunkState.EmpireEntityId.Filter(Props.empireEntityId).Count());
            }

            private void SetupContributions()
            {
                var dayContributions = 0;
                var weekContributions = 0;
                var monthContributions = 0;

                for (var i = 0; i < ContributionsState.GetContributionsCount(); i++)
                {
                    var contribution = ContributionsState.GetContribution(i);
                    var contributionDateTime = DateTimeOffset.FromUnixTimeMilliseconds(contribution.timestamp).DateTime;

                    if (IsToday(contributionDateTime))
                    {
                        dayContributions += contribution.donations;
                        weekContributions += contribution.donations;
                        monthContributions += contribution.donations;
                    }
                    else if (IsThisWeek(contributionDateTime))
                    {
                        weekContributions += contribution.donations;
                        monthContributions += contribution.donations;
                    }
                    else if (IsThisMonth(contributionDateTime))
                    {
                        monthContributions += contribution.donations;
                    }
                }

                SetDayContributions(dayContributions);
                SetWeekContributions(weekContributions);
                SetMonthContributions(monthContributions);
            }

            private static bool IsToday(DateTime date) => date.Date == DateTime.Today;

            private static bool IsThisWeek(DateTime date)
            {
                var currentDate = DateTime.Today;
                var diff = currentDate.DayOfWeek - DayOfWeek.Monday; // Assuming Monday is the first day of the week
                var startOfWeek = currentDate.AddDays(-diff).Date;
                var endOfWeek = startOfWeek.AddDays(7).Date;

                return date >= startOfWeek && date < endOfWeek;
            }

            private static bool IsThisMonth(DateTime date)
            {
                var currentDate = DateTime.Today;

                return date.Year == currentDate.Year && date.Month == currentDate.Month;
            }

            private void EmpirePlayerDataState_OnInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EmpireEntityId == Props.empireEntityId && insertedValue.IsAuthority)
                {
                    SetAuthorities(State.authorities + 1);
                }
            }

            private void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                var wasAuthority = oldValue.EmpireEntityId == Props.empireEntityId && oldValue.IsAuthority;
                var isAuthority = newValue.EmpireEntityId == Props.empireEntityId && newValue.IsAuthority;

                if (!wasAuthority && isAuthority)
                {
                    SetAuthorities(State.authorities + 1);
                }
                else if (wasAuthority && !isAuthority)
                {
                    SetAuthorities(State.authorities - 1);
                }
            }

            private void EmpirePlayerDataState_OnDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EmpireEntityId == Props.empireEntityId && deletedValue.IsAuthority)
                {
                    SetAuthorities(State.authorities - 1);
                }
            }

            private void EmpireRankState_OnInsert(Global.EventContext dbEvent, Global.EmpireRankState insertedValue)
            {
                if (insertedValue.EmpireEntityId == Props.empireEntityId)
                {
                    SetRanks(State.ranks + 1);
                }
            }

            private void EmpireRankState_OnDelete(Global.EventContext dbEvent, Global.EmpireRankState deletedValue)
            {
                if (deletedValue.EmpireEntityId == Props.empireEntityId)
                {
                    SetRanks(State.ranks - 1);
                }
            }

            private void EmpireNodeState_OnInsert(Global.EventContext dbEvent, Global.EmpireNodeState insertedValue)
            {
                if (insertedValue.EmpireEntityId != Props.empireEntityId)
                {
                    return;
                }

                SetWatchTowers(State.watchTowers + 1);
            }

            private void EmpireNodeState_OnDelete(Global.EventContext dbEvent, Global.EmpireNodeState deletedValue)
            {
                if (deletedValue.EmpireEntityId != Props.empireEntityId)
                {
                    return;
                }

                SetWatchTowers(State.watchTowers - 1);
            }

            private void EmpireSettlementState_OnInsert(Global.EventContext dbEvent, Global.EmpireSettlementState insertedValue)
            {
                if (insertedValue.EmpireEntityId != Props.empireEntityId)
                {
                    return;
                }

                SetSettlements(State.settlements + 1);
            }

            private void EmpireSettlementState_OnDelete(Global.EventContext dbEvent, Global.EmpireSettlementState deletedValue)
            {
                if (deletedValue.EmpireEntityId != Props.empireEntityId)
                {
                    return;
                }

                SetSettlements(State.settlements - 1);
            }

            private void EmpireNodeSiegeState_OnInsert(Global.EventContext dbEvent, Global.EmpireNodeSiegeState insertedValue)
            {
                if (insertedValue.EmpireEntityId == Props.empireEntityId)
                {
                    SetDisputes(State.disputes + 1);
                }
            }

            private void EmpireNodeSiegeState_OnDelete(Global.EventContext dbEvent, Global.EmpireNodeSiegeState deletedValue)
            {
                if (deletedValue.EmpireEntityId == Props.empireEntityId)
                {
                    SetDisputes(State.disputes - 1);
                }
            }

            private void EmpireChunkState_OnInsert(Global.EventContext dbEvent, Global.EmpireChunkState insertedValue)
            {
                if (insertedValue.IsOwnedExclusively(Props.empireEntityId))
                {
                    SetTerritorySize(State.territorySize + 1);
                }
            }

            private void EmpireChunkState_OnUpdate(Global.EventContext dbEvent, Global.EmpireChunkState oldValue, Global.EmpireChunkState newValue)
            {
                var wasOccupied = oldValue.IsOwnedExclusively(Props.empireEntityId);
                var isOccupied = newValue.IsOwnedExclusively(Props.empireEntityId);

                if (!wasOccupied && isOccupied)
                {
                    SetTerritorySize(State.territorySize + 1);
                }
                else if (wasOccupied && !isOccupied)
                {
                    SetTerritorySize(State.territorySize - 1);
                }
            }

            private void EmpireChunkState_OnDelete(Global.EventContext dbEvent, Global.EmpireChunkState deletedValue)
            {
                if (deletedValue.IsOwnedExclusively(Props.empireEntityId))
                {
                    SetTerritorySize(State.territorySize - 1);
                }
            }
        }

        [RishValueType]
        public struct StatsProps
        {
            public ulong empireEntityId;
        }

        [RishValueType]
        public struct StatsState
        {
            public int authorities;
            public int ranks;
            public int dayContributions;
            public int weekContributions;
            public int monthContributions;
            public int settlements;
            public int watchTowers;
            public int disputes;
            public int territorySize;
        }

        private partial class StatContent : RishElement<StatContentProps>
        {
            protected override Element Render() => HStack.Create(
                className: "align-items-center",
                gap: 2,
                children: new Children
                {
                    BadgeLabel.Create(
                        badge: Props.icon,
                        label: Props.label),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    H6.Create(text: Props.text)
                });
        }

        [RishValueType]
        public struct StatContentProps
        {
            public RishString icon;
            public RishString label;
            public RishString text;
        }
    }
}