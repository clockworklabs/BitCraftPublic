using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class AchievementsOverviewTab : RishElement<NoProps, AchievementsOverviewTabState>, IMountingListener
    {
        private List<KnowledgeEntry> ReadyToClaim { get; } = new();
        private List<KnowledgeEntry> Recommended { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += OnAchievementsUpdate;

            Setup(KnowledgeAchievementState.Get(Player.LocalEntityId));
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= OnAchievementsUpdate;
        }

        protected override Element Render()
        {
            if (State.readyToClaim.Count <= 0 && State.recommended.Count <= 0)
            {
                return H5.Create(text: "No achievements in this category.");
            }

            var readyToClaim = new Children();
            foreach (var id in State.readyToClaim)
            {
                readyToClaim.Add(AchievementItem.Create(key: (ulong)id, id: id));
            }

            var recommended = new Children();
            foreach (var id in State.recommended)
            {
                recommended.Add(AchievementItem.Create(key: (ulong)id, id: id));
            }

            return VScrollView.Create(
                className: "flex-grow-1",
                gap: 2,
                children: new Children
                {
                    readyToClaim.IsValid ? HStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            "py-2",
                            "mb-1"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Icon.Create(size: 3, symbol: BasicIcons.Check),
                            H4.Create(text: "Ready to Claim")
                        }) : Element.Null,
                    readyToClaim,
                    recommended.IsValid ? HStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            "py-2",
                            readyToClaim.IsValid ? "my-1" : "mb-1"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Icon.Create(size: 3, symbol: BasicIcons.Pentagram),
                            H4.Create(text: "Recommended")
                        }) : Element.Null,
                    recommended
                });
        }

        private void OnAchievementsUpdate(EventContext dbEvent, KnowledgeAchievementState oldValue, KnowledgeAchievementState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Setup(newValue);
        }

        private void Setup(KnowledgeAchievementState achievementsState)
        {
            if (achievementsState == null)
            {
                SetReadyToClaim(RishList<int>.Null);
                return;
            }

            ReadyToClaim.Clear();
            Recommended.Clear();
            foreach (var entry in achievementsState.Entries)
            {
                if (!AchievementDesc.TryGet(entry.Id, out var achievement) || entry.State is KnowledgeState.Acquired)
                {
                    continue;
                }

                if (achievement.GetCompletion() >= 1)
                {
                    ReadyToClaim.Add(entry);
                }
                else
                {
                    Recommended.Add(entry);
                }
            }
            ReadyToClaim.Sort();
            Recommended.Sort();

            using (ManagedContext.New())
            {
                var readyToClaim = new RishList<int>();
                foreach (var achievement in ReadyToClaim)
                {
                    readyToClaim.Add(achievement.Id);
                }

                SetReadyToClaim(readyToClaim);

                var recommended = new RishList<int>();
                foreach (var achievement in Recommended)
                {
                    recommended.Add(achievement.Id);
                    if (recommended.Count >= ParametersDesc.Values.RecommendedAchievements)
                    {
                        break;
                    }
                }

                SetRecommended(recommended);
            }
        }
    }

    [RishValueType]
    public struct AchievementsOverviewTabState
    {
        public RishList<int> readyToClaim;
        public RishList<int> recommended;

        public int Count => readyToClaim.Count + recommended.Count;
    }
}