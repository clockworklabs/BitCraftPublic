using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class AchievementsDiscoveriesTab : RishElement<NoProps, AchievementsDiscoveriesTabState>, IMountingListener
    {
        private List<AchievementDesc> Achievements { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            Setup();
        }
        void IMountingListener.ElementWillUnmount() { }

        protected override Element Render()
        {
            if (State.achievements.Count <= 0)
            {
                return H5.Create(text: "No achievements in this category.");
            }

            var children = new Children();
            foreach (var id in State.achievements)
            {
                children.Add(AchievementItem.Create(key: (ulong)id, id: id));
            }

            return VScrollView.Create(className: "flex-grow-1", gap: 2, children: children);
        }

        private void Setup()
        {
            Achievements.Clear();
            foreach (var entry in AchievementDesc.Enumerator)
            {
                Achievements.Add(entry);
            }
            Achievements.Sort();

            using (ManagedContext.New())
            {
                var achievements = new RishList<int>();
                foreach (var achievement in Achievements)
                {
                    if (achievement.IsSkillBased()) continue;
                    achievements.Add(achievement.Id);
                }

                SetAchievements(achievements);
            }
        }
    }

    [RishValueType]
    public struct AchievementsDiscoveriesTabState
    {
        public RishList<int> achievements;
    }
}