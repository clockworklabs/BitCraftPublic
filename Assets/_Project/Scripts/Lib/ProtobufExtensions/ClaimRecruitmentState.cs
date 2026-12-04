using System.Linq;
using System;
using BitCraft;

namespace BitCraft.Spacetime
{
    public partial class ClaimRecruitmentState
    {
        public static ClaimRecruitmentState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.ClaimRecruitmentState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ClaimRecruitmentState result)
        {
            result = SpacetimeService.conn.Db.ClaimRecruitmentState.EntityId.Find(EntityId);
            return result != null;
        }

        public ClaimRecruitmentState Clone()
        {
            return new ClaimRecruitmentState()
            {
                EntityId = EntityId,
                ClaimEntityId = ClaimEntityId,
                RequiredApproval = RequiredApproval,
                RequiredSkillId = RequiredSkillId,
                RequiredSkillLevel = RequiredSkillLevel,
                RemainingStock = RemainingStock,
            };
        }

        public bool MeetsRequirements()
        {
            var req = new LevelRequirement { Level = RequiredSkillLevel, SkillId = RequiredSkillId };
            return RecipeUtils.MeetsLevelRequirement(req, Player.Local.Experience.ExperienceStacks);
        }
    }
}

