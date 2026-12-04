using System;

namespace BitCraft.Spacetime
{
    public partial class KnowledgeEntry : IComparable<KnowledgeEntry>
    {
        public int CompareTo(KnowledgeEntry other)
        {
            if (other == null)
            {
                return -1;
            }

            var state = (int)State;
            var otherState = (int)other.State;
            if (state != otherState)
            {
                return state.CompareTo(otherState);
            }

            if (!AchievementDesc.TryGet(Id, out var achievement))
            {
                return 1;
            }
            if (!AchievementDesc.TryGet(other.Id, out var otherAchievement))
            {
                return -1;
            }

            return achievement.CompareTo(otherAchievement);
        }


    }
}