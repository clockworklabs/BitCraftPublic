using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class TerraformRecipeDesc
    {
        private static short MaxDifference;

        public static IEnumerable<TerraformRecipeDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.TerraformRecipeDesc.Iter();
            }
        }

        public static void Init()
        {
            MaxDifference = Enumerator.Select(r => r.Difference).Max();
        }

        public static TerraformRecipeDesc GetRecipeByDistance(short heightDifference)
        {
            heightDifference = (short)Mathf.Min(Mathf.Abs(heightDifference), MaxDifference);

            return SpacetimeService.conn.Db.TerraformRecipeDesc.Difference.Find(heightDifference);
        }
        public static bool TryGetRecipeByDistance(short heightDifference, out TerraformRecipeDesc result)
        {
            result = GetRecipeByDistance(heightDifference);

            return result != null;
        }
        
        // public static TerraformRecipeDesc Get(int id) => SpacetimeService.conn.Db.TerraformRecipeDesc..Id.Find(id);
        // public static bool TryGet(int id, out TerraformRecipeDesc value)
        // {
        //     value = Get(id);
        //     return value != null;
        // }
    }
}
