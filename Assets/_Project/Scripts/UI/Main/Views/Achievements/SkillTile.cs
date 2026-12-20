using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SkillTile : RishElement<SkillTileProps, SkillTileState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += OnAchievementsUpdate;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= OnAchievementsUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupTotalPoints();
            SetupAcquiredPoints(KnowledgeAchievementState.Get(Player.LocalEntityId));
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var skill = SkillDesc.Get(Props.id);

            return LargeTile.Create(
                children: new Children
                {
                    Icon.Create(
                        size: 6,
                        symbol: skill.IconAssetName),
                    H6.Create(text: skill.Name),
                    IconLabel.Create(
                        icon: BasicIcons.Chalice,
                        label: $"{{0}}/{{1}}|~{State.acquiredPoints}|~{State.totalPoints}")
                },
                action: OnAction);
        }

        private void OnAction() => Props.action?.Invoke(Props.id);

        private void OnAchievementsUpdate(EventContext dbEvent, KnowledgeAchievementState oldValue, KnowledgeAchievementState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupAcquiredPoints(newValue);
        }

        private void SetupTotalPoints()
        {
            var totalPoints = 0;
            foreach (var achievement in AchievementDesc.Enumerator)
            {
                if (achievement.SkillId != Props.id)
                {
                    continue;
                }

                totalPoints += achievement.PointsReward;
            }

            SetTotalPoints(totalPoints);
        }

        private void SetupAcquiredPoints(KnowledgeAchievementState achievementsState)
        {
            var acquiredPoints = 0;
            foreach (var entry in achievementsState.Entries)
            {
                if (entry.State != KnowledgeState.Acquired || !AchievementDesc.TryGet(entry.Id, out var achievement) || achievement.SkillId != Props.id)
                {
                    continue;
                }

                acquiredPoints += achievement.PointsReward;
            }

            SetAcquiredPoints(acquiredPoints);
        }
    }

    [RishValueType]
    public struct SkillTileProps
    {
        public int id;

        [IgnoreComparison]
        public Action<int> action;
    }

    [RishValueType]
    public struct SkillTileState
    {
        public int acquiredPoints;
        public int totalPoints;
    }
}