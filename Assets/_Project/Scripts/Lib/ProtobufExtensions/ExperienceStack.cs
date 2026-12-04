using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class ExperienceStack
    {
        public static int MaxLevel = 125;
        private static readonly int LevelOneExperience = 52;

        private const int Multiplier = 10;

        public ExperienceStack(SkillDesc skill, int quantity)
        {
            SkillId = skill.Id;
            Quantity = quantity;
        }

        private static float GrowthRate => Mathf.Pow(2f, 0.158f);

        public SkillDesc Skill => SkillDesc.Get(SkillId);

        public int Level => LevelForExperience(Quantity);
        public int CurrentExperience => Quantity - ExperienceForLevel(Level);
        public int NextTarget => ExperienceUntilNextLevel(Level);

        public float CurrentLevelProgress => (Quantity - ExperienceForLevel(Level)) / (float)ExperienceUntilNextLevel(Level);

        public static int ExperienceForLevel(int level)
        {
            if (level > MaxLevel)
            {
                return -1;
            }

            return Mathf.FloorToInt(LevelOneExperience *
                                    ((Mathf.Pow(GrowthRate, level) - GrowthRate) / (GrowthRate * GrowthRate - GrowthRate))) * Multiplier;
        }

        public static int ExperienceUntilNextLevel(int level)
        {
            if (level >= MaxLevel)
            {
                return -1;
            }

            return ExperienceForLevel(level + 1) - ExperienceForLevel(level);
        }

        // TODO: The performance of this is not good. Tyler has verified via profiling.
        // Doesn't have a huge impact though.
        public static int LevelForExperience(int experience)
        {
            var level = 1;
            while (true)
            {
                if (experience < ExperienceForLevel(level + 1) || level == MaxLevel)
                {
                    break;
                }

                level += 1;
            }

            return level;
        }

        public static float TimeDepreciationFactor(int level)
        {
            return Mathf.Min(1 / (0.05f * level / 5.0f + 0.95f), 1);
        }
    }
}