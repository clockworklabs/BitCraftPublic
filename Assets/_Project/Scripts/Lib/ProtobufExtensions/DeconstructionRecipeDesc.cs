using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class DeconstructionRecipeDesc
    {
        private static Dictionary<int, DeconstructionRecipeDesc> BuildingIndex;

        public static IEnumerable<DeconstructionRecipeDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.DeconstructionRecipeDesc.Iter();
            }
        }

        public static void Init()
        {
            BuildingIndex = new Dictionary<int, DeconstructionRecipeDesc>();
            foreach (var recipe in Enumerator)
            {
                if (BuildingIndex.ContainsKey(recipe.ConsumedBuilding))
                {
                    Debug.LogError($"Deconstruction recipe already contains an entry for building id {recipe.ConsumedBuilding}");
                }
                BuildingIndex[recipe.ConsumedBuilding] = recipe;
            }
        }

        public static DeconstructionRecipeDesc Get(int id) => SpacetimeService.conn.Db.DeconstructionRecipeDesc.Id.Find(id);
        public static bool TryGet(int id, out DeconstructionRecipeDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public static DeconstructionRecipeDesc GetByBuildingId(int buildingId)
        {
            BuildingIndex.TryGetValue(buildingId, out var recipe);
            return recipe;
        }

        public SkillType? GetSkillType()
        {
            if (ExperiencePerProgress.Count > 0)
            {
                var skillId = ExperiencePerProgress[0].SkillId;
                if (skillId > (int)SkillType.Any)
                {
                    return (SkillType)skillId;
                }
            }
            return null;
        }
    }
}