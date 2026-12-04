namespace BitCraft.Spacetime
{
    public partial class KnowledgeAchievementState
    {
        public static KnowledgeAchievementState Get(ulong entityId) => SpacetimeService.conn.Db.KnowledgeAchievementState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out KnowledgeAchievementState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public int GetTotalAchievementPoints()
        {
            var totalPoints = 0;
            foreach (var entry in Entries)
            {
                if (entry.State != KnowledgeState.Acquired || !AchievementDesc.TryGet(entry.Id, out var achievement))
                {
                    continue;
                }

                totalPoints += achievement.PointsReward;
            }

            return totalPoints;
        }
    }
}