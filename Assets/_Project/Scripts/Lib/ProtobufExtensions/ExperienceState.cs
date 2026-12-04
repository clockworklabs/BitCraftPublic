using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class ExperienceState
    {
        public static ExperienceState Get(ulong entityId) => SpacetimeService.conn.Db.ExperienceState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ExperienceState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public ExperienceStack GetBestSkill()
        {
            return GetBestSkill(ExperienceStacks);
        }

        public static ExperienceStack GetBestSkill(List<ExperienceStack> experienceStacks)
        {
            var bestSkillIdx = 1;   // First skill is "ANY", skip.
            for (int i = 2, n = experienceStacks.Count; i < n; i++)
            {
                if (experienceStacks[i].Level > experienceStacks[bestSkillIdx].Level)
                {
                    bestSkillIdx = i;
                }
            }
            var bestSkill = experienceStacks[bestSkillIdx];
            return bestSkill;

        }
    }
}