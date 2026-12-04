using System;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public partial class Crafting
    {
        [Serializable]
        public class ExpPerProgress : ExperiencePerProgress<Crafting>
        {
            public override int CalculateTier(Crafting recipe)
            {
                if (recipe.output == null || recipe.output.Count == 0)
                {
                    return -1;
                }
                if (recipe.isPassive)
                {
                    return -1;
                }

                var firstOutput = recipe.output[0];
                if (firstOutput.type == ItemType.Item && firstOutput.item != null)
                {
                    return firstOutput.item.tier;
                }
                if (firstOutput.type == ItemType.Cargo && firstOutput.cargo != null)
                {
                    return firstOutput.cargo.tier;
                }

                return -1;
            }

            public override float CalculateDefaultExp(int tier)
            {
                return tier switch
                {
                    1 => 2.0f,
                    2 => 2.3f,
                    3 => 2.645f,
                    4 => 3.04125f,
                    5 => 3.4975f,
                    6 => 4.022812f,
                    _ => 0.0f,
                };
            }
        }
    }
}