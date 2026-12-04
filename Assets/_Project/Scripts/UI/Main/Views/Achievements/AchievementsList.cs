using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class AchievementsList : RishElement<AchievementsListProps, AchievementsListState>, IPropsListener
    {
        private List<AchievementDesc> Achievements { get; } = new();

        void IPropsListener.PropsDidChange()
        {
            Setup();
        }

        void IPropsListener.PropsWillChange() { }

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
            if (!SkillDesc.TryGet(Props.skillId, out _))
            {
                SetAchievements(RishList<int>.Null);
                return;
            }

            Achievements.Clear();
            foreach (var entry in AchievementDesc.Enumerator)
            {
                if (entry.SkillId != Props.skillId)
                {
                    continue;
                }

                Achievements.Add(entry);
            }

            Achievements.Sort();

            using (ManagedContext.New())
            {
                var achievements = new RishList<int>();
                foreach (var achievement in Achievements)
                {
                    achievements.Add(achievement.Id);
                }

                SetAchievements(achievements);
            }
        }
    }

    [RishValueType]
    public struct AchievementsListProps
    {
        public int skillId;
    }

    [RishValueType]
    public struct AchievementsListState
    {
        public RishList<int> achievements;
    }
}