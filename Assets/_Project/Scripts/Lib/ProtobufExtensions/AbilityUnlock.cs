using System;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class AbilityUnlockDesc
    {
        public static bool Evaluate(AbilityType abilityData, out string error)
        {
            AbilityTypeEnum abilityEnum = abilityData;
            foreach (var ability in SpacetimeService.conn.Db.AbilityUnlockDesc.AbilityTypeEnum.Filter((int)abilityEnum))
            {
                if (ability.AbilityData == null || abilityData == ability.AbilityData)
                {
                    if (!ability.EvaluateSelf(abilityData, out error))
                    {
                        return false;
                    }
                }
            }
            error = null;
            return true;
        }
        private bool EvaluateSelf(AbilityType abilityData, out string error)
        {
            error = null;

            // Validate that the ability is not blocked by another knowledge
            foreach (var knowledge in BlockingKnowledges)
            {
                if (Discovery.AcquiredSecondaryKnowledge(knowledge))
                {
                    error = "This ability is no longer available to you";
                    return false;
                }
            }

            if (RequiredClaimTechId != 0)
            {
                var foundTech = false;
                foreach (var claimMember in SpacetimeService.conn.Db.ClaimMemberState.PlayerEntityId.Filter(Player.LocalEntityId))
                {
                    var claimTech = ClaimTechState.Get(claimMember.ClaimEntityId);
                    if (claimTech != null)
                    {
                        foundTech |= claimTech.HasResearched(RequiredClaimTechId);
                    }
                }
                if (!foundTech)
                {
                    error = "You are missing the claim tech to perform this ability";
                    return false;
                }
            }

            foreach (var requiredKnowledgeId in RequiredKnowledges)
            {
                if (!Discovery.AcquiredSecondaryKnowledge(requiredKnowledgeId))
                {
                    error = "You don't have the knowledge required to perform this ability";
                    return false;
                }
            }

            var experienceState = ExperienceState.Get(Player.LocalEntityId);
            foreach (var requirement in LevelRequirements)
            {
                if (experienceState.ExperienceStacks.FirstOrDefault(exp => exp.SkillId == requirement.SkillId).Level < requirement.Level)
                {
                    error = "Your skill level is too low to perform this ability";
                    return false;
                }
            }

            return true;
        }
    }
}