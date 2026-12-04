using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public struct QuestData
        {
            public int Id;
            public QuestStatus State;
            public bool IsRecommended;
            public bool IsTracked;
        }

        public struct GroupData
        {
            public string Name;
            public string Icon;
            public int AvailableCount;
        }

        public partial class Content : RishElement<ContentProps, ContentState>, IPropsListener, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.QuestChainState.OnInsert += QuestChainStateOnInsert;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainStateOnUpdate;
                SpacetimeService.conn.Db.QuestChainState.OnDelete += QuestChainStateOnDelete;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceStateOnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryStateOnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.QuestChainState.OnInsert -= QuestChainStateOnInsert;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate -= QuestChainStateOnUpdate;
                SpacetimeService.conn.Db.QuestChainState.OnDelete -= QuestChainStateOnDelete;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceStateOnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryStateOnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.selectedQuestId != 0)
                {
                    var questState = GetQuestStatus(Props.selectedQuestId);
                    var tab = questState switch
                    {
                        QuestStatus.Locked => Tabs.Locked,
                        QuestStatus.NotStarted => Tabs.Available,
                        QuestStatus.Untracked => Tabs.Available,
                        QuestStatus.Tracked => Tabs.Available,
                        QuestStatus.TurnIn => Tabs.Available,
                        QuestStatus.Completed => Tabs.Completed,
                        _ => throw new ArgumentOutOfRangeException()
                    };
                    SetTab(tab);
                    SetSelectedQuestId(Props.selectedQuestId);
                }

                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return HStack.Create(
                    gap: 3,
                    className: "questlog-content",
                    children: new Children
                    {
                        SearchAndFilter.Create(
                            searchFilter: State.searchFilter,
                            onGroupSelected: Sappy.OnGroupSelected,
                            onSearchFieldChanged: Sappy.OnSearchFieldChanged,
                            groupData: State.groupData),
                        FlexibleRTL.Create(context: UIContext.Modal, vertical: true),
                        QuestListPanel.Create(
                            tab: State.tab,
                            questData: State.questData,
                            selectedQuestId: State.selectedQuestId,
                            onQuestSelected: Sappy.OnQuestSelected,
                            onTabSelected: Sappy.OnTabSelected),
                        QuestDetailsPanel.Create(
                            selectedQuestId: State.selectedQuestId,
                            questState: State.selectedQuestStatus)
                    }
                );
            }

            [SapTarget]
            private void OnQuestSelected(int questId)
            {
                if (questId != State.selectedQuestId)
                {
                    SetSearchFilter(default);
                }

                SetSelectedQuestId(questId);
                Setup();
            }

            [SapTarget]
            private void OnGroupSelected(RishString groupName)
            {
                SetGroupFilter(groupName);
                Setup();
                OnTabSelected(State.firstTabWithItems ?? Tabs.Available);
            }

            [SapTarget]
            private void OnSearchFieldChanged(RishString searchFilter)
            {
                SetSearchFilter(searchFilter);
                Setup();
                OnTabSelected(State.firstTabWithItems ?? Tabs.Available);
            }

            [SapTarget]
            private void OnTabSelected(Tabs tab)
            {
                SetTab(tab);
                Setup();
            }

            private void QuestChainStateOnUpdate(EventContext context, QuestChainState oldrow, QuestChainState newrow)
            {
                Setup();
            }

            private void QuestChainStateOnInsert(EventContext context, QuestChainState row)
            {
                Setup();
            }

            private void QuestChainStateOnDelete(EventContext context, QuestChainState row)
            {
                Setup();
            }

            private void ExperienceStateOnUpdate(EventContext context, ExperienceState oldrow, ExperienceState newrow)
            {
                if (newrow.EntityId == Player.LocalEntityId)
                {
                    Setup();
                }
            }

            private void InventoryStateOnUpdate(EventContext context, InventoryState oldrow, InventoryState newrow)
            {
                if (oldrow.OwnerEntityId == Player.LocalEntityId || newrow.OwnerEntityId == Player.LocalEntityId)
                {
                    Setup();
                }
            }

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    Tabs? firstTabWithItems = null;

                    var questData = new RishList<QuestData>();
                    var selectedQuestStatus = default(QuestStatus);
                    var groupAvailableCounts = new Dictionary<string, int>();
                    var totalAvailableQuests = 0;
                    var visibleQuests = new List<(QuestChainDesc Desc, QuestChain Quest, QuestStatus Status)>();
                    var trackedQuestIds = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                        .Filter(Player.LocalEntityId)
                        .Where(state => state.Tracked && !state.Completed)
                        .Select(state => state.QuestChainDescId)
                        .ToHashSet();

                    foreach (var questDesc in SpacetimeService.conn.Db.QuestChainDesc.Iter())
                    {
                        if (!QuestChainManager.Registry.QuestChains.TryGetValue(questDesc.Id, out var quest))
                        {
                            continue;
                        }

                        if (questDesc.IsHint)
                        {
                            continue;
                        }

                        var status = questDesc.GetStatus();
                        if (questDesc.Id == State.selectedQuestId)
                        {
                            selectedQuestStatus = status;
                        }

                        if (questDesc.Unstartable && status is QuestStatus.Locked or QuestStatus.NotStarted)
                        {
                            continue;
                        }

                        if (questDesc.IsSecret && status is QuestStatus.Locked)
                        {
                            continue;
                        }

                        visibleQuests.Add((questDesc, quest, status));
                    }

                    // Choose globally before applying search, category, or tab filters.
                    var recommendedPriority = visibleQuests
                        .Where(entry => entry.Desc.RecommendedPriority > 0
                                        && QuestBelongsOnTab(entry.Status, Tabs.Available))
                        .Select(entry => entry.Desc.RecommendedPriority)
                        .DefaultIfEmpty(0u)
                        .Min();

                    foreach (var (questDesc, quest, status) in visibleQuests)
                    {
                        // Count quests for each group.
                        if (QuestBelongsOnTab(status, Tabs.Available))
                        {
                            totalAvailableQuests++;
                            var groupName = quest.questGroup.obj?.groupName ?? "";
                            groupAvailableCounts.TryGetValue(groupName, out var count);
                            groupAvailableCounts[groupName] = count + 1;
                        }

                        if (!State.groupFilter.IsEmpty && (quest.questGroup.obj == null ||
                                                           quest.questGroup.obj.groupName != State.groupFilter))
                        {
                            continue;
                        }

                        if (!State.searchFilter.IsEmpty
                            && !LocalizedSearch.Matches(quest.QuestChainName, State.searchFilter)
                            && !RewardSearchMatch(quest.rewards)
                            && !RewardSearchMatch(quest.implicitRewards))
                        {
                            continue;
                        }

                        if (QuestBelongsOnTab(status, State.tab))
                        {
                            questData.Add(new QuestData
                            {
                                Id = questDesc.Id,
                                State = status,
                                IsRecommended = recommendedPriority > 0
                                                && questDesc.RecommendedPriority == recommendedPriority
                                                && QuestBelongsOnTab(status, Tabs.Available),
                                IsTracked = trackedQuestIds.Contains(questDesc.Id),
                            });
                        }

                        if (QuestBelongsOnTab(status, Tabs.Available))
                        {
                            firstTabWithItems = Tabs.Available;
                        }

                        if (firstTabWithItems is null or Tabs.Completed && QuestBelongsOnTab(status, Tabs.Locked))
                        {
                            firstTabWithItems = Tabs.Locked;
                        }

                        if (firstTabWithItems is null && QuestBelongsOnTab(status, Tabs.Completed))
                        {
                            firstTabWithItems = Tabs.Completed;
                        }
                    }

                    // Re-order list by distance for the locked tab.
                    if (State.tab == Tabs.Locked)
                    {
                        questData = questData.OrderBy(data =>
                        {
                            if (QuestChainManager.Registry.QuestChains.TryGetValue(data.Id, out var chain))
                            {
                                return chain.GetDistanceToMeetingRequirements();
                            }

                            return 0;
                        }).ToList();
                    }

                    // Setup Group data
                    var groupData = new RishList<GroupData>();
                    groupData.Add(new GroupData { Name = "All Quests", Icon = BasicIcons.Grid, AvailableCount = totalAvailableQuests });
                    foreach (var group in QuestChainManager.Registry.QuestGroups)
                    {
                        var count = groupAvailableCounts.GetValueOrDefault(group.name, 0);
                        groupData.Add(new GroupData { Name = group.name, Icon = group.icon.ToString(), AvailableCount = count });
                    }
                    SetGroupData(groupData);

                    SetQuestData(questData);
                    SetSelectedQuestStatus(selectedQuestStatus);
                    SetFirstTabWithItems(firstTabWithItems);
                }
            }

            private bool QuestBelongsOnTab(QuestStatus status, Tabs tab)
            {
                switch (tab)
                {
                    case Tabs.Available:
                        return status
                            is QuestStatus.TurnIn
                            or QuestStatus.Untracked
                            or QuestStatus.NotStarted
                            or QuestStatus.Tracked;

                    case Tabs.Locked: return status is QuestStatus.Locked;

                    case Tabs.Completed: return status is QuestStatus.Completed;

                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private bool RewardSearchMatch(List<QuestChainReward> rewards)
            {
                if (rewards == null)
                {
                    return false;
                }
                foreach (var reward in rewards)
                {
                    if (reward.SearchTermMatch(State.searchFilter))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public int selectedQuestId;
            public float externalNavigationTimestamp;
        }

        [RishValueType]
        public struct ContentState
        {
            public Tabs tab;
            public int selectedQuestId;
            public QuestStatus selectedQuestStatus;
            public RishString groupFilter;
            public RishString searchFilter;
            public RishList<QuestData> questData;
            public RishList<GroupData> groupData;
            public Tabs? firstTabWithItems;
        }
    }
}