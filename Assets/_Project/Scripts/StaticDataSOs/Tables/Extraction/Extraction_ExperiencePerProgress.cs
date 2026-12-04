using System;

namespace BitCraft.StaticData
{
    public partial class Extraction
    {
        [Serializable]
        public class ExpPerProgress : ExperiencePerProgress<Extraction>
        {
            public override int CalculateTier(Extraction recipe)
            {
                var resource = recipe.target.type == Target.Type.Resource ? recipe.target.resource : null;
                if (resource != null && resource.maxHealth <= 1) // Doors, notes etc. have health = 1.
                {
                    resource = null;
                }
                return resource != null ? resource.tier : -1;
            }

            public override float CalculateDefaultExp(int tier)
            {
                return tier switch
                {
                    1 => 1.5f,
                    2 => 1.725f,
                    3 => 1.98f,
                    4 => 2.28f,
                    5 => 2.62f,
                    6 => 3.02f,
                    _ => 0.0f,
                };
            }
        }
    }
}