using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class ResourceGrowth : StaticDataScriptableObject<ResourceGrowthRecipeDesc>
    {
        [StaticDataFilterable, Required]
        public Resource resource;

        [StaticDataFilterable]
        public Resource grownResource;

        [HorizontalGroup, Unit(Units.Second)]
        public float timeMin, timeMax;

        [ShowIf("@this.grownResource != null"), PropertyRange(0f, 1f)]
        public float grownResourceChance = 1f;

        [ShowIf("@this.grownResource != null"), MinMaxSlider(0, 100)]
        public Vector2Int grownResourceRadius;

        public override string DisplayName => resource != null ? resource.DisplayName : "=== Null Resource ===";

        protected override ResourceGrowthRecipeDesc ToSats()
        {
            return new ResourceGrowthRecipeDesc
            {
                Id = id,
                ResourceId = resource.id,
                Time = new List<float> { timeMin, timeMax },
                GrownResourceId = grownResource != null ? grownResource.id : 0,
                GrownResourceChance = grownResourceChance,
                GrownResourceMinRadius = grownResourceRadius.x,
                GrownResourceMaxRadius = grownResourceRadius.y,
            };
        }

        public override Action<List<ResourceGrowthRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportResourceGrowthRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_resource_growth_recipe_desc";
        }

        public override object GetPrimaryKey(ResourceGrowthRecipeDesc sat)
        {
            return sat.Id;
        }

    }
}