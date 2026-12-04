using UnityEngine;
using BitCraft.Spacetime;
using System.Collections.Generic;
using System.Linq;

public class YieldCalculator
{
    public static float GetYield(float playerLevel, float desiredSkill)
    {
        if (playerLevel < desiredSkill)
        {
            return 0f;
        }
        return 1f;
        /*
        //should be between range [-ExperienceStack.MaxLevel, ExperienceStack.MaxLevel]
        var skillDelta = playerLevel - desiredSkill;
        if (skillDelta < -ExperienceStack.MaxLevel || skillDelta > ExperienceStack.MaxLevel)
        {
            Debug.LogError($"Invalid skill delta. PlayerSkill {playerLevel} - DesiredSkill: {desiredSkill}");
            return 0;
        }

        return CalculateYield(skillDelta);
        */
    }

    public static float GetYield(LevelRequirement levelRequirement, IEnumerable<ExperienceStack> playerExperiences)
    {
        int playerLevel;
        if (levelRequirement.SkillId == (int)SkillType.Any)
        {
            playerLevel = playerExperiences.Max(exp => exp.Level);
        }
        else
        {
            playerLevel = playerExperiences.Where(exp => exp.Skill.Id == levelRequirement.SkillId)
                .Select(exp => exp.Level).FirstOrDefault();
        }

        return GetYield(playerLevel, levelRequirement.Level);
    }
}